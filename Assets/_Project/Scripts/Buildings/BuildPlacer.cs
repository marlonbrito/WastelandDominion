using UnityEngine;
using UnityEngine.EventSystems;
using WastelandDominion.Core;
using WastelandDominion.MapGen;
using WastelandDominion.Units;

namespace WastelandDominion.Buildings
{
    /// <summary>Ghost-preview placement with slope, overlap and oil-deposit validation.</summary>
    public class BuildPlacer : MonoBehaviour
    {
        public bool Active { get; private set; }
        public BuildingDefinition Pending { get; private set; }
        public float Yaw { get; private set; }
        public string LastReason { get { return reason; } }

        GameObject ghost;
        Renderer ghostRenderer;
        Material ghostMaterial;
        Vector3 ghostPosition;
        bool valid;
        string reason;
        OilNode targetNode;

        public void Begin(BuildingDefinition definition)
        {
            if (definition == null) return;
            if (GameServices.MatchOver) return;

            Pending = definition;
            Active = true;
            Yaw = 0f;
            EnsureGhost();
            UpdateGhostScale();
            if (GameServices.Hud != null) GameServices.Hud.Toast(definition.displayName + " — botão direito cancela, R gira");
        }

        public void Cancel()
        {
            if (!Active) return;
            Active = false;
            Pending = null;
            targetNode = null;
            if (ghost != null) ghost.SetActive(false);
            if (GameServices.Hud != null) GameServices.Hud.Toast(Strings.PlaceCanceled);
        }

        /// <summary>
        /// Places the pending structure at a world point using the exact same validation and
        /// payment path as a mouse click. Used by the runtime self-test.
        /// </summary>
        public bool TryPlaceAt(Vector3 point)
        {
            if (!Active || Pending == null) return false;

            MapRuntime map = GameServices.Map;
            if (map != null) point = map.Snap(point);

            targetNode = FindNodeForPoint(point);
            if (Pending.kind == BuildingKind.OilRig && targetNode != null) point = targetNode.position;

            ghostPosition = point;
            valid = Validate(point, out reason);
            if (!valid) return false;

            Place();
            return true;
        }

        void EnsureGhost()
        {
            if (ghost != null) return;

            ghost = new GameObject("BuildGhost");
            ghostMaterial = MaterialLibrary.UnlitTransparent(new Color(0.35f, 0.9f, 0.45f, 0.35f));

            GameObject box = Primitive.Create(PrimitiveType.Cube, "Box", ghost.transform, ghostMaterial);
            Object.Destroy(box.GetComponent<Collider>());
            ghostRenderer = box.GetComponent<Renderer>();

            GameObject pad = Primitive.Create(PrimitiveType.Cube, "Pad", ghost.transform, ghostMaterial);
            Object.Destroy(pad.GetComponent<Collider>());
            pad.name = "Pad";
        }

        void UpdateGhostScale()
        {
            if (ghost == null || Pending == null) return;

            Transform box = ghost.transform.Find("Box");
            Transform pad = ghost.transform.Find("Pad");

            if (box != null)
            {
                box.localScale = new Vector3(Pending.footprint.x, Pending.height, Pending.footprint.y);
                box.localPosition = new Vector3(0f, Pending.height * 0.5f, 0f);
            }

            if (pad != null)
            {
                pad.localScale = new Vector3(Pending.footprint.x + 0.6f, 0.12f, Pending.footprint.y + 0.6f);
                pad.localPosition = new Vector3(0f, 0.06f, 0f);
            }
        }

        void Update()
        {
            if (!Active) return;

            if (GameServices.MatchOver)
            {
                Cancel();
                return;
            }

            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetMouseButtonDown(1))
            {
                Cancel();
                return;
            }

            if (Input.GetKeyDown(KeyCode.R))
            {
                Yaw = Mathf.Repeat(Yaw + 45f, 360f);
            }

            Camera cam = GameServices.Camera;
            if (cam == null) return;

            Ray ray = cam.ScreenPointToRay(Input.mousePosition);
            RaycastHit hit;
            if (Physics.Raycast(ray, out hit, 900f) && hit.collider.GetComponentInParent<Building>() == null)
            {
                Vector3 point = hit.point;
                targetNode = FindNodeForPoint(point);

                if (Pending.kind == BuildingKind.OilRig && targetNode != null)
                {
                    point = targetNode.position;
                }

                MapRuntime map = GameServices.Map;
                if (map != null) point = map.Snap(point);

                ghostPosition = point;
                valid = Validate(point, out reason);
            }
            else
            {
                valid = false;
                reason = Strings.PlaceInvalid;
            }

