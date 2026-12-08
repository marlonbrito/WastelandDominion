using System.Collections.Generic;
using UnityEngine;
using WastelandDominion.Buildings;
using WastelandDominion.UI;
using WastelandDominion.Units;

namespace WastelandDominion.Core
{
    /// <summary>Owns the human player's base and hotkeys.</summary>
    public class PlayerController : MonoBehaviour
    {
        public Building Headquarters;
        public readonly List<Building> OwnedBuildings = new List<Building>();

        void OnEnable()
        {
            Building.AnyBuildingDied += OnBuildingDied;
        }

        void OnDisable()
        {
            Building.AnyBuildingDied -= OnBuildingDied;
        }

        public void RegisterBuilding(Building building)
        {
            if (building == null) return;
            if (building.IsPlayerOwned && !OwnedBuildings.Contains(building)) OwnedBuildings.Add(building);
            if (building.IsHeadquarters && building.IsPlayerOwned) Headquarters = building;
        }

        void Update()
        {
            if (GameServices.MatchOver)
            {
                if (Input.GetKeyDown(KeyCode.F5)) GameBootstrap.RestartMatch();
                return;
            }

            if (Input.GetKeyDown(KeyCode.F5))
            {
                GameBootstrap.RestartMatch();
                return;
            }

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (GameServices.Placer != null && GameServices.Placer.Active) GameServices.Placer.Cancel();
                else if (GameServices.Selector != null) GameServices.Selector.ClearSelection();
            }

            HandleBuildHotkeys();
            UpdateEngineAudio();
        }

        /// <summary>
        /// Drives the looping engine bed from what is actually moving. Kept here because
        /// PlayerController already ticks every frame and owns the player's assets.
        /// </summary>
        void UpdateEngineAudio()
        {
            if (GameServices.Audio == null) return;
            GameServices.Audio.UpdateEngineFromUnits();
        }

        void HandleBuildHotkeys()
        {
            if (GameServices.Placer == null) return;
            if (GameServices.Placer.Active) return;

            if (Input.GetKeyDown(KeyCode.T)) BeginBuild(BuildingKind.DefenseTower);
            else if (Input.GetKeyDown(KeyCode.O)) BeginBuild(BuildingKind.OilRig);
            else if (Input.GetKeyDown(KeyCode.V)) BeginBuild(BuildingKind.VehicleFactory);
            else if (Input.GetKeyDown(KeyCode.B)) BeginBuild(BuildingKind.Barracks);
            else if (Input.GetKeyDown(KeyCode.R)) BeginBuild(BuildingKind.Refinery);
            else if (Input.GetKeyDown(KeyCode.P)) BeginBuild(BuildingKind.PowerStation);
            else if (Input.GetKeyDown(KeyCode.Y)) BeginBuild(BuildingKind.HeavyTurret);
        }

        public void BeginBuild(BuildingKind kind)
        {
            if (GameServices.MatchOver) return;

            FactionId faction = GameServices.Config.playerFaction;
            List<BuildingDefinition> definitions = GameDatabase.BuildingsOf(faction, true);

            for (int i = 0; i < definitions.Count; i++)
            {
                if (definitions[i].kind != kind) continue;
                if (GameServices.Placer != null) GameServices.Placer.Begin(definitions[i]);
                return;
            }
        }

        public void Produce(UnitDefinition definition)
        {
            if (GameServices.MatchOver) return;

            Selector selector = GameServices.Selector;
            if (selector == null || selector.SelectedBuilding == null)
            {
                if (GameServices.Hud != null) GameServices.Hud.ToastError("Selecione uma fábrica ou quartel primeiro");
                return;
            }

            if (!selector.SelectedBuilding.IsPlayerOwned) return;
            selector.SelectedBuilding.Enqueue(definition);
        }

        void OnBuildingDied(Building building)
        {
            if (building == null || GameServices.MatchOver) return;

            if (building.IsHeadquarters)
            {
                if (building.IsPlayerOwned)
                {
                    GameServices.MatchOver = true;
                    if (GameServices.Hud != null) GameServices.Hud.ShowEndScreen(false);
                }
                else
                {
                    GameServices.MatchOver = true;
                    if (GameServices.Hud != null) GameServices.Hud.ShowEndScreen(true);
                }
            }
            else if (building.IsPlayerOwned)
            {
                OwnedBuildings.Remove(building);
                if (GameServices.Hud != null) GameServices.Hud.Toast(building.Definition.displayName + " destruído");
            }
        }
    }
}
