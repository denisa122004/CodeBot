using System.Collections.Generic;
using CodeBot.Core;
using CodeBot.Data;
using UnityEngine;

namespace CodeBot.Gameplay
{
    /// <summary>Referințele către obiectele construite pentru nivelul curent.</summary>
    public class LevelView
    {
        public Transform Root;
        public RobotView Robot;
        public GoalPadView Goal;
        public FallZone FallZone;
        public readonly Dictionary<Vector2Int, EnergyCellView> Energy = new Dictionary<Vector2Int, EnergyCellView>();
        public readonly Dictionary<Vector2Int, GateView> Gates = new Dictionary<Vector2Int, GateView>();
        public readonly Dictionary<Vector2Int, BridgeView> Bridges = new Dictionary<Vector2Int, BridgeView>();
        public readonly Dictionary<Vector2Int, ConsoleView> Consoles = new Dictionary<Vector2Int, ConsoleView>();
        public readonly Dictionary<Vector2Int, LaserView> Lasers = new Dictionary<Vector2Int, LaserView>();
        public readonly Dictionary<Vector2Int, TeleporterView> Teleporters = new Dictionary<Vector2Int, TeleporterView>();
        /// <summary>Limitele hărții în lume (pentru cameră).</summary>
        public Bounds Bounds;
    }