            if (ghost != null)
            {
                ghost.SetActive(true);
                ghost.transform.position = ghostPosition;
                ghost.transform.rotation = Quaternion.Euler(0f, Yaw, 0f);
            }

            if (ghostMaterial != null)
            {
                ghostMaterial.color = valid
                    ? new Color(0.35f, 0.95f, 0.5f, 0.35f)
                    : new Color(0.95f, 0.3f, 0.25f, 0.35f);
            }

            if (Input.GetMouseButtonDown(0) && !PointerOverUi())
            {
                if (valid) Place();
                else if (GameServices.Hud != null) GameServices.Hud.ToastError(reason);
            }
        }

        OilNode FindNodeForPoint(Vector3 point)
        {
            if (Pending == null || Pending.kind != BuildingKind.OilRig) return null;
            MapRuntime map = GameServices.Map;
            if (map == null) return null;

            OilNode best = null;
            float bestDistance = 8f;
            for (int i = 0; i < map.OilNodes.Count; i++)
            {
                OilNode node = map.OilNodes[i];
                if (node.taken) continue;
                float distance = Vector3.Distance(new Vector3(node.position.x, 0f, node.position.z), new Vector3(point.x, 0f, point.z));
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = node;
                }
            }
            return best;
        }

        bool Validate(Vector3 point, out string failure)
        {
            failure = null;
            MapRuntime map = GameServices.Map;

            if (map != null)
            {
                if (!map.Layout.InsideBounds(point, Pending.footprint.x * 0.75f + 2f))
                {
                    failure = "Fora dos limites do mapa";
                    return false;
                }

                if (map.SlopeAt(point) > 0.42f)
                {
                    failure = "Terreno íngreme demais";
                    return false;
                }

                if (map.HeightAt(point.x, point.z) > 12f)
                {
                    failure = "Não é possível construir no penhasco";
                    return false;
                }
            }

            if (Pending.kind == BuildingKind.OilRig)
            {
                if (targetNode == null)
                {
                    failure = "Precisa de um depósito de petróleo livre";
                    return false;
                }
            }

            float radius = Mathf.Max(Pending.footprint.x, Pending.footprint.y) * 0.5f;

            for (int i = 0; i < UnitRegistry.Buildings.Count; i++)
            {
                Building building = UnitRegistry.Buildings[i];
                if (building == null || !building.IsAlive) continue;

                Vector3 delta = building.transform.position - point;
                delta.y = 0f;
                float otherRadius = Mathf.Max(building.Definition.footprint.x, building.Definition.footprint.y) * 0.5f;
                if (delta.magnitude < radius + otherRadius + 1.2f)
                {
                    failure = "Área ocupada por outra estrutura";
                    return false;
                }
            }

            var obstacles = ObstacleRegistry.All;
            for (int i = 0; i < obstacles.Count; i++)
            {
                Obstacle obstacle = obstacles[i];
                if (obstacle == null) continue;
                Vector3 delta = obstacle.transform.position - point;
                delta.y = 0f;
                if (delta.magnitude < radius + obstacle.radius)
                {
                    failure = "Destroços bloqueiam a construção";
                    return false;
                }
            }

            Economy wallet = GameServices.WalletFor(true);
            string walletFailure;
            if (!wallet.CanAfford(Pending.oilCost, Pending.scrapCost, out walletFailure))
            {
                failure = walletFailure;
                return false;
            }

            return true;
        }

        void Place()
        {
            Economy wallet = GameServices.WalletFor(true);
            if (!wallet.Spend(Pending.oilCost, Pending.scrapCost)) return;

            Vector3 position = ghostPosition;
            Building building = BuildingFactory.Create(Pending, GameServices.Config.playerFaction, position, true, false, Yaw);
            if (GameServices.Player != null) GameServices.Player.RegisterBuilding(building);

            if (Pending.kind == BuildingKind.OilRig && targetNode != null)
            {
                targetNode.taken = true;
                targetNode.owner = building.transform;
                building.OilNode = targetNode;
            }

            if (GameServices.Hud != null)
            {
                GameServices.Hud.Toast(Pending.displayName + " em construção");
            }

            if (!Input.GetKey(KeyCode.LeftShift) && !Input.GetKey(KeyCode.RightShift))
            {
                Active = false;
                if (ghost != null) ghost.SetActive(false);
                Pending = null;
                targetNode = null;
            }
        }

        static bool PointerOverUi()
        {
            return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        }
    }
}
