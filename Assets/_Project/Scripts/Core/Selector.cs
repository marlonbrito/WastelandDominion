using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using WastelandDominion.Audio;
using WastelandDominion.Buildings;
using WastelandDominion.UI;
using WastelandDominion.Units;

namespace WastelandDominion.Core
{
    /// <summary>Mouse selection: single click, drag box, shift add, double click, control groups.</summary>
    public class Selector : MonoBehaviour
    {
        public readonly List<Unit> SelectedUnits = new List<Unit>();
        public Building SelectedBuilding;
        public Unit InspectedEnemy;

        readonly List<Unit>[] groups = new List<Unit>[9];

        Vector3 dragStart;
        bool dragging;
        Texture2D white;
        float lastClickTime;
        int lastClickUnitId;

        public bool HasSelection
        {
            get { return SelectedUnits.Count > 0 || SelectedBuilding != null; }
        }

        void Awake()
        {
            white = Texture2D.whiteTexture;
            for (int i = 0; i < groups.Length; i++) groups[i] = new List<Unit>();
        }

        public void ClearSelection()
        {
            for (int i = 0; i < SelectedUnits.Count; i++)
            {
                if (SelectedUnits[i] != null) SelectedUnits[i].SetSelected(false);
            }
            SelectedUnits.Clear();

            if (SelectedBuilding != null)
            {
                SelectedBuilding.SetSelected(false);
                SelectedBuilding = null;
            }

            // Inspected enemies also draw a selection ring; clear it explicitly.
            if (InspectedEnemy != null)
            {
                InspectedEnemy.SetSelected(false);
                InspectedEnemy = null;
            }
        }

        public void SelectUnits(List<Unit> units, bool additive)
        {
            if (!additive)
            {
                ClearSelection();
            }
            else if (SelectedBuilding != null)
            {
                SelectedBuilding.SetSelected(false);
                SelectedBuilding = null;
            }

            for (int i = 0; i < units.Count; i++)
            {
                Unit unit = units[i];
                if (unit == null || !unit.IsAlive || !unit.IsPlayerOwned) continue;
                if (SelectedUnits.Contains(unit)) continue;
                SelectedUnits.Add(unit);
                unit.SetSelected(true);
            }

            if (GameServices.Hud != null) GameServices.Hud.RefreshSelection();
            if (SelectedUnits.Count > 0) Sfx.Select();
        }

        public void SelectBuilding(Building building)
        {
            ClearSelection();
            SelectedBuilding = building;
            if (building != null) building.SetSelected(true);
            if (GameServices.Hud != null) GameServices.Hud.RefreshSelection();
            if (SelectedBuilding != null) Sfx.Select();
        }

        void Update()
        {
            if (GameServices.MatchOver) return;

            // While a structure is being placed, the left button belongs to the placer.
            if (GameServices.Placer != null && GameServices.Placer.Active) return;

            HandlePointer();
            HandleGroups();
        }

        bool PointerOverUi()
        {
            if (Minimap.PointerOverMinimap(Input.mousePosition)) return true;
            return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        }