    /// <summary>
    /// Construiește vizual un nivel din LevelData + LevelLayout, folosind prefaburile din GameResources
    /// și tema zonei. Nu conține reguli de joc: doar așază obiectele pe grilă.
    /// Decorul (copaci, iarbă, utilaje) este plasat cu un generator aleator cu sămânță fixă,
    /// deci același nivel arată mereu la fel.
    /// </summary>
    public static class LevelBuilder
    {
        public static LevelView Build(LevelData data, LevelLayout layout, GameResources res, Transform parent, PhysicsEventSync sync)
        {
            var theme = res.Theme(data.zone);
            var view = new LevelView();
            var root = new GameObject($"Level {data.number:00}").transform;
            root.SetParent(parent, false);
            view.Root = root;

            var cells = new GameObject("Cells").transform; cells.SetParent(root, false);
            var decor = new GameObject("Decor").transform; decor.SetParent(root, false);
            var rng = new System.Random(1000 + data.number * 17);

            for (int y = 0; y < layout.Height; y++)
            {
                for (int x = 0; x < layout.Width; x++)
                {
                    var p = new Vector2Int(x, y);
                    var c = layout[p];
                    Vector3 pos = GridSpace.ToWorld(p);
                    bool needsFloor = c.Kind == CellKind.Floor || c.Kind == CellKind.LowObstacle || c.Kind == CellKind.Console || c.Kind == CellKind.Gate;

                    if (needsFloor)
                    {
                        var floor = Spawn(res.floorPrefab, pos, Quaternion.identity, cells, $"Floor {x},{y}");
                        var rend = floor != null ? floor.GetComponentInChildren<Renderer>() : null;
                        if (rend != null && theme != null)
                            rend.sharedMaterial = ((x + y) % 2 == 0 || theme.floorAltMaterial == null) ? theme.floorMaterial : theme.floorAltMaterial;

                        if (c.Kind == CellKind.Floor && theme != null && theme.groundDetailPrefabs != null && theme.groundDetailPrefabs.Length > 0
                            && !c.IsGoal && !c.HasEnergy && c.LaserIndex < 0 && c.TeleportKey == '\0' && !c.IsStart
                            && rng.NextDouble() < theme.groundDetailChance)
                        {
                            var prefab = theme.groundDetailPrefabs[rng.Next(theme.groundDetailPrefabs.Length)];
                            float ox = (float)(rng.NextDouble() - 0.5) * 0.6f, oz = (float)(rng.NextDouble() - 0.5) * 0.6f;
                            Spawn(prefab, pos + new Vector3(ox, 0f, oz), Quaternion.Euler(0f, rng.Next(360), 0f), decor, "Detail");
                        }
                    }

                    switch (c.Kind)
                    {
                        case CellKind.Wall:
                        {
                            var w = Spawn(theme != null ? theme.wallPrefab : null, pos, Quaternion.Euler(0f, rng.Next(4) * 90f, 0f), cells, $"Wall {x},{y}");
                            SetupCell(w, p, sync);
                            break;
                        }
                        case CellKind.LowObstacle:
                        {
                            var o = Spawn(theme != null ? theme.obstaclePrefab : null, pos, Quaternion.Euler(0f, rng.Next(360), 0f), cells, $"Obstacle {x},{y}");
                            SetupCell(o, p, sync);
                            break;
                        }
                        case CellKind.Console:
                        {
                            var go = Spawn(res.consolePrefab, pos, FaceOpenNeighbor(layout, p), cells, $"Console {x},{y}");
                            var cv = go != null ? go.GetComponent<ConsoleView>() : null;
                            if (cv != null)
                            {
                                cv.Setup(p, sync);
                                cv.Configure(c.Group, GroupMaterial(res, c.Group), GroupColor(res, c.Group));
                                view.Consoles[p] = cv;
                            }
                            break;
                        }
                        case CellKind.Gate:
                        {
                            var go = Spawn(res.gatePrefab, pos, AcrossPassage(layout, p), cells, $"Gate {x},{y}");
                            var gv = go != null ? go.GetComponent<GateView>() : null;
                            if (gv != null)
                            {
                                gv.Setup(p, sync);
                                gv.SetGroupMaterial(GroupMaterial(res, c.Group));
                                view.Gates[p] = gv;
                            }
                            break;
                        }
                        case CellKind.Bridge:
                        {
                            var go = Spawn(res.bridgePrefab, pos, AlongPassage(layout, p), cells, $"Bridge {x},{y}");
                            var bv = go != null ? go.GetComponent<BridgeView>() : null;
                            if (bv != null)
                            {
                                bv.Setup(p, sync);
                                bv.SetGroupMaterial(GroupMaterial(res, c.Group));
                                view.Bridges[p] = bv;
                            }
                            break;
                        }
                    }

                    if (c.IsGoal)
                    {
                        var go = Spawn(res.goalPrefab, pos, Quaternion.identity, cells, "Goal");
                        view.Goal = go != null ? go.GetComponent<GoalPadView>() : null;
                        if (view.Goal != null) view.Goal.Setup(p, sync);
                    }
                    if (c.HasEnergy)
                    {
                        var go = Spawn(res.energyPrefab, pos, Quaternion.identity, cells, $"Energy {x},{y}");
                        var ev = go != null ? go.GetComponent<EnergyCellView>() : null;
                        if (ev != null) { ev.Setup(p, sync); view.Energy[p] = ev; }
                    }
                    if (c.LaserIndex >= 0)
                    {
                        var go = Spawn(res.laserPrefab, pos, AcrossPassage(layout, p), cells, $"Laser {x},{y}");
                        var lv = go != null ? go.GetComponent<LaserView>() : null;
                        if (lv != null) { lv.Setup(p, sync); view.Lasers[p] = lv; }
                    }
                    if (c.TeleportKey != '\0')
                    {
                        var go = Spawn(res.teleporterPrefab, pos, Quaternion.identity, cells, $"Teleporter {c.TeleportKey} {x},{y}");
                        var tv = go != null ? go.GetComponent<TeleporterView>() : null;
                        if (tv != null) { tv.Setup(p, sync); view.Teleporters[p] = tv; }
                    }
                }
            }

            // limitele hărții în lume
            var min = GridSpace.ToWorld(new Vector2Int(0, layout.Height - 1)) - new Vector3(0.5f, 0.3f, 0.5f);
            var max = GridSpace.ToWorld(new Vector2Int(layout.Width - 1, 0)) + new Vector3(0.5f, 1.2f, 0.5f);
            view.Bounds = new Bounds((min + max) * 0.5f, max - min);

            // apă sau gol sub hartă
            if (theme != null && theme.waterBelow && res.waterPrefab != null)
            {
                var water = Spawn(res.waterPrefab, new Vector3(view.Bounds.center.x, -0.35f, view.Bounds.center.z), Quaternion.identity, root, "Water");
                water.transform.localScale = new Vector3(view.Bounds.size.x + 40f, 1f, view.Bounds.size.z + 40f);
            }

            if (theme != null && theme.backdropPrefab != null)
                Spawn(theme.backdropPrefab, new Vector3(view.Bounds.center.x, 0f, view.Bounds.center.z), Quaternion.identity, root, "Backdrop");

            // decor în jurul hărții
            PlaceDecor(layout, theme, decor, rng);

            // zona de cădere (trigger mare sub hartă)
            var fall = new GameObject("FallZone");
            fall.transform.SetParent(root, false);
            fall.transform.position = new Vector3(view.Bounds.center.x, -4f, view.Bounds.center.z);
            var box = fall.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(view.Bounds.size.x + 30f, 2f, view.Bounds.size.z + 30f);
            view.FallZone = fall.AddComponent<FallZone>();
            view.FallZone.Sync = sync;

            // robotul
            var robotGo = Spawn(res.robotPrefab, GridSpace.ToWorld(layout.Start), GridSpace.ToRotation(layout.StartDirection), root, "Robot");
            view.Robot = robotGo != null ? robotGo.GetComponent<RobotView>() : null;
            if (view.Robot != null && view.Robot.Bumper != null) view.Robot.Bumper.Sync = sync;

            return view;
        }

