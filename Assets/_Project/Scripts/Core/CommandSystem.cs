using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using WastelandDominion.Buildings;
using WastelandDominion.UI;
using WastelandDominion.Units;

namespace WastelandDominion.Core
{
    /// <summary>Issues orders for the current selection: move, attack, attack-move, rally.</summary>
    public class CommandSystem : MonoBehaviour
    {
        public bool AttackMoveArmed { get; private set; }
        float armTime;

        void Update()
        {
            if (GameServices.MatchOver) return;

            // Placement owns the mouse buttons while a ghost is active.
            if (GameServices.Placer != null && GameServices.Placer.Active) return;

            Camera cam = GameServices.Camera;
            if (cam == null) return;

            if (Input.GetKeyDown(KeyCode.A) && !Input.GetKey(KeyCode.LeftControl))
            {
                AttackMoveArmed = true;
                armTime = Time.time;
                if (GameServices.Hud != null) GameServices.Hud.Toast("Atacar em movimento â€” clique com o botÃ£o direito no destino");
            }

            if (AttackMoveArmed && Time.time - armTime > 6f) AttackMoveArmed = false;

            if (Input.GetMouseButtonDown(1) && !PointerOverUi())
            {
                Ray ray = cam.ScreenPointToRay(Input.mousePosition);
                RaycastHit hit;
                bool hasHit = Physics.Raycast(ray, out hit, 900f);

                Selector selector = GameServices.Selector;

                if (selector.SelectedBuilding != null)
                {
                    if (hasHit)
                    {
                        selector.SelectedBuilding.RallyPoint = hit.point;
                        if (GameServices.Hud != null)
                        {
                            GameServices.Hud.Toast("Ponto de encontro definido");
                        }
                    }
                    return;
                }

                if (selector.SelectedUnits.Count == 0) return;

                ITargetable target = null;
                if (hasHit)
                {
                    Unit enemyUnit = hit.collider.GetComponentInParent<Unit>();
                    if (enemyUnit != null && enemyUnit.IsAlive && !enemyUnit.IsPlayerOwned) target = enemyUnit;

                    if (target == null)
                    {
                        Building building = hit.collider.GetComponentInParent<Building>();
                        if (building != null && building.IsAlive && !building.IsPlayerOwned) target = building;
                    }
                }

                if (target != null)
                {
                    IssueAttack(selector.SelectedUnits, target);
                    AttackMoveArmed = false;
                    return;
                }

                if (!hasHit) return;

                if (AttackMoveArmed || Input.GetKey(KeyCode.A))
                {
                    IssueAttackMove(selector.SelectedUnits, hit.point);
                    AttackMoveArmed = false;
                }
                else
                {
                    IssueMove(selector.SelectedUnits, hit.point);
                }
            }
        }

        static bool PointerOverUi()
        {
            if (Minimap.PointerOverMinimap(Input.mousePosition)) return true;
            return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        }

        public void IssueMove(List<Unit> units, Vector3 point)
        {
            Vector3[] offsets = FormationOffsets(units.Count);
            for (int i = 0; i < units.Count; i++)
            {
                if (units[i] == null || !units[i].IsAlive) continue;
                Vector3 destination = point + offsets[i];
                destination = GameServices.Map != null ? GameServices.Map.Snap(destination) : destination;
                units[i].MoveOrder(destination);
            }
            if (GameServices.Hud != null) GameServices.Hud.Toast("Mover â€” " + units.Count + " unidade(s)");
        }

        public void IssueAttackMove(List<Unit> units, Vector3 point)
        {
            Vector3[] offsets = FormationOffsets(units.Count);
            for (int i = 0; i < units.Count; i++)
            {
                if (units[i] == null || !units[i].IsAlive) continue;
                Vector3 destination = point + offsets[i];
                destination = GameServices.Map != null ? GameServices.Map.Snap(destination) : destination;
                units[i].AttackMoveOrder(destination);
            }
            if (GameServices.Hud != null) GameServices.Hud.Toast("Atacar em movimento");
        }

        public void IssueAttack(List<Unit> units, ITargetable target)
        {
            int count = 0;
            for (int i = 0; i < units.Count; i++)
            {
                if (units[i] == null || !units[i].IsAlive) continue;
                units[i].AttackOrder(target);
                count++;
            }
            if (GameServices.Hud != null && target != null) GameServices.Hud.Toast("Atacar: " + count + " unidade(s)");
        }

        static Vector3[] FormationOffsets(int count)
        {
            Vector3[] result = new Vector3[count];
            if (count <= 1) return result;

            int columns = Mathf.CeilToInt(Mathf.Sqrt(count));
            float spacing = 3.2f;

            for (int i = 0; i < count; i++)
            {
                int row = i / columns;
                int column = i % columns;
                float x = (column - (columns - 1) * 0.5f) * spacing;
                float z = (row - (Mathf.CeilToInt((float)count / columns) - 1) * 0.5f) * spacing;
                result[i] = new Vector3(x, 0f, z);
            }

            return result;
        }
    }
}