        void HandlePointer()
        {
            Camera cam = GameServices.Camera;
            if (cam == null) return;

            if (Input.GetMouseButtonDown(0) && !PointerOverUi())
            {
                dragStart = Input.mousePosition;
                dragging = false;
            }
            if (Input.GetMouseButton(0) && !PointerOverUi())
            {
                if ((Input.mousePosition - dragStart).sqrMagnitude > 144f) dragging = true;
            }

            if (Input.GetMouseButtonUp(0) && !PointerOverUi())
            {
                if (dragging)
                {
                    BoxSelect(cam, Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift));
                }
                else
                {
                    ClickSelect(cam, Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift));
                }
                dragging = false;
            }
        }

        void ClickSelect(Camera cam, bool additive)
        {
            Ray ray = cam.ScreenPointToRay(Input.mousePosition);
            RaycastHit hit;

            if (!Physics.Raycast(ray, out hit, 800f))
            {
                if (!additive) ClearSelection();
                return;
            }

            Unit unit = hit.collider.GetComponentInParent<Unit>();
            if (unit != null)
            {
                if (unit.IsPlayerOwned)
                {
                    // Double click selects every unit of the same type on screen.
                    bool doubleClick = Time.time - lastClickTime < 0.32f && lastClickUnitId == unit.Definition.id.GetHashCode();
                    lastClickTime = Time.time;
                    lastClickUnitId = unit.Definition.id.GetHashCode();

                    if (doubleClick)
                    {
                        List<Unit> sameType = new List<Unit>();
                        for (int i = 0; i < UnitRegistry.Units.Count; i++)
                        {
                            Unit candidate = UnitRegistry.Units[i];
                            if (candidate == null || !candidate.IsAlive || !candidate.IsPlayerOwned) continue;
                            if (candidate.Definition.id != unit.Definition.id) continue;
                            if (!OnScreen(cam, candidate.transform.position)) continue;
                            sameType.Add(candidate);
                        }
                        SelectUnits(sameType, additive);
                    }
                    else
                    {
                        List<Unit> list = new List<Unit> { unit };
                        SelectUnits(list, additive);
                    }
                }
                else
                {
                    ClearSelection();
                    InspectedEnemy = unit;
                    unit.SetSelected(true);
                    if (GameServices.Hud != null) GameServices.Hud.RefreshSelection();
                }
                return;
            }

            Building building = hit.collider.GetComponentInParent<Building>();
            if (building != null)
            {
                SelectBuilding(building);
                return;
            }

            if (!additive) ClearSelection();
        }

        void BoxSelect(Camera cam, bool additive)
        {
            Rect rect = ScreenRect(dragStart, Input.mousePosition);
            List<Unit> found = new List<Unit>();

            for (int i = 0; i < UnitRegistry.Units.Count; i++)
            {
                Unit unit = UnitRegistry.Units[i];
                if (unit == null || !unit.IsAlive || !unit.IsPlayerOwned) continue;
                Vector3 screen = cam.WorldToScreenPoint(unit.transform.position);
                if (screen.z < 0f) continue;
                if (rect.Contains(new Vector2(screen.x, screen.y))) found.Add(unit);
            }

            SelectUnits(found, additive);
        }

        static bool OnScreen(Camera cam, Vector3 world)
        {
            Vector3 screen = cam.WorldToScreenPoint(world);
            return screen.z > 0f && screen.x >= 0f && screen.x <= Screen.width && screen.y >= 0f && screen.y <= Screen.height;
        }

        static Rect ScreenRect(Vector3 a, Vector3 b)
        {
            float xMin = Mathf.Min(a.x, b.x);
            float yMin = Mathf.Min(a.y, b.y);
            return new Rect(xMin, yMin, Mathf.Abs(a.x - b.x), Mathf.Abs(a.y - b.y));
        }

        void HandleGroups()
        {
            for (int i = 0; i < 9; i++)
            {
                KeyCode code = (KeyCode)((int)KeyCode.Alpha1 + i);

                if (Input.GetKeyDown(code) && (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl)))
                {
                    groups[i] = new List<Unit>(SelectedUnits);
                    if (GameServices.Hud != null) GameServices.Hud.Toast("Grupo " + (i + 1) + " definido (" + groups[i].Count + ")");
                    return;
                }

                if (Input.GetKeyDown(code) && !Input.GetKey(KeyCode.LeftControl) && !Input.GetKey(KeyCode.RightControl) && !Input.GetKey(KeyCode.LeftShift))
                {
                    if (groups[i] != null && groups[i].Count > 0)
                    {
                        List<Unit> alive = new List<Unit>();
                        for (int u = 0; u < groups[i].Count; u++)
                        {
                            if (groups[i][u] != null && groups[i][u].IsAlive) alive.Add(groups[i][u]);
                        }
                        SelectUnits(alive, false);
                    }
                    return;
                }
            }
        }

        void OnGUI()
        {
            if (!dragging) return;

            Rect rect = ScreenRect(dragStart, Input.mousePosition);
            rect.y = Screen.height - rect.y - rect.height;

            Color previous = GUI.color;
            GUI.color = new Color(0.85f, 0.55f, 0.15f, 0.22f);
            GUI.DrawTexture(rect, white);
            GUI.color = previous;

            GUI.color = new Color(0.95f, 0.7f, 0.25f, 1f);
            GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width, 1f), white);
            GUI.DrawTexture(new Rect(rect.x, rect.yMax - 1f, rect.width, 1f), white);
            GUI.DrawTexture(new Rect(rect.x, rect.y, 1f, rect.height), white);
            GUI.DrawTexture(new Rect(rect.xMax - 1f, rect.y, 1f, rect.height), white);
            GUI.color = previous;
        }
    }
}