        private static void SetupCell(GameObject go, Vector2Int p, PhysicsEventSync sync)
        {
            if (go == null) return;
            foreach (var c in go.GetComponentsInChildren<CellObject>(true)) c.Setup(p, sync);
        }

        private static GameObject Spawn(GameObject prefab, Vector3 pos, Quaternion rot, Transform parent, string name)
        {
            if (prefab == null) return null;
            var go = Object.Instantiate(prefab, pos, rot, parent);
            go.name = name;
            return go;
        }

        private static Material GroupMaterial(GameResources res, int group) =>
            res.groupMaterials != null && group >= 0 && group < res.groupMaterials.Length ? res.groupMaterials[group] : null;

        private static Color GroupColor(GameResources res, int group) =>
            res.groupColors != null && group >= 0 && group < res.groupColors.Length ? res.groupColors[group] : Color.white;

        private static bool Walkable(LevelLayout l, Vector2Int p)
        {
            if (!l.InBounds(p)) return false;
            var k = l[p].Kind;
            return k == CellKind.Floor || k == CellKind.Gate || k == CellKind.Bridge || k == CellKind.LowObstacle;
        }

        /// <summary>Rotația pentru obiecte care traversează coridorul (poartă, laser): perpendiculare pe drum.</summary>
        private static Quaternion AcrossPassage(LevelLayout l, Vector2Int p)
        {
            bool eastWest = Walkable(l, p + Vector2Int.left) || Walkable(l, p + Vector2Int.right);
            bool northSouth = Walkable(l, p + Vector2Int.up) || Walkable(l, p + Vector2Int.down);
            // prefabul are bariera de-a lungul axei X locale; pentru un drum est-vest o rotim cu 90°
            return eastWest && !northSouth ? Quaternion.Euler(0f, 90f, 0f) : Quaternion.identity;
        }

        /// <summary>Rotația pentru poduri: placa este orientată de-a lungul drumului.</summary>
        private static Quaternion AlongPassage(LevelLayout l, Vector2Int p)
        {
            bool northSouth = Walkable(l, p + Vector2Int.up) || Walkable(l, p + Vector2Int.down);
            bool eastWest = Walkable(l, p + Vector2Int.left) || Walkable(l, p + Vector2Int.right);
            return northSouth && !eastWest ? Quaternion.Euler(0f, 90f, 0f) : Quaternion.identity;
        }

        /// <summary>Consola privește spre o celulă vecină accesibilă (de unde o poate activa robotul).</summary>
        private static Quaternion FaceOpenNeighbor(LevelLayout l, Vector2Int p)
        {
            foreach (Direction d in new[] { Direction.South, Direction.West, Direction.East, Direction.North })
                if (Walkable(l, p + d.ToOffset())) return GridSpace.ToRotation(d);
            return Quaternion.identity;
        }

        private static void PlaceDecor(LevelLayout layout, ZoneTheme theme, Transform parent, System.Random rng)
        {
            if (theme == null || theme.decorPrefabs == null || theme.decorPrefabs.Length == 0) return;
            int margin = 4;
            int count = (layout.Width + layout.Height) * 2;
            for (int i = 0; i < count; i++)
            {
                int x = rng.Next(-margin, layout.Width + margin);
                int y = rng.Next(-margin, layout.Height + margin);
                // decorul stă doar în afara hărții, la cel puțin o celulă distanță
                if (x >= -1 && y >= -1 && x <= layout.Width && y <= layout.Height) continue;
                var prefab = theme.decorPrefabs[rng.Next(theme.decorPrefabs.Length)];
                var pos = GridSpace.ToWorld(new Vector2Int(x, y)) + new Vector3((float)rng.NextDouble() - 0.5f, 0f, (float)rng.NextDouble() - 0.5f);
                var go = Object.Instantiate(prefab, pos, Quaternion.Euler(0f, rng.Next(360), 0f), parent);
                float s = 0.8f + (float)rng.NextDouble() * 0.5f;
                go.transform.localScale *= s;
            }
        }
    }
}
