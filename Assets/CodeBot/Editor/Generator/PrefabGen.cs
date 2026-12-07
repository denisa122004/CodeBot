using CodeBot.Audio;
using CodeBot.Gameplay;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace CodeBot.EditorTools
{
    /// <summary>
    /// Construiește prefaburile jocului din primitive Unity și meshuri generate, apoi le salvează ca
    /// asset-uri (.prefab). Coliziunile sunt puse doar unde contează pentru gameplay; restul pieselor
    /// vizuale nu au collider.
    /// </summary>
    public static class PrefabGen
    {
        public const string Folder = "Assets/CodeBot/Generated/Prefabs";

        public static GameObject Get(string name) => AssetDatabase.LoadAssetAtPath<GameObject>($"{Folder}/{name}.prefab");

        private static Material M(string name) => MaterialGen.Get(name);

        // ------------------------------------------------------------------ utilitare

        /// <summary>Piesă vizuală dintr-o primitivă, fără collider.</summary>
        private static GameObject Part(string name, PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, string mat, Vector3 euler = default, bool keepCollider = false)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            if (!keepCollider) Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localEulerAngles = euler;
            go.transform.localScale = scale;
            var r = go.GetComponent<Renderer>();
            if (mat != null) r.sharedMaterial = M(mat);
            return go;
        }

        /// <summary>Piesă vizuală dintr-un mesh generat (MeshGen).</summary>
        private static GameObject MeshPart(string name, string mesh, Transform parent, Vector3 pos, Vector3 scale, string mat, Vector3 euler = default)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localEulerAngles = euler;
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = MeshGen.Get(mesh);
            go.AddComponent<MeshRenderer>().sharedMaterial = M(mat);
            return go;
        }

        private static Transform Empty(string name, Transform parent, Vector3 pos)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = pos;
            return t;
        }

        private static T Box<T>(GameObject go, Vector3 center, Vector3 size, bool trigger) where T : Collider
        {
            var b = go.AddComponent<BoxCollider>();
            b.center = center; b.size = size; b.isTrigger = trigger;
            return b as T;
        }

        private static Light PointLight(Transform parent, Vector3 pos, Color c, float range, float intensity)
        {
            var go = new GameObject("Light");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = c;
            l.range = range;
            l.intensity = intensity;
            l.shadows = LightShadows.None;
            return l;
        }

        private static void SetRef(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(field);
            if (p == null) { Debug.LogError($"[CodeBot] Câmpul {field} nu există pe {target.GetType().Name}"); return; }
            p.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetRefs(Object target, string field, Object[] values)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(field);
            if (p == null) { Debug.LogError($"[CodeBot] Câmpul {field} nu există pe {target.GetType().Name}"); return; }
            p.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static GameObject SavePrefab(GameObject root, string name)
        {
            GenGuard.EnsureFolder(Folder);
            string path = $"{Folder}/{name}.prefab";
            GameObject result;
            if (GenGuard.CanWrite(path))
            {
                result = PrefabUtility.SaveAsPrefabAsset(root, path);
                GenGuard.Record(path);
            }
            else result = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Object.DestroyImmediate(root);
            return result;
        }

        // ------------------------------------------------------------------ generare

        public static void GenerateAll(TMP_FontAsset font, AnimatorController robotController, SoundLibrary sounds)
        {
            Floor();
            WallLab(); Crate(); Tree("Tree", "Tree_Leaves", "Tree_Leaves_Light", true); Rock(); Machine(); Barrel();
            Goal(); Energy(); Console(font); Gate(); Bridge(); Laser(); Teleporter(); Water();
            Robot(robotController);
            Decor();
            Effects();
            AudioManagerPrefab(sounds);
        }

        private static void Floor()
        {
            var root = new GameObject("Floor");
            Box<BoxCollider>(root, new Vector3(0, -0.15f, 0), new Vector3(1, 0.3f, 1), false);
            Part("Tile", PrimitiveType.Cube, root.transform, new Vector3(0, -0.15f, 0), new Vector3(0.97f, 0.3f, 0.97f), "Floor_Lab");
            SavePrefab(root, "Floor");
        }

        private static void WallLab()
        {
            var root = new GameObject("Wall_Lab");
            Box<BoxCollider>(root, new Vector3(0, 0.6f, 0), new Vector3(1, 1.2f, 1), false);
            root.AddComponent<Obstacle>();
            Part("Block", PrimitiveType.Cube, root.transform, new Vector3(0, 0.6f, 0), new Vector3(1f, 1.2f, 1f), "Wall_Lab");
            Part("Trim", PrimitiveType.Cube, root.transform, new Vector3(0, 1.22f, 0), new Vector3(1.02f, 0.05f, 1.02f), "Metal_Dark");
            Part("Base", PrimitiveType.Cube, root.transform, new Vector3(0, 0.04f, 0), new Vector3(1.02f, 0.08f, 1.02f), "Metal_Dark");
            SavePrefab(root, "Wall_Lab");
        }

        private static void Crate()
        {
            var root = new GameObject("Crate");
            Box<BoxCollider>(root, new Vector3(0, 0.275f, 0), new Vector3(0.7f, 0.55f, 0.7f), false);
            root.AddComponent<Obstacle>();
            Part("Box", PrimitiveType.Cube, root.transform, new Vector3(0, 0.26f, 0), new Vector3(0.64f, 0.52f, 0.64f), "Crate");
            Part("BandA", PrimitiveType.Cube, root.transform, new Vector3(0, 0.1f, 0), new Vector3(0.66f, 0.06f, 0.66f), "Crate_Band");
            Part("BandB", PrimitiveType.Cube, root.transform, new Vector3(0, 0.42f, 0), new Vector3(0.66f, 0.06f, 0.66f), "Crate_Band");
            Part("Mark", PrimitiveType.Cube, root.transform, new Vector3(0, 0.26f, 0.325f), new Vector3(0.2f, 0.2f, 0.01f), "Glow_Orange");
            SavePrefab(root, "Crate");
        }

        private static void Tree(string name, string leaves, string leavesLight, bool obstacle)
        {
            var root = new GameObject(name);
            if (obstacle)
            {
                Box<BoxCollider>(root, new Vector3(0, 0.8f, 0), new Vector3(0.8f, 1.6f, 0.8f), false);
                root.AddComponent<Obstacle>();
            }
            BuildTree(root.transform, Vector3.zero, leaves, leavesLight);
            SavePrefab(root, name);
        }

        private static void BuildTree(Transform parent, Vector3 offset, string leaves, string leavesLight)
        {
            MeshPart("Trunk", "Prism6", parent, offset, new Vector3(0.22f, 0.6f, 0.22f), "Tree_Trunk");
            MeshPart("LeavesA", "Cone8", parent, offset + new Vector3(0, 0.45f, 0), new Vector3(1.0f, 0.75f, 1.0f), leaves);
            MeshPart("LeavesB", "Cone8", parent, offset + new Vector3(0, 0.85f, 0), new Vector3(0.78f, 0.65f, 0.78f), leavesLight, new Vector3(0, 22, 0));
            MeshPart("LeavesC", "Cone8", parent, offset + new Vector3(0, 1.2f, 0), new Vector3(0.52f, 0.55f, 0.52f), leaves, new Vector3(0, 45, 0));
        }

        private static void Rock()
        {
            var root = new GameObject("Rock");
            Box<BoxCollider>(root, new Vector3(0, 0.25f, 0), new Vector3(0.7f, 0.5f, 0.7f), false);
            root.AddComponent<Obstacle>();
            MeshPart("Stone", "Rock", root.transform, new Vector3(0, 0.2f, 0), new Vector3(0.85f, 0.75f, 0.85f), "Rock");
            MeshPart("Pebble", "Rock", root.transform, new Vector3(0.25f, 0.06f, 0.2f), new Vector3(0.25f, 0.2f, 0.25f), "Rock", new Vector3(0, 70, 0));
            SavePrefab(root, "Rock");
        }

        private static void Machine()
        {
            var root = new GameObject("Machine");
            Box<BoxCollider>(root, new Vector3(0, 0.65f, 0), new Vector3(1, 1.3f, 1), false);
            root.AddComponent<Obstacle>();
            Part("Body", PrimitiveType.Cube, root.transform, new Vector3(0, 0.55f, 0), new Vector3(0.96f, 1.1f, 0.96f), "Metal_Dark");
            Part("Top", PrimitiveType.Cube, root.transform, new Vector3(0, 1.13f, 0), new Vector3(0.8f, 0.08f, 0.8f), "Metal");
            Part("VentA", PrimitiveType.Cylinder, root.transform, new Vector3(0.2f, 1.25f, 0.2f), new Vector3(0.22f, 0.08f, 0.22f), "Metal");
            Part("VentB", PrimitiveType.Cylinder, root.transform, new Vector3(-0.2f, 1.25f, -0.2f), new Vector3(0.22f, 0.08f, 0.22f), "Metal");
            Part("Glow", PrimitiveType.Cube, root.transform, new Vector3(0, 0.75f, 0), new Vector3(0.98f, 0.06f, 0.98f), "Glow_Orange");
            Part("Pipe", PrimitiveType.Cylinder, root.transform, new Vector3(0.49f, 0.55f, 0), new Vector3(0.12f, 0.5f, 0.12f), "Metal");
            SavePrefab(root, "Machine");
        }

        private static void Barrel()
        {
            var root = new GameObject("Barrel");
            Box<BoxCollider>(root, new Vector3(0, 0.3f, 0), new Vector3(0.62f, 0.6f, 0.62f), false);
            root.AddComponent<Obstacle>();
            Part("Drum", PrimitiveType.Cylinder, root.transform, new Vector3(0, 0.29f, 0), new Vector3(0.55f, 0.29f, 0.55f), "Metal");
            Part("Ring", PrimitiveType.Cylinder, root.transform, new Vector3(0, 0.38f, 0), new Vector3(0.57f, 0.04f, 0.57f), "Glow_Orange");
            Part("Lid", PrimitiveType.Cylinder, root.transform, new Vector3(0, 0.59f, 0), new Vector3(0.45f, 0.01f, 0.45f), "Metal_Dark");
            SavePrefab(root, "Barrel");
        }

        private static void Goal()
        {
            var root = new GameObject("Goal");
            Box<BoxCollider>(root, new Vector3(0, 0.2f, 0), new Vector3(0.5f, 0.4f, 0.5f), true);
            var goal = root.AddComponent<GoalPadView>();
            Part("Base", PrimitiveType.Cylinder, root.transform, new Vector3(0, 0.02f, 0), new Vector3(0.86f, 0.03f, 0.86f), "Goal_Base");
            var ring = MeshPart("Ring", "Ring", root.transform, new Vector3(0, 0.06f, 0), Vector3.one, "Goal_Ring");
            var beam = Empty("Beam", root.transform, Vector3.zero);
            beam.localScale = new Vector3(1, 0.05f, 1);
            Part("BeamMesh", PrimitiveType.Cylinder, beam, new Vector3(0, 1f, 0), new Vector3(0.7f, 1f, 0.7f), "Goal_Beam");
            var light = PointLight(root.transform, new Vector3(0, 0.5f, 0), new Color(0.3f, 1f, 0.6f), 2.5f, 1.5f);
            SetRef(goal, "ring", ring.GetComponent<Renderer>());
            SetRef(goal, "beam", beam);
            SetRef(goal, "padLight", light);
            SavePrefab(root, "Goal");
        }

        private static void Energy()
        {
            var root = new GameObject("Energy");
            var sc = root.AddComponent<SphereCollider>();
            sc.isTrigger = true; sc.radius = 0.3f; sc.center = new Vector3(0, 0.45f, 0);
            var ev = root.AddComponent<EnergyCellView>();
            var visual = Empty("Visual", root.transform, new Vector3(0, 0.45f, 0));
            MeshPart("Crystal", "Crystal", visual, Vector3.zero, Vector3.one, "Energy_Crystal");
            MeshPart("Halo", "RingThin", visual, Vector3.zero, new Vector3(0.65f, 0.65f, 0.65f), "Glow_Cyan", new Vector3(20, 0, 0));
            PointLight(visual, Vector3.zero, new Color(0.3f, 0.9f, 1f), 1.4f, 0.7f);
            SetRef(ev, "visual", visual);
            SavePrefab(root, "Energy");
        }

        private static void Console(TMP_FontAsset font)
        {
            var root = new GameObject("Console");
            Box<BoxCollider>(root, new Vector3(0, 0.5f, 0), new Vector3(0.8f, 1f, 0.8f), false);
            var cv = root.AddComponent<ConsoleView>();
            Part("Base", PrimitiveType.Cube, root.transform, new Vector3(0, 0.4f, 0), new Vector3(0.7f, 0.8f, 0.6f), "Metal");
            var stripe = Part("Stripe", PrimitiveType.Cube, root.transform, new Vector3(0, 0.12f, 0), new Vector3(0.72f, 0.1f, 0.62f), "Group_1");
            var panel = Empty("Panel", root.transform, new Vector3(0, 0.86f, 0.05f));
            panel.localEulerAngles = new Vector3(-35f, 0, 0);
            Part("Plate", PrimitiveType.Cube, panel, Vector3.zero, new Vector3(0.68f, 0.06f, 0.5f), "Metal_Dark");
            var screen = Part("Screen", PrimitiveType.Cube, panel, new Vector3(0, 0.035f, 0.06f), new Vector3(0.52f, 0.02f, 0.28f), "Screen_Dark");
            var button = Part("Button", PrimitiveType.Cylinder, panel, new Vector3(0, 0.05f, -0.16f), new Vector3(0.14f, 0.03f, 0.14f), "Group_1");
            // numărul grupului, pe fața dinspre robot (+Z)
            var labelGo = new GameObject("Label");
            labelGo.transform.SetParent(root.transform, false);
            labelGo.transform.localPosition = new Vector3(0, 0.45f, 0.305f);
            labelGo.transform.localEulerAngles = new Vector3(0, 180f, 0);
            var tmp = labelGo.AddComponent<TextMeshPro>();
            tmp.font = font;
            tmp.text = "1";
            tmp.fontSize = 3.2f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.fontStyle = FontStyles.Bold;
            tmp.rectTransform.sizeDelta = new Vector2(0.5f, 0.5f);
            SetRef(cv, "button", button.transform);
            SetRef(cv, "screen", screen.GetComponent<Renderer>());
            SetRef(cv, "label", tmp);
            SetRefs(cv, "groupRenderers", new Object[] { stripe.GetComponent<Renderer>(), button.GetComponent<Renderer>() });
            SavePrefab(root, "Console");
        }

        private static void Gate()
        {
            var root = new GameObject("Gate");
            var gv = root.AddComponent<GateView>();
            Part("PostL", PrimitiveType.Cube, root.transform, new Vector3(-0.45f, 0.65f, 0), new Vector3(0.1f, 1.3f, 0.22f), "Metal_Dark");
            Part("PostR", PrimitiveType.Cube, root.transform, new Vector3(0.45f, 0.65f, 0), new Vector3(0.1f, 1.3f, 0.22f), "Metal_Dark");
            Part("Lintel", PrimitiveType.Cube, root.transform, new Vector3(0, 1.32f, 0), new Vector3(1f, 0.1f, 0.22f), "Metal_Dark");
            var door = Part("Door", PrimitiveType.Cube, root.transform, new Vector3(0, 0.6f, 0), new Vector3(0.8f, 1.15f, 0.12f), "Group_1", default, true);
            Part("DoorGlow", PrimitiveType.Cube, door.transform, new Vector3(0, 0.25f, 0), new Vector3(0.7f, 0.05f, 1.1f), "Glow_Cyan");
            Part("DoorGlow2", PrimitiveType.Cube, door.transform, new Vector3(0, -0.25f, 0), new Vector3(0.7f, 0.05f, 1.1f), "Glow_Cyan");
            SetRef(gv, "door", door.transform);
            SetRef(gv, "doorCollider", door.GetComponent<Collider>());
            SetRefs(gv, "groupRenderers", new Object[] { door.GetComponent<Renderer>() });
            SavePrefab(root, "Gate");
        }

        private static void Bridge()
        {
            var root = new GameObject("Bridge");
            var bv = root.AddComponent<BridgeView>();
            var deck = Empty("Deck", root.transform, Vector3.zero);
            var plank = Part("Plank", PrimitiveType.Cube, deck, new Vector3(0, -0.08f, 0), new Vector3(1f, 0.14f, 0.86f), "Metal", default, true);
            var railA = Part("RailA", PrimitiveType.Cube, deck, new Vector3(0, 0.02f, 0.42f), new Vector3(1f, 0.08f, 0.06f), "Group_1");
            var railB = Part("RailB", PrimitiveType.Cube, deck, new Vector3(0, 0.02f, -0.42f), new Vector3(1f, 0.08f, 0.06f), "Group_1");
            // suporturi laterale fixe (rămân vizibile când podul e retras)
            Part("AnchorA", PrimitiveType.Cube, root.transform, new Vector3(-0.5f, -0.12f, 0.42f), new Vector3(0.08f, 0.2f, 0.1f), "Metal_Dark");
            Part("AnchorB", PrimitiveType.Cube, root.transform, new Vector3(-0.5f, -0.12f, -0.42f), new Vector3(0.08f, 0.2f, 0.1f), "Metal_Dark");
            SetRef(bv, "deck", deck);
            SetRef(bv, "deckCollider", plank.GetComponent<Collider>());
            SetRefs(bv, "groupRenderers", new Object[] { railA.GetComponent<Renderer>(), railB.GetComponent<Renderer>() });
            SavePrefab(root, "Bridge");
        }

        private static void Laser()
        {
            var root = new GameObject("Laser");
            Box<BoxCollider>(root, new Vector3(0, 0.7f, 0), new Vector3(0.8f, 1.4f, 0.8f), true);
            var lv = root.AddComponent<LaserView>();
            var emitters = new System.Collections.Generic.List<Object>();
            foreach (float x in new[] { -0.46f, 0.46f })
            {
                Part("Post", PrimitiveType.Cube, root.transform, new Vector3(x, 0.7f, 0), new Vector3(0.08f, 1.4f, 0.12f), "Metal_Dark");
                foreach (float y in new[] { 0.3f, 0.7f, 1.1f })
                    emitters.Add(Part("Emitter", PrimitiveType.Cube, root.transform, new Vector3(x, y, 0), new Vector3(0.13f, 0.1f, 0.16f), "Glow_Red").GetComponent<Renderer>());
            }
            var beams = new GameObject("Beams");
            beams.transform.SetParent(root.transform, false);
            foreach (float y in new[] { 0.3f, 0.7f, 1.1f })
                Part("Beam", PrimitiveType.Cylinder, beams.transform, new Vector3(0, y, 0), new Vector3(0.035f, 0.46f, 0.035f), "Laser_Beam", new Vector3(0, 0, 90));
            Part("Sheet", PrimitiveType.Cube, beams.transform, new Vector3(0, 0.7f, 0), new Vector3(0.9f, 0.9f, 0.01f), "Laser_Beam");
            SetRef(lv, "beams", beams);
            SetRefs(lv, "emitters", emitters.ToArray());
            SavePrefab(root, "Laser");
        }

        private static void Teleporter()
        {
            var root = new GameObject("Teleporter");
            Box<BoxCollider>(root, new Vector3(0, 0.15f, 0), new Vector3(0.5f, 0.3f, 0.5f), true);
            var tv = root.AddComponent<TeleporterView>();
            MeshPart("Base", "Prism6", root.transform, Vector3.zero, new Vector3(0.92f, 0.06f, 0.92f), "Metal_Dark");
            var ring = MeshPart("Ring", "Ring", root.transform, new Vector3(0, 0.08f, 0), new Vector3(0.95f, 1f, 0.95f), "Glow_Purple");
            Part("Field", PrimitiveType.Cylinder, root.transform, new Vector3(0, 0.35f, 0), new Vector3(0.7f, 0.3f, 0.7f), "Teleport_Field");
            PointLight(root.transform, new Vector3(0, 0.6f, 0), new Color(0.7f, 0.4f, 1f), 2f, 1.3f);
            SetRef(tv, "ring", ring.transform);
            SavePrefab(root, "Teleporter");
        }

        private static void Water()
        {
            var root = new GameObject("Water");
            var ws = root.AddComponent<WaterSurface>();
            var plane = Part("Surface", PrimitiveType.Plane, root.transform, Vector3.zero, new Vector3(0.1f, 1f, 0.1f), "Water");
            plane.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            SetRef(ws, "surface", plane.GetComponent<Renderer>());
            SavePrefab(root, "Water");
        }

        // ------------------------------------------------------------------ robot

        private static void Robot(AnimatorController controller)
        {
            var root = new GameObject("Robot");
            var rb = root.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
            rb.mass = 2f;
            rb.interpolation = RigidbodyInterpolation.None;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            var cap = root.AddComponent<CapsuleCollider>();
            cap.center = new Vector3(0, 0.45f, 0); cap.radius = 0.28f; cap.height = 0.9f;
            var view = root.AddComponent<RobotView>();

            // săgeata de direcție (nu este animată)
            var arrow = Part("DirectionArrow", PrimitiveType.Quad, root.transform, new Vector3(0, 0.015f, 0.12f), new Vector3(0.55f, 0.55f, 1f), "Robot_Arrow", new Vector3(90, 0, 0));
            arrow.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // modelul animat (Animator pe „Model”; clipurile animă doar copiii lui)
            var model = Empty("Model", root.transform, Vector3.zero);
            var animator = model.gameObject.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            var body = Empty("Body", model, new Vector3(0, 0.55f, 0));
            Part("Torso", PrimitiveType.Cube, body, Vector3.zero, new Vector3(0.48f, 0.4f, 0.38f), "Robot_White");
            Part("Belly", PrimitiveType.Cube, body, new Vector3(0, -0.17f, 0), new Vector3(0.42f, 0.08f, 0.34f), "Robot_Gray");
            Part("Chest", PrimitiveType.Cube, body, new Vector3(0, 0.02f, 0.195f), new Vector3(0.2f, 0.12f, 0.02f), "Robot_Orange");
            Part("Backpack", PrimitiveType.Cube, body, new Vector3(0, 0.02f, -0.22f), new Vector3(0.3f, 0.26f, 0.08f), "Robot_Blue");

            var head = Empty("Head", body, new Vector3(0, 0.36f, 0));
            Part("Skull", PrimitiveType.Cube, head, Vector3.zero, new Vector3(0.44f, 0.3f, 0.36f), "Robot_White");
            Part("Visor", PrimitiveType.Cube, head, new Vector3(0, 0.0f, 0.175f), new Vector3(0.38f, 0.17f, 0.03f), "Robot_Visor");
            var eyeL = Part("EyeL", PrimitiveType.Sphere, head, new Vector3(-0.09f, 0.01f, 0.19f), new Vector3(0.08f, 0.08f, 0.04f), "Robot_Eye");
            var eyeR = Part("EyeR", PrimitiveType.Sphere, head, new Vector3(0.09f, 0.01f, 0.19f), new Vector3(0.08f, 0.08f, 0.04f), "Robot_Eye");
            Part("EarL", PrimitiveType.Cylinder, head, new Vector3(-0.235f, 0, 0), new Vector3(0.1f, 0.03f, 0.1f), "Robot_Blue", new Vector3(0, 0, 90));
            Part("EarR", PrimitiveType.Cylinder, head, new Vector3(0.235f, 0, 0), new Vector3(0.1f, 0.03f, 0.1f), "Robot_Blue", new Vector3(0, 0, 90));
            var antenna = Empty("Antenna", head, new Vector3(0, 0.15f, 0));
            Part("Stalk", PrimitiveType.Cylinder, antenna, new Vector3(0, 0.08f, 0), new Vector3(0.025f, 0.08f, 0.025f), "Robot_Gray");
            Part("Tip", PrimitiveType.Sphere, antenna, new Vector3(0, 0.18f, 0), new Vector3(0.07f, 0.07f, 0.07f), "Robot_Orange");

            foreach (var side in new[] { -1, 1 })
            {
                string n = side < 0 ? "ArmL" : "ArmR";
                var arm = Empty(n, body, new Vector3(0.3f * side, 0.12f, 0));
                Part("Shoulder", PrimitiveType.Sphere, arm, Vector3.zero, new Vector3(0.13f, 0.13f, 0.13f), "Robot_Blue");
                Part("Upper", PrimitiveType.Cube, arm, new Vector3(0, -0.14f, 0), new Vector3(0.09f, 0.24f, 0.09f), "Robot_Gray");
                Part("Hand", PrimitiveType.Sphere, arm, new Vector3(0, -0.29f, 0), new Vector3(0.11f, 0.11f, 0.11f), "Robot_White");

                string ln = side < 0 ? "LegL" : "LegR";
                var leg = Empty(ln, model, new Vector3(0.12f * side, 0.32f, 0));
                Part("Thigh", PrimitiveType.Cube, leg, new Vector3(0, -0.12f, 0), new Vector3(0.12f, 0.22f, 0.13f), "Robot_Gray");
                Part("Foot", PrimitiveType.Cube, leg, new Vector3(0, -0.27f, 0.04f), new Vector3(0.15f, 0.08f, 0.22f), "Robot_Blue");
            }

            // senzorul din față
            var bumperGo = new GameObject("Bumper");
            bumperGo.transform.SetParent(root.transform, false);
            bumperGo.transform.localPosition = new Vector3(0, 0.5f, 0.3f);
            var bs = bumperGo.AddComponent<SphereCollider>();
            bs.isTrigger = true; bs.radius = 0.12f;
            var bumper = bumperGo.AddComponent<RobotBumper>();

            SetRef(view, "animator", animator);
            SetRef(view, "model", model);
            SetRef(view, "bumper", bumper);
            SetRefs(view, "eyeRenderers", new Object[] { eyeL.GetComponent<Renderer>(), eyeR.GetComponent<Renderer>() });
            SavePrefab(root, "Robot");
        }

        // ------------------------------------------------------------------ decor

        private static void Decor()
        {
            // laborator
            {
                var root = new GameObject("Lab_ServerRack");
                Part("Rack", PrimitiveType.Cube, root.transform, new Vector3(0, 0.9f, 0), new Vector3(0.8f, 1.8f, 0.6f), "Metal_Dark");
                for (int i = 0; i < 5; i++)
                    Part("Led", PrimitiveType.Cube, root.transform, new Vector3(-0.2f + (i % 2) * 0.35f, 0.3f + i * 0.3f, 0.305f), new Vector3(0.18f, 0.04f, 0.01f), i % 3 == 0 ? "Glow_Green" : "Glow_Cyan");
                SavePrefab(root, "Lab_ServerRack");
            }
            {
                var root = new GameObject("Lab_Desk");
                Part("Top", PrimitiveType.Cube, root.transform, new Vector3(0, 0.7f, 0), new Vector3(1.2f, 0.06f, 0.6f), "Robot_White");
                foreach (var x in new[] { -0.55f, 0.55f })
                    Part("Leg", PrimitiveType.Cube, root.transform, new Vector3(x, 0.35f, 0), new Vector3(0.06f, 0.7f, 0.55f), "Metal_Dark");
                Part("Monitor", PrimitiveType.Cube, root.transform, new Vector3(0, 0.98f, -0.1f), new Vector3(0.55f, 0.36f, 0.04f), "Screen_Dark");
                Part("Stand", PrimitiveType.Cube, root.transform, new Vector3(0, 0.78f, -0.12f), new Vector3(0.06f, 0.12f, 0.06f), "Metal_Dark");
                SavePrefab(root, "Lab_Desk");
            }
            {
                var root = new GameObject("Lab_Tank");
                Part("Base", PrimitiveType.Cylinder, root.transform, new Vector3(0, 0.1f, 0), new Vector3(0.7f, 0.1f, 0.7f), "Metal_Dark");
                Part("Glass", PrimitiveType.Cylinder, root.transform, new Vector3(0, 0.75f, 0), new Vector3(0.6f, 0.55f, 0.6f), "Teleport_Field");
                Part("Core", PrimitiveType.Capsule, root.transform, new Vector3(0, 0.75f, 0), new Vector3(0.2f, 0.3f, 0.2f), "Glow_Cyan");
                Part("Cap", PrimitiveType.Cylinder, root.transform, new Vector3(0, 1.35f, 0), new Vector3(0.7f, 0.06f, 0.7f), "Metal_Dark");
                SavePrefab(root, "Lab_Tank");
            }
            {
                var root = new GameObject("Lab_Backdrop");
                Part("Floor", PrimitiveType.Cube, root.transform, new Vector3(0, -0.45f, 0), new Vector3(90f, 0.2f, 90f), "Lab_Backdrop");
                SavePrefab(root, "Lab_Backdrop");
            }

            // grădină
            Tree("Garden_Tree", "Tree_Leaves", "Tree_Leaves_Light", false);
            Tree("Garden_TechTree", "Tree_Leaves_Tech", "Tree_Leaves_Light", false);
            {
                var root = new GameObject("Garden_Bush");
                MeshPart("A", "Rock", root.transform, new Vector3(0, 0.15f, 0), new Vector3(0.7f, 0.6f, 0.7f), "Tree_Leaves");
                MeshPart("B", "Rock", root.transform, new Vector3(0.25f, 0.12f, 0.1f), new Vector3(0.45f, 0.4f, 0.45f), "Tree_Leaves_Light", new Vector3(0, 40, 0));
                SavePrefab(root, "Garden_Bush");
            }
            {
                var root = new GameObject("Garden_Lamp");
                Part("Pole", PrimitiveType.Cylinder, root.transform, new Vector3(0, 0.6f, 0), new Vector3(0.06f, 0.6f, 0.06f), "Metal_Dark");
                Part("Bulb", PrimitiveType.Sphere, root.transform, new Vector3(0, 1.25f, 0), new Vector3(0.18f, 0.18f, 0.18f), "Glow_Cyan");
                SavePrefab(root, "Garden_Lamp");
            }
            {
                var root = new GameObject("Garden_Island");
                Part("Ground", PrimitiveType.Cylinder, root.transform, new Vector3(0, -0.3f, 0), new Vector3(1.6f, 0.15f, 1.6f), "Floor_Garden");
                BuildTree(root.transform, new Vector3(0, -0.15f, 0), "Tree_Leaves", "Tree_Leaves_Light");
                SavePrefab(root, "Garden_Island");
            }
            {
                var root = new GameObject("Grass");
                Part("BladeA", PrimitiveType.Quad, root.transform, new Vector3(0, 0.15f, 0), new Vector3(0.45f, 0.3f, 1f), "Grass");
                Part("BladeB", PrimitiveType.Quad, root.transform, new Vector3(0, 0.15f, 0), new Vector3(0.45f, 0.3f, 1f), "Grass", new Vector3(0, 90, 0));
                foreach (var r in root.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                SavePrefab(root, "Grass");
            }
            {
                var root = new GameObject("Flowers");
                for (int i = 0; i < 3; i++)
                {
                    var a = i * 2.1f;
                    var p = new Vector3(Mathf.Cos(a) * 0.15f, 0, Mathf.Sin(a) * 0.15f);
                    Part("Stem", PrimitiveType.Cylinder, root.transform, p + new Vector3(0, 0.1f, 0), new Vector3(0.02f, 0.1f, 0.02f), "Tree_Leaves");
                    Part("Bloom", PrimitiveType.Sphere, root.transform, p + new Vector3(0, 0.22f, 0), new Vector3(0.08f, 0.06f, 0.08f), "Flower");
                }
                SavePrefab(root, "Flowers");
            }

            // centrală
            {
                var root = new GameObject("Plant_Pillar");
                Part("Column", PrimitiveType.Cylinder, root.transform, new Vector3(0, -4f, 0), new Vector3(0.7f, 5.5f, 0.7f), "Metal_Dark");
                for (int i = 0; i < 3; i++)
                    Part("Ring", PrimitiveType.Cylinder, root.transform, new Vector3(0, 0.8f - i * 2.5f, 0), new Vector3(0.75f, 0.05f, 0.75f), "Glow_Orange");
                Part("Cap", PrimitiveType.Cylinder, root.transform, new Vector3(0, 1.55f, 0), new Vector3(0.9f, 0.08f, 0.9f), "Metal");
                SavePrefab(root, "Plant_Pillar");
            }
            {
                var root = new GameObject("Plant_Tower");
                MeshPart("Shell", "Prism6", root.transform, new Vector3(0, -8f, 0), new Vector3(2.2f, 9.2f, 2.2f), "Metal");
                Part("Glow", PrimitiveType.Cylinder, root.transform, new Vector3(0, 1.1f, 0), new Vector3(1.6f, 0.04f, 1.6f), "Glow_Cyan");
                SavePrefab(root, "Plant_Tower");
            }
            {
                var root = new GameObject("Plant_Pipes");
                Part("PipeA", PrimitiveType.Cylinder, root.transform, new Vector3(0, -0.6f, 0), new Vector3(0.25f, 1.5f, 0.25f), "Metal", new Vector3(0, 0, 90));
                Part("PipeB", PrimitiveType.Cylinder, root.transform, new Vector3(0, -0.95f, 0.35f), new Vector3(0.18f, 1.5f, 0.18f), "Metal_Dark", new Vector3(0, 0, 90));
                Part("Valve", PrimitiveType.Cylinder, root.transform, new Vector3(0.6f, -0.6f, 0), new Vector3(0.35f, 0.05f, 0.35f), "Glow_Orange", new Vector3(0, 0, 90));
                SavePrefab(root, "Plant_Pipes");
            }
            {
                var root = new GameObject("Plant_Backdrop");
                Part("Abyss", PrimitiveType.Cube, root.transform, new Vector3(0, -12f, 0), new Vector3(120f, 0.2f, 120f), "Abyss");
                for (int i = -3; i <= 3; i++)
                {
                    Part("LineX", PrimitiveType.Cube, root.transform, new Vector3(i * 8f, -11.85f, 0), new Vector3(0.12f, 0.05f, 120f), "Glow_Cyan");
                    Part("LineZ", PrimitiveType.Cube, root.transform, new Vector3(0, -11.85f, i * 8f), new Vector3(120f, 0.05f, 0.12f), "Glow_Cyan");
                }
                SavePrefab(root, "Plant_Backdrop");
            }
        }

        // ------------------------------------------------------------------ particule

        private static GameObject Fx(string name, Color a, Color b, int count, float speedMin, float speedMax, float life, float size,
                                     float gravity, ParticleSystemShapeType shape, float radius, float angle, string mat,
                                     bool stretch = false, Vector3 euler = default)
        {
            var root = new GameObject(name);
            root.transform.localEulerAngles = euler;
            var ps = root.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.duration = 1f;
            main.loop = false;
            main.playOnAwake = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.6f, life);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speedMin, speedMax);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.5f, size);
            main.startColor = new ParticleSystem.MinMaxGradient(a, b);
            main.gravityModifier = gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = count * 2;
            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
            var sh = ps.shape;
            sh.enabled = true;
            sh.shapeType = shape;
            sh.radius = radius;
            sh.angle = angle;
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.5f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var sz = ps.sizeOverLifetime;
            sz.enabled = true;
            sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0.2f));
            var r = root.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = M(mat);
            r.renderMode = stretch ? ParticleSystemRenderMode.Stretch : ParticleSystemRenderMode.Billboard;
            if (stretch) { r.lengthScale = 2.5f; r.velocityScale = 0.05f; }
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return root;
        }

        private static void Effects()
        {
            SavePrefab(Fx("FX_Collect", new Color(0.4f, 0.95f, 1f), new Color(0.9f, 1f, 1f), 36, 1.2f, 3f, 0.7f, 0.18f, -0.3f,
                ParticleSystemShapeType.Sphere, 0.2f, 0f, "FX_Soft_Add"), "FX_Collect");
            SavePrefab(Fx("FX_Activate", new Color(1f, 0.6f, 0.15f), new Color(1f, 0.85f, 0.4f), 30, 1.5f, 3.5f, 0.6f, 0.14f, 0.2f,
                ParticleSystemShapeType.Cone, 0.15f, 30f, "FX_Soft_Add", true, new Vector3(-90, 0, 0)), "FX_Activate");
            SavePrefab(Fx("FX_Success", new Color(0.35f, 1f, 0.6f), new Color(1f, 0.85f, 0.3f), 90, 2f, 5f, 1.4f, 0.2f, 0.35f,
                ParticleSystemShapeType.Cone, 0.3f, 35f, "FX_Soft_Add", false, new Vector3(-90, 0, 0)), "FX_Success");
            SavePrefab(Fx("FX_Teleport", new Color(0.7f, 0.4f, 1f), new Color(0.4f, 0.8f, 1f), 50, 1.5f, 3f, 0.7f, 0.15f, -0.2f,
                ParticleSystemShapeType.Cone, 0.4f, 2f, "FX_Soft_Add", true, new Vector3(-90, 0, 0)), "FX_Teleport");
            SavePrefab(Fx("FX_Splash", new Color(0.7f, 0.9f, 1f, 0.9f), new Color(1f, 1f, 1f, 0.9f), 45, 2.5f, 4.5f, 0.8f, 0.16f, 1.2f,
                ParticleSystemShapeType.Cone, 0.25f, 25f, "FX_Soft_Alpha", false, new Vector3(-90, 0, 0)), "FX_Splash");
            SavePrefab(Fx("FX_Sparks", new Color(1f, 0.75f, 0.2f), new Color(1f, 0.35f, 0.1f), 30, 2.5f, 5.5f, 0.35f, 0.06f, 0.6f,
                ParticleSystemShapeType.Sphere, 0.05f, 0f, "FX_Soft_Add", true), "FX_Sparks");
        }

        private static void AudioManagerPrefab(SoundLibrary sounds)
        {
            var root = new GameObject("AudioManager");
            var am = root.AddComponent<AudioManager>();
            var music = root.AddComponent<AudioSource>();
            music.playOnAwake = false; music.loop = true; music.spatialBlend = 0f; music.priority = 0;
            var sfx = root.AddComponent<AudioSource>();
            sfx.playOnAwake = false; sfx.loop = false; sfx.spatialBlend = 0f;
            SetRef(am, "library", sounds);
            SetRef(am, "musicSource", music);
            SetRef(am, "sfxSource", sfx);
            SavePrefab(root, "AudioManager");
        }
    }
}
