using CodeBot.Audio;
using CodeBot.Core;
using CodeBot.Data;
using CodeBot.Gameplay;
using CodeBot.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using U = CodeBot.EditorTools.UiBuilder;

namespace CodeBot.EditorTools
{
    /// <summary>
    /// Generează scenele MainMenu și Game: lumini, cameră, post-procesare, Canvas-ul cu toate panourile
    /// și legăturile dintre componente (prin SerializedObject, ca în Inspector).
    /// </summary>
    public static class SceneGen
    {
        public const string Folder = "Assets/CodeBot/Scenes";
        public const string MenuPath = Folder + "/MainMenu.unity";
        public const string GamePath = Folder + "/Game.unity";
        public const string PostFxPath = "Assets/CodeBot/Generated/Rendering/PostFX.asset";

        // ------------------------------------------------------------------ comune

        public static VolumeProfile PostFx()
        {
            GenGuard.EnsureFolder("Assets/CodeBot/Generated/Rendering");
            var existing = AssetDatabase.LoadAssetAtPath<VolumeProfile>(PostFxPath);
            if (existing != null && !GenGuard.CanWrite(PostFxPath)) return existing;
            if (existing != null) AssetDatabase.DeleteAsset(PostFxPath);
            var p = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(p, PostFxPath);
            var bloom = p.Add<Bloom>(true);
            bloom.threshold.Override(1.0f);
            bloom.intensity.Override(0.45f);
            bloom.scatter.Override(0.6f);
            var tone = p.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.Neutral);
            var vig = p.Add<Vignette>(true);
            vig.intensity.Override(0.22f);
            vig.smoothness.Override(0.5f);
            var ca = p.Add<ColorAdjustments>(true);
            ca.saturation.Override(8f);
            ca.contrast.Override(6f);
            foreach (var c in p.components) { c.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy; AssetDatabase.AddObjectToAsset(c, p); }
            EditorUtility.SetDirty(p);
            AssetDatabase.SaveAssets();
            GenGuard.Record(PostFxPath);
            return p;
        }

        private static Light Sun(float intensity, Vector3 euler)
        {
            var go = new GameObject("Sun");
            go.transform.rotation = Quaternion.Euler(euler);
            var l = go.AddComponent<Light>();
            l.type = LightType.Directional;
            l.intensity = intensity;
            l.color = new Color(1f, 0.97f, 0.92f);
            l.shadows = LightShadows.Soft;
            l.shadowStrength = 0.75f;
            l.shadowBias = 0.03f;
            l.shadowNormalBias = 0.3f;
            go.AddComponent<UniversalAdditionalLightData>();
            return l;
        }

        private static Camera MainCamera(bool ortho)
        {
            var go = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = go.AddComponent<Camera>();
            cam.orthographic = ortho;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 200f;
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.fieldOfView = 40f;
            go.AddComponent<AudioListener>();
            var data = go.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
            return cam;
        }

        private static void GlobalVolume(VolumeProfile profile)
        {
            var go = new GameObject("Global Volume");
            var v = go.AddComponent<Volume>();
            v.isGlobal = true;
            v.sharedProfile = profile;
        }

        private static void EventSystem()
        {
            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
            var m = go.AddComponent<InputSystemUIInputModule>();
            m.AssignDefaultActions();
        }

        private static void AudioManagerInstance()
        {
            var prefab = PrefabGen.Get("AudioManager");
            PrefabUtility.InstantiatePrefab(prefab);
        }

        private static Canvas Canvas(string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5;
            var c = go.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.pixelPerfect = false;
            var s = go.AddComponent<CanvasScaler>();
            s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            s.referenceResolution = new Vector2(1920, 1080);
            s.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            s.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return c;
        }

        /// <summary>Panou modal: fundal întunecat pe tot ecranul (blochează click-urile) + card centrat.</summary>
        private static OverlayPanel Overlay(string name, Transform canvas, Vector2 size, out RectTransform card)
        {
            var root = U.Rect(name, canvas).Stretch();
            U.Img(root, new Color(0.01f, 0.02f, 0.04f, 0.72f), null, true);
            root.gameObject.AddComponent<CanvasGroup>();
            var panel = root.gameObject.AddComponent<OverlayPanel>();
            card = U.Rect("Card", root).Fixed(new Vector2(0.5f, 0.5f), Vector2.zero, size);
            U.Img(card, U.CardColor, U.Rounded, true);
            var border = U.Rect("Border", card).Stretch();
            U.Img(border, new Color(0.3f, 0.7f, 1f, 0.35f), U.Outline);
            border.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            card.VLayout(18, U.Pad(40, 34));
            return panel;
        }

        private static RectTransform Row(string name, Transform parent, float height, float spacing = 14, bool expand = true)
        {
            var r = U.Rect(name, parent);
            r.HLayout(spacing, null, TextAnchor.MiddleCenter, expand);
            r.Layout(prefH: height, minH: height);
            return r;
        }

        private static TextMeshProUGUI Title(Transform parent, string text, float size = 44, Color? color = null)
        {
            var t = U.Txt("Title", parent, text, size, color ?? Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            t.Layout(prefH: size * 1.35f);
            return t;
        }

        private static SettingsPanelUI Settings(Transform parent)
        {
            var root = U.Rect("Settings", parent);
            root.VLayout(10);
            var ui = root.gameObject.AddComponent<SettingsPanelUI>();
            Slider SliderRow(string label, out TextMeshProUGUI value)
            {
                var row = Row(label, root, 52, 16, false);
                var l = U.Txt("Label", row, label, 26);
                l.Layout(prefW: 230);
                var s = U.MakeSlider("Slider", row);
                s.Layout(flexW: 1);
                value = U.Txt("Value", row, "80%", 26, U.MutedText, TextAlignmentOptions.Right);
                value.Layout(prefW: 90);
                return s;
            }
            var master = SliderRow("Volum general", out var mv);
            var music = SliderRow("Muzică", out var muv);
            var sfx = SliderRow("Efecte sonore", out var sv);
            var toggle = U.MakeToggle("Fullscreen", root, "Ecran complet (desktop)");
            toggle.Layout(prefH: 46);
            U.Set(ui, "masterSlider", master); U.Set(ui, "musicSlider", music); U.Set(ui, "sfxSlider", sfx);
            U.Set(ui, "masterValue", mv); U.Set(ui, "musicValue", muv); U.Set(ui, "sfxValue", sv);
            U.Set(ui, "fullscreenToggle", toggle);
            // sunet de test la eliberarea sliderului de efecte
            var trigger = sfx.gameObject.AddComponent<EventTrigger>();
            var entry = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
            UnityEditor.Events.UnityEventTools.AddVoidPersistentListener(entry.callback, ui.PreviewSfx);
            trigger.triggers.Add(entry);
            return ui;
        }

        private static void SaveScene(Scene scene, string path)
        {
            GenGuard.EnsureFolder(Folder);
            if (!GenGuard.CanWrite(path))
            {
                Debug.LogWarning($"[CodeBot] Scena {path} a fost modificată manual – nu o suprascriu.");
                return;
            }
            EditorSceneManager.SaveScene(scene, path);
            GenGuard.Record(path);
        }

        // ------------------------------------------------------------------ meniul principal

        public static void BuildMainMenu(GameResources res, UISkin skin, VolumeProfile fx)
        {
            if (System.IO.File.Exists(MenuPath) && !GenGuard.CanWrite(MenuPath)) return;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // NewScene(Single) descarcă asset-urile nefolosite: reîncărcăm referințele după crearea scenei
            res = AssetDatabase.LoadAssetAtPath<GameResources>(DataGen.ResourcesPath);
            skin = AssetDatabase.LoadAssetAtPath<UISkin>(DataGen.SkinPath);
            fx = AssetDatabase.LoadAssetAtPath<VolumeProfile>(PostFxPath);
            U.Init(AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontGen.FontAssetPath));

            // decor 3D: robotul pe o platformă din laborator
            var lab = res.Theme(Zone.Laboratory);
            RenderSettings.skybox = lab.skybox;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = lab.ambientSky;
            RenderSettings.ambientEquatorColor = lab.ambientEquator;
            RenderSettings.ambientGroundColor = lab.ambientGround;
            var sun = Sun(1.3f, new Vector3(42f, -150f, 0f));
            RenderSettings.sun = sun;

            var cam = MainCamera(false);
            var target = new Vector3(-1.9f, 0.75f, 0f);
            cam.transform.position = target + new Vector3(-1.2f, 2.6f, -5.6f);
            cam.transform.LookAt(target);
            cam.backgroundColor = lab.cameraBackground;
            GlobalVolume(fx);

            var showcase = new GameObject("Showcase").transform;
            for (int x = -2; x <= 2; x++)
                for (int z = -2; z <= 2; z++)
                {
                    if (Mathf.Abs(x) == 2 && Mathf.Abs(z) == 2) continue;
                    var f = (GameObject)PrefabUtility.InstantiatePrefab(res.floorPrefab, showcase);
                    f.transform.position = new Vector3(x, 0, z);
                    var r = f.GetComponentInChildren<Renderer>();
                    r.sharedMaterial = (x + z) % 2 == 0 ? lab.floorMaterial : lab.floorAltMaterial;
                }
            void Put(GameObject prefab, Vector3 pos, float yaw)
            {
                var g = (GameObject)PrefabUtility.InstantiatePrefab(prefab, showcase);
                g.transform.position = pos;
                g.transform.rotation = Quaternion.Euler(0, yaw, 0);
            }
            Put(res.robotPrefab, new Vector3(0, 0, 0), 200f);
            Put(res.energyPrefab, new Vector3(1, 0, -1), 0);
            Put(res.goalPrefab, new Vector3(1, 0, 1), 0);
            Put(res.consolePrefab, new Vector3(-1, 0, 1), 180);
            foreach (var d in new[] { new Vector3(-2.2f, 0, 3.2f), new Vector3(-1.1f, 0, 3.2f), new Vector3(1.6f, 0, 3.4f) })
                Put(lab.decorPrefabs[0], d, 180);
            Put(lab.decorPrefabs[2], new Vector3(3.2f, 0, 1.6f), 0);
            Put(lab.decorPrefabs[1], new Vector3(-3.4f, 0, 1.2f), 90);
            if (lab.backdropPrefab != null) Put(lab.backdropPrefab, Vector3.zero, 0);

            AudioManagerInstance();
            EventSystem();

            // interfața
            var canvas = Canvas("MenuCanvas");
            var ui = canvas.gameObject.AddComponent<MainMenuUI>();

            var left = U.Rect("LeftColumn", canvas.transform).Place(new Vector2(0, 0), new Vector2(0, 1), new Vector2(90, 90), new Vector2(690, -90));
            left.VLayout(18, null, false, TextAnchor.MiddleLeft);
            var logo = U.Txt("Logo", left, "CodeBot", 120, U.Cyan, TextAlignmentOptions.Left, FontStyles.Bold);
            logo.Layout(prefH: 140);
            logo.textWrappingMode = TextWrappingModes.NoWrap;
            var sub = U.Txt("Subtitle", left, "Programează robotul", 44, U.Accent, TextAlignmentOptions.Left, FontStyles.Bold);
            sub.Layout(prefH: 60);
            var progress = U.Txt("Progress", left, "", 24, U.MutedText);
            progress.Layout(prefH: 70);
            Button MenuButton(string n, string label, Sprite icon, Color c, out TextMeshProUGUI t)
            {
                var b = U.IconButton(n, left, label, icon, c, 32, out t);
                b.Layout(prefH: 76);
                return b;
            }
            var play = MenuButton("Play", "Joacă", TextureGen.LoadSprite("icon_play"), new Color(0.12f, 0.55f, 0.9f), out var playLabel);
            var levels = MenuButton("Levels", "Selectare nivel", TextureGen.LoadSprite("icon_star"), U.ButtonColor, out _);
            var howTo = MenuButton("HowTo", "Cum se joacă", TextureGen.LoadSprite("icon_help"), U.ButtonColor, out _);
            var settingsBtn = MenuButton("Settings", "Setări", TextureGen.LoadSprite("icon_interact"), U.ButtonColor, out _);
            var quit = MenuButton("Quit", "Ieșire", TextureGen.LoadSprite("icon_stop"), new Color(0.45f, 0.2f, 0.22f), out _);

            var footer = U.Txt("Footer", canvas.transform,
                "Proiect de semestru · Sisteme de programare vizuală · Lupu Denisa Eleonora, grupa 22C41B · UGAL, 2026",
                20, new Color(0.75f, 0.82f, 0.9f, 0.8f), TextAlignmentOptions.BottomRight);
            footer.rectTransform.Place(new Vector2(0, 0), new Vector2(1, 0), new Vector2(40, 20), new Vector2(-40, 60));

            // selectare nivel
            var levelsPanel = Overlay("LevelsPanel", canvas.transform, new Vector2(1560, 900), out var lcard);
            Title(lcard, "Selectare nivel");
            var cols = U.Rect("Columns", lcard);
            cols.HLayout(24, null, TextAnchor.UpperCenter);
            cols.Layout(flexH: 1);
            var zoneCols = new RectTransform[3];
            var zoneColors = new[] { new Color(0.2f, 0.7f, 1f), new Color(0.35f, 0.85f, 0.45f), new Color(1f, 0.55f, 0.15f) };
            for (int z = 0; z < 3; z++)
            {
                var col = U.Rect("Zone" + (z + 1), cols);
                col.VLayout(12, null, false, TextAnchor.UpperCenter);
                var h = U.Txt("Header", col, ZoneNames.FullName((Zone)z), 28, zoneColors[z], TextAlignmentOptions.Center, FontStyles.Bold);
                h.Layout(prefH: 44);
                zoneCols[z] = col;
            }
            var template = LevelButton(zoneCols[0], skin);
            var levelsBack = U.Btn("Back", lcard, "Înapoi", U.ButtonColor, 28);
            levelsBack.Layout(prefH: 64);

            // cum se joacă
            var howPanel = Overlay("HowToPanel", canvas.transform, new Vector2(1240, 860), out var hcard);
            Title(hcard, "Cum se joacă");
            var howBody = U.Txt("Body", hcard, "", 27);
            howBody.Layout(flexH: 1); howBody.alignment = TextAlignmentOptions.TopLeft;
            howBody.overflowMode = TextOverflowModes.Overflow;
            howBody.enableAutoSizing = true; howBody.fontSizeMax = 27; howBody.fontSizeMin = 18;
            var navRow = Row("Nav", hcard, 64);
            var prev = U.Btn("Prev", navRow, "« Pagina anterioară", U.ButtonColor, 26);
            var page = U.Txt("Page", navRow, "1 / 6", 26, U.MutedText, TextAlignmentOptions.Center);
            var next = U.Btn("Next", navRow, "Pagina următoare »", U.ButtonColor, 26);
            var howBack = U.Btn("Close", navRow, "Închide", new Color(0.12f, 0.55f, 0.9f), 26);

            // setări
            var setPanel = Overlay("SettingsPanel", canvas.transform, new Vector2(920, 640), out var scard);
            Title(scard, "Setări");
            var settings = Settings(scard);
            var spacer = U.Rect("Spacer", scard); spacer.Layout(flexH: 1);
            var setRow = Row("Buttons", scard, 64);
            var reset = U.Btn("ResetProgress", setRow, "Resetează progresul", U.Red, 26);
            var setBack = U.Btn("Back", setRow, "Înapoi", new Color(0.12f, 0.55f, 0.9f), 26);

            // confirmare
            var confirmPanel = Overlay("ConfirmDialog", canvas.transform, new Vector2(820, 380), out var ccard);
            Title(ccard, "Confirmare", 38, U.Accent);
            var msg = U.Txt("Message", ccard, "", 26, U.TextColor, TextAlignmentOptions.Center);
            msg.Layout(flexH: 1);
            var cRow = Row("Buttons", ccard, 64);
            var yes = U.Btn("Yes", cRow, "Da, șterge", U.Red, 26);
            var no = U.Btn("No", cRow, "Anulează", U.ButtonColor, 26);
            var confirm = confirmPanel.gameObject.AddComponent<ConfirmDialog>();
            U.Set(confirm, "message", msg); U.Set(confirm, "yesButton", yes); U.Set(confirm, "noButton", no);

            U.Set(ui, "catalog", res.catalog);
            U.Set(ui, "playButton", play); U.Set(ui, "playLabel", playLabel);
            U.Set(ui, "levelsButton", levels); U.Set(ui, "howToButton", howTo);
            U.Set(ui, "settingsButton", settingsBtn); U.Set(ui, "quitButton", quit);
            U.Set(ui, "progressText", progress);
            U.Set(ui, "levelsPanel", levelsPanel);
            U.SetArray(ui, "zoneColumns", zoneCols);
            U.Set(ui, "levelButtonTemplate", template);
            U.Set(ui, "levelsBack", levelsBack);
            U.Set(ui, "howToPanel", howPanel); U.Set(ui, "howToBody", howBody); U.Set(ui, "howToPage", page);
            U.Set(ui, "howToPrev", prev); U.Set(ui, "howToNext", next); U.Set(ui, "howToBack", howBack);
            U.Set(ui, "settingsPanel", setPanel); U.Set(ui, "settings", settings);
            U.Set(ui, "resetProgressButton", reset); U.Set(ui, "settingsBack", setBack);
            U.Set(ui, "confirm", confirm);

            SaveScene(scene, MenuPath);
        }

        private static LevelButtonView LevelButton(Transform parent, UISkin skin)
        {
            var b = U.Btn("LevelButtonTemplate", parent, "", U.ButtonColor, 24, out var lbl);
            Object.DestroyImmediate(lbl.gameObject);
            var rt = (RectTransform)b.transform;
            rt.Layout(prefH: 132);
            var img = b.GetComponent<Image>();
            var cb = b.colors; cb.normalColor = Color.white; cb.highlightedColor = new Color(1.15f, 1.15f, 1.15f); cb.selectedColor = Color.white;
            cb.disabledColor = new Color(0.75f, 0.75f, 0.75f, 0.85f); b.colors = cb;

            var circle = U.Rect("NumberBg", rt).Place(new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, Vector2.zero);
            circle.pivot = new Vector2(0, 0.5f); circle.sizeDelta = new Vector2(78, 78); circle.anchoredPosition = new Vector2(18, 0);
            U.Img(circle, new Color(0, 0, 0, 0.35f), U.Circle);
            var number = U.Txt("Number", circle, "1", 38, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            number.rectTransform.Stretch();
            var title = U.Txt("Title", rt, "Titlu", 27, Color.white, TextAlignmentOptions.BottomLeft, FontStyles.Bold);
            title.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(1, 1), new Vector2(112, 0), new Vector2(-56, -14));
            var info = U.Txt("Info", rt, "Disponibil", 21, new Color(0.85f, 0.9f, 1f, 0.85f), TextAlignmentOptions.TopLeft);
            info.rectTransform.Place(new Vector2(0, 0), new Vector2(1, 0.5f), new Vector2(112, 14), new Vector2(-56, -4));
            Image Icon(string n, Sprite s)
            {
                var r = U.Rect(n, rt).Place(new Vector2(1, 0.5f), new Vector2(1, 0.5f), Vector2.zero, Vector2.zero);
                r.pivot = new Vector2(1, 0.5f); r.sizeDelta = new Vector2(34, 34); r.anchoredPosition = new Vector2(-16, 0);
                return U.Img(r, Color.white, s);
            }
            var lockI = Icon("Lock", skin.lockIcon);
            var checkI = Icon("Check", skin.checkIcon);
            checkI.color = new Color(0.5f, 1f, 0.6f);
            var view = b.gameObject.AddComponent<LevelButtonView>();
            U.Set(view, "button", b); U.Set(view, "background", img);
            U.Set(view, "numberText", number); U.Set(view, "titleText", title); U.Set(view, "infoText", info);
            U.Set(view, "lockIcon", lockI); U.Set(view, "checkIcon", checkI);
            return view;
        }

        // ------------------------------------------------------------------ scena de joc

        public static void BuildGame(GameResources res, UISkin skin, VolumeProfile fx)
        {
            if (System.IO.File.Exists(GamePath) && !GenGuard.CanWrite(GamePath)) return;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // NewScene(Single) descarcă asset-urile nefolosite: reîncărcăm referințele după crearea scenei
            res = AssetDatabase.LoadAssetAtPath<GameResources>(DataGen.ResourcesPath);
            skin = AssetDatabase.LoadAssetAtPath<UISkin>(DataGen.SkinPath);
            fx = AssetDatabase.LoadAssetAtPath<VolumeProfile>(PostFxPath);
            U.Init(AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontGen.FontAssetPath));
            var lab = res.Theme(Zone.Laboratory);
            RenderSettings.skybox = lab.skybox;

            var sun = Sun(1.25f, new Vector3(55f, -30f, 0f));
            RenderSettings.sun = sun;
            var cam = MainCamera(true);
            var rig = cam.gameObject.AddComponent<CameraRig>();
            GlobalVolume(fx);

            var levelRoot = new GameObject("Level").transform;
            var ctrlGo = new GameObject("LevelController");
            var ctrl = ctrlGo.AddComponent<LevelController>();
            U.Set(ctrl, "resources", res);
            U.Set(ctrl, "levelRoot", levelRoot);
            U.Set(ctrl, "cameraRig", rig);
            U.Set(ctrl, "sun", sun);

            AudioManagerInstance();
            EventSystem();

            var canvas = Canvas("GameCanvas");
            var gameUI = canvas.gameObject.AddComponent<GameUI>();
            var input = canvas.gameObject.AddComponent<GameInput>();
            U.Set(input, "gameUI", gameUI);
            U.Set(input, "cameraRig", rig);
            U.Set(gameUI, "controller", ctrl);
            U.Set(gameUI, "cameraRig", rig);

            // ---------------- bara de sus
            var top = U.Rect("TopBar", canvas.transform).Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(16, -158), new Vector2(-576, -16));
            U.Img(top, U.PanelColor, U.Rounded, true);
            top.HLayout(18, U.Pad(24, 14), TextAnchor.MiddleLeft, false);
            var info = U.Rect("Info", top); info.VLayout(2, null, false, TextAnchor.MiddleLeft); info.Layout(prefW: 10, flexW: 1);
            var zoneText = U.Txt("Zone", info, "Zona 1 · Laboratorul", 21, U.Accent, TextAlignmentOptions.Left, FontStyles.Bold);
            zoneText.Layout(prefH: 28);
            var levelText = U.Txt("Level", info, "Nivelul 1", 32, Color.white, TextAlignmentOptions.Left, FontStyles.Bold);
            levelText.Layout(prefH: 42);
            levelText.textWrappingMode = TextWrappingModes.NoWrap;
            var objective = U.Txt("Objective", info, "Obiectiv", 22, new Color(0.75f, 0.92f, 1f));
            objective.Layout(prefH: 56);
            objective.enableAutoSizing = true; objective.fontSizeMax = 22; objective.fontSizeMin = 16;

            var stats = U.Rect("Stats", top); stats.VLayout(4, null, false, TextAnchor.MiddleLeft); stats.Layout(prefW: 260, minW: 260);
            var energy = IconText(stats, "Energy", "Energie: 0 / 0", TextureGen.LoadSprite("icon_energy"), 26, U.Cyan);
            var attempts = U.Txt("Attempts", stats, "Încercări: 0", 22, U.MutedText); attempts.Layout(prefH: 30);
            var step = U.Txt("Step", stats, "Pas: –", 22, U.MutedText); step.Layout(prefH: 30);

            var tb = U.Rect("Buttons", top); tb.VLayout(8, null, false, TextAnchor.MiddleCenter); tb.Layout(prefW: 170, minW: 170);
            var pauseBtn = U.IconButton("Pause", tb, "Pauză", TextureGen.LoadSprite("icon_pause"), U.ButtonColor, 22, out _); pauseBtn.Layout(prefH: 38);
            var helpBtn = U.IconButton("Help", tb, "Ajutor", TextureGen.LoadSprite("icon_help"), U.ButtonColor, 22, out _); helpBtn.Layout(prefH: 38);
            var hintBtn = U.IconButton("Hint", tb, "Indiciu", TextureGen.LoadSprite("icon_hint"), new Color(0.5f, 0.38f, 0.12f), 22, out _); hintBtn.Layout(prefH: 38);

            // ---------------- panoul programului (dreapta)
            var right = U.Rect("ProgramPanel", canvas.transform).Place(new Vector2(1, 0), new Vector2(1, 1), new Vector2(-560, 16), new Vector2(-16, -16));
            U.Img(right, U.PanelColor, U.Rounded, true);
            right.VLayout(10, U.Pad(18, 16));
            var program = right.gameObject.AddComponent<ProgramPanelUI>();

            var header = Row("Header", right, 44, 10, false);
            var pTitle = U.Txt("Title", header, "Program", 32, Color.white, TextAlignmentOptions.Left, FontStyles.Bold);
            pTitle.Layout(flexW: 1);
            var blockCount = U.Txt("BlockCount", header, "Blocuri: 0", 24, U.MutedText, TextAlignmentOptions.Right);
            blockCount.Layout(prefW: 260);

            var palLabel = U.Txt("PaletteLabel", right, "Comenzi (click sau tastele 1–8):", 21, U.MutedText);
            palLabel.Layout(prefH: 28);
            var palette = U.Rect("Palette", right);
            var grid = palette.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(255, 54);
            grid.spacing = new Vector2(10, 8);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 2;
            var palFit = palette.gameObject.AddComponent<ContentSizeFitter>();
            palFit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var paletteButtons = new System.Collections.Generic.List<Object>();
            foreach (CommandType t in System.Enum.GetValues(typeof(CommandType)))
                paletteButtons.Add(PaletteButton(palette, t));

            var listLabel = U.Txt("ListLabel", right, "Program (click pe un bloc pentru a-l selecta):", 21, U.MutedText);
            listLabel.Layout(prefH: 28);
            var scroll = U.Scroll("ProgramList", right, out var content, 6);
            scroll.Layout(flexH: 1, minH: 160);
            var empty = U.Txt("EmptyHint", scroll.transform, "Programul este gol.\nAdaugă comenzi din paleta de mai sus.", 23, U.MutedText, TextAlignmentOptions.Center);
            empty.rectTransform.Stretch(20, 20, 20, 20);
            var block = BlockTemplate(content);

            var current = U.Txt("CurrentCommand", right, "", 21, new Color(1f, 0.85f, 0.45f));
            current.Layout(prefH: 56);
            current.enableAutoSizing = true; current.fontSizeMax = 21; current.fontSizeMin = 15;

            var editRow = Row("EditButtons", right, 50, 8);
            var delSel = U.Btn("DeleteSelected", editRow, "Șterge selectat", U.ButtonColor, 21);
            var delLast = U.Btn("DeleteLast", editRow, "Șterge ultimul", U.ButtonColor, 21);
            var clear = U.Btn("Clear", editRow, "Golește", new Color(0.45f, 0.22f, 0.22f), 21);

            var runRow = Row("RunButtons", right, 66, 8, false);
            var run = U.IconButton("Run", runRow, "Execută", TextureGen.LoadSprite("icon_play"), U.Green, 28, out _);
            run.Layout(flexW: 1.6f);
            var pause = U.Btn("Pause", runRow, "Pauză", U.ButtonColor, 22, out var pauseLabel);
            pause.Layout(flexW: 1);
            var stop = U.IconButton("Stop", runRow, "Reset", TextureGen.LoadSprite("icon_stop"), new Color(0.6f, 0.3f, 0.12f), 22, out _);
            stop.Layout(flexW: 1);
            var speed = U.Btn("Speed", runRow, "Viteză 1×", U.ButtonColor, 20, out var speedLabel);
            speed.Layout(flexW: 1);

            var keys = U.Txt("Shortcuts", right, "Enter execută · Spațiu pauză · R reset · Tab viteză\nDel/Backspace șterge · Q/E rotire · F centrare · Esc meniu", 17, new Color(0.6f, 0.68f, 0.78f));
            keys.Layout(prefH: 50);

            U.Set(program, "skin", skin);
            U.SetArray(program, "paletteButtons", paletteButtons.ToArray());
            U.Set(program, "listContent", content);
            U.Set(program, "scroll", scroll);
            U.Set(program, "blockTemplate", block);
            U.Set(program, "emptyHint", empty.gameObject);
            U.Set(program, "deleteSelectedButton", delSel);
            U.Set(program, "deleteLastButton", delLast);
            U.Set(program, "clearButton", clear);
            U.Set(program, "runButton", run);
            U.Set(program, "pauseButton", pause);
            U.Set(program, "pauseLabel", pauseLabel);
            U.Set(program, "stopButton", stop);
            U.Set(program, "speedButton", speed);
            U.Set(program, "speedLabel", speedLabel);
            U.Set(program, "blockCountText", blockCount);
            U.Set(program, "currentCommandText", current);

            // ---------------- stânga jos: mesaje + ritmul laserelor
            var bottom = U.Rect("BottomLeft", canvas.transform).Place(new Vector2(0, 0), new Vector2(0, 0), new Vector2(16, 16), new Vector2(836, 16));
            bottom.pivot = new Vector2(0, 0);
            bottom.VLayout(8, null, false, TextAnchor.LowerLeft);
            var bottomFit = bottom.gameObject.AddComponent<ContentSizeFitter>();
            bottomFit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var timeline = LaserTimeline(bottom);
            var statusBg = U.Rect("Status", bottom);
            U.Img(statusBg, new Color(0.05f, 0.07f, 0.1f, 0.75f), U.Rounded);
            statusBg.Layout(prefH: 58);
            var status = U.Txt("StatusText", statusBg, "", 23);
            status.rectTransform.Stretch(18, 18, 6, 6);
            status.alignment = TextAlignmentOptions.MidlineLeft;
            status.enableAutoSizing = true; status.fontSizeMax = 23; status.fontSizeMin = 15;

            U.Set(gameUI, "programPanel", program);
            U.Set(gameUI, "laserTimeline", timeline);
            U.Set(gameUI, "topBar", top);
            U.Set(gameUI, "rightPanel", right);
            U.Set(gameUI, "bottomLeft", bottom);
            U.Set(gameUI, "zoneText", zoneText); U.Set(gameUI, "levelText", levelText); U.Set(gameUI, "objectiveText", objective);
            U.Set(gameUI, "energyText", energy); U.Set(gameUI, "attemptsText", attempts); U.Set(gameUI, "stepText", step);
            U.Set(gameUI, "statusText", status);
            U.Set(gameUI, "pauseButton", pauseBtn); U.Set(gameUI, "helpButton", helpBtn); U.Set(gameUI, "hintButton", hintBtn);

            // ---------------- panouri
            var blue = new Color(0.12f, 0.55f, 0.9f);

            var intro = Overlay("IntroPanel", canvas.transform, new Vector2(1080, 700), out var icard);
            var introZone = U.Txt("Zone", icard, "", 26, U.Accent, TextAlignmentOptions.Center, FontStyles.Bold); introZone.Layout(prefH: 34);
            var introTitle = Title(icard, "", 46);
            var introObj = U.Txt("Objective", icard, "", 28, U.Cyan, TextAlignmentOptions.Center, FontStyles.Bold); introObj.Layout(prefH: 78);
            var introBody = U.Txt("Body", icard, "", 25); introBody.Layout(flexH: 1); introBody.alignment = TextAlignmentOptions.TopLeft;
            introBody.enableAutoSizing = true; introBody.fontSizeMax = 25; introBody.fontSizeMin = 17;
            var introStart = U.Btn("Start", icard, "Începe", blue, 30); introStart.Layout(prefH: 70);
            U.Set(gameUI, "introPanel", intro); U.Set(gameUI, "introZone", introZone); U.Set(gameUI, "introTitle", introTitle);
            U.Set(gameUI, "introObjective", introObj); U.Set(gameUI, "introBody", introBody); U.Set(gameUI, "introStart", introStart);

            var win = Overlay("WinPanel", canvas.transform, new Vector2(860, 520), out var wcard);
            var winIcon = U.Rect("Star", wcard); U.Img(winIcon, new Color(1f, 0.8f, 0.3f), TextureGen.LoadSprite("icon_star")); winIcon.Layout(prefH: 80);
            winIcon.GetComponent<Image>().preserveAspect = true;
            var winTitle = Title(wcard, "Nivel reușit!", 48, new Color(0.45f, 1f, 0.6f));
            var winStats = U.Txt("Stats", wcard, "", 28, U.TextColor, TextAlignmentOptions.Center); winStats.Layout(flexH: 1);
            var wRow = Row("Buttons", wcard, 68);
            var winNext = U.Btn("Next", wRow, "Următorul nivel", U.Green, 26);
            var winReplay = U.Btn("Replay", wRow, "Rejoacă", U.ButtonColor, 26);
            var winMenu = U.Btn("Menu", wRow, "Meniu", U.ButtonColor, 26);
            U.Set(gameUI, "winPanel", win); U.Set(gameUI, "winTitle", winTitle); U.Set(gameUI, "winStats", winStats);
            U.Set(gameUI, "winNext", winNext); U.Set(gameUI, "winReplay", winReplay); U.Set(gameUI, "winMenu", winMenu);

            var fail = Overlay("FailPanel", canvas.transform, new Vector2(900, 520), out var fcard);
            var failTitle = Title(fcard, "", 44, new Color(1f, 0.55f, 0.45f));
            var failBody = U.Txt("Body", fcard, "", 27, U.TextColor, TextAlignmentOptions.Center); failBody.Layout(flexH: 1);
            failBody.enableAutoSizing = true; failBody.fontSizeMax = 27; failBody.fontSizeMin = 18;
            var fRow = Row("Buttons", fcard, 68);
            var failRetry = U.Btn("Retry", fRow, "Reîncearcă", blue, 28);
            var failMenu = U.Btn("Menu", fRow, "Meniu", U.ButtonColor, 26);
            U.Set(gameUI, "failPanel", fail); U.Set(gameUI, "failTitle", failTitle); U.Set(gameUI, "failBody", failBody);
            U.Set(gameUI, "failRetry", failRetry); U.Set(gameUI, "failMenu", failMenu);

            var pausePanel = Overlay("PausePanel", canvas.transform, new Vector2(860, 800), out var pcard);
            Title(pcard, "Pauză");
            Button PB(string n, string l, Color c) { var b = U.Btn(n, pcard, l, c, 28); b.Layout(prefH: 62); return b; }
            var pResume = PB("Resume", "Continuă", blue);
            var pRestart = PB("Restart", "Resetează nivelul (păstrează programul)", U.ButtonColor);
            var pHelp = PB("Help", "Cum se joacă", U.ButtonColor);
            var pMenu = PB("Menu", "Meniul principal", new Color(0.45f, 0.2f, 0.22f));
            var sepT = U.Txt("SettingsTitle", pcard, "Setări audio", 28, U.Accent, TextAlignmentOptions.Left, FontStyles.Bold); sepT.Layout(prefH: 40);
            var pSettings = Settings(pcard);
            U.Set(gameUI, "pausePanel", pausePanel); U.Set(gameUI, "pauseResume", pResume); U.Set(gameUI, "pauseRestart", pRestart);
            U.Set(gameUI, "pauseHelp", pHelp); U.Set(gameUI, "pauseMenu", pMenu); U.Set(gameUI, "pauseSettings", pSettings);

            var help = Overlay("HelpPanel", canvas.transform, new Vector2(1280, 880), out var hcard);
            Title(hcard, "Ajutor – reguli și comenzi");
            var helpBody = U.Txt("Body", hcard, "", 24); helpBody.Layout(flexH: 1); helpBody.alignment = TextAlignmentOptions.TopLeft;
            helpBody.enableAutoSizing = true; helpBody.fontSizeMax = 24; helpBody.fontSizeMin = 15;
            var helpClose = U.Btn("Close", hcard, "Închide (Esc)", blue, 26); helpClose.Layout(prefH: 62);
            U.Set(gameUI, "helpPanel", help); U.Set(gameUI, "helpBody", helpBody); U.Set(gameUI, "helpClose", helpClose);

            var hint = Overlay("HintPanel", canvas.transform, new Vector2(860, 440), out var hicard);
            Title(hicard, "Indiciu", 42, new Color(1f, 0.8f, 0.35f));
            var hintBody = U.Txt("Body", hicard, "", 27, U.TextColor, TextAlignmentOptions.Center); hintBody.Layout(flexH: 1);
            var hintClose = U.Btn("Close", hicard, "Am înțeles", blue, 26); hintClose.Layout(prefH: 62);
            U.Set(gameUI, "hintPanel", hint); U.Set(gameUI, "hintBody", hintBody); U.Set(gameUI, "hintClose", hintClose);

            var complete = Overlay("CompletePanel", canvas.transform, new Vector2(1040, 640), out var ccard);
            var cIcon = U.Rect("Star", ccard); U.Img(cIcon, new Color(1f, 0.8f, 0.3f), TextureGen.LoadSprite("icon_energy")); cIcon.Layout(prefH: 96);
            cIcon.GetComponent<Image>().preserveAspect = true;
            Title(ccard, "Stația a fost repornită!", 50, new Color(0.45f, 1f, 0.6f));
            var completeBody = U.Txt("Body", ccard, "", 27, U.TextColor, TextAlignmentOptions.Center); completeBody.Layout(flexH: 1);
            var cRow = Row("Buttons", ccard, 68);
            var cLevels = U.Btn("Levels", cRow, "Selectare nivel", blue, 26);
            var cMenu = U.Btn("Menu", cRow, "Meniul principal", U.ButtonColor, 26);
            U.Set(gameUI, "completePanel", complete); U.Set(gameUI, "completeBody", completeBody);
            U.Set(gameUI, "completeLevels", cLevels); U.Set(gameUI, "completeMenu", cMenu);

            SaveScene(scene, GamePath);
        }

        private static TextMeshProUGUI IconText(Transform parent, string name, string text, Sprite icon, float size, Color color)
        {
            var row = U.Rect(name, parent);
            row.Layout(prefH: size * 1.4f);
            var ic = U.Rect("Icon", row).Place(new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, Vector2.zero);
            ic.pivot = new Vector2(0, 0.5f); ic.sizeDelta = new Vector2(size * 1.1f, size * 1.1f);
            U.Img(ic, color, icon);
            var t = U.Txt("Text", row, text, size, color, TextAlignmentOptions.Left, FontStyles.Bold);
            t.rectTransform.Stretch(size * 1.4f, 0, 0, 0);
            t.alignment = TextAlignmentOptions.MidlineLeft;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            return t;
        }

        private static CommandButtonView PaletteButton(Transform parent, CommandType t)
        {
            var b = U.IconButton("Cmd_" + t, parent, CommandInfo.Label(t), null, Color.white, 23, out var label);
            var cb = b.colors; cb.normalColor = Color.white; cb.highlightedColor = new Color(1.2f, 1.2f, 1.2f); cb.selectedColor = Color.white;
            cb.disabledColor = new Color(0.55f, 0.55f, 0.55f, 0.6f); b.colors = cb;
            var icon = b.transform.Find("Icon").GetComponent<Image>();
            label.rectTransform.Stretch(50, 44, 4, 4);
            var key = U.Txt("Shortcut", b.transform, "", 17, new Color(1f, 1f, 1f, 0.7f), TextAlignmentOptions.MidlineRight);
            key.rectTransform.Stretch(0, 10, 0, 0);
            key.textWrappingMode = TextWrappingModes.NoWrap;
            var badge = U.Rect("NewBadge", b.transform).Place(new Vector2(1, 1), new Vector2(1, 1), Vector2.zero, Vector2.zero);
            badge.pivot = new Vector2(1, 1); badge.sizeDelta = new Vector2(58, 24); badge.anchoredPosition = new Vector2(6, 8);
            U.Img(badge, U.Accent, U.Rounded);
            var bt = U.Txt("Text", badge, "NOU", 16, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            bt.rectTransform.Stretch();
            var view = b.gameObject.AddComponent<CommandButtonView>();
            U.SetEnum(view, "command", (int)t);
            U.Set(view, "button", b);
            U.Set(view, "background", b.GetComponent<Image>());
            U.Set(view, "icon", icon);
            U.Set(view, "label", label);
            U.Set(view, "shortcut", key);
            U.Set(view, "newBadge", badge.gameObject);
            return view;
        }

        /// <summary>Rândul-șablon al listei de program (clonat de ProgramPanelUI pentru fiecare bloc).</summary>
        private static CommandBlockView BlockTemplate(Transform content)
        {
            var root = U.Rect("BlockTemplate", content);
            var le = root.Layout(prefH: 48, minH: 48);
            var bg = U.Img(root, U.ButtonColor, U.Rounded, true);
            var select = root.gameObject.AddComponent<Button>();
            select.targetGraphic = bg;
            var cb = select.colors; cb.normalColor = Color.white; cb.highlightedColor = new Color(1.2f, 1.2f, 1.2f); cb.selectedColor = Color.white;
            cb.disabledColor = Color.white; select.colors = cb;
            var nav = select.navigation; nav.mode = Navigation.Mode.None; select.navigation = nav;

            var bar = U.Rect("GroupBar", root).Place(new Vector2(0, 0), new Vector2(0, 1), new Vector2(4, 2), new Vector2(12, -2));
            var barImg = U.Img(bar, new Color(0.3f, 0.85f, 0.5f), U.Rounded);

            var contentRt = U.Rect("Content", root).Stretch(8, 6, 0, 0);
            var idx = U.Txt("Index", contentRt, "1", 22, U.MutedText, TextAlignmentOptions.MidlineRight, FontStyles.Bold);
            idx.rectTransform.Place(new Vector2(0, 0), new Vector2(0, 1), new Vector2(0, 0), new Vector2(40, 0));
            var icon = U.Rect("Icon", contentRt).Place(new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, Vector2.zero);
            icon.pivot = new Vector2(0, 0.5f); icon.sizeDelta = new Vector2(32, 32); icon.anchoredPosition = new Vector2(50, 0);
            var iconImg = U.Img(icon, Color.white, null);
            var label = U.Txt("Label", contentRt, "Înainte", 23, Color.white, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            label.rectTransform.Stretch(94, 170, 0, 0);
            label.textWrappingMode = TextWrappingModes.NoWrap;

            var minus = U.Btn("Minus", contentRt, "–", new Color(0.2f, 0.45f, 0.3f), 26);
            ((RectTransform)minus.transform).Fixed(new Vector2(1, 0.5f), new Vector2(-116, 0), new Vector2(40, 38));
            var repeat = U.Txt("Repeat", contentRt, "× 2", 23, new Color(0.6f, 1f, 0.7f), TextAlignmentOptions.Center, FontStyles.Bold);
            repeat.rectTransform.Fixed(new Vector2(1, 0.5f), new Vector2(-50, 0), new Vector2(66, 38));
            var plus = U.Btn("Plus", contentRt, "+", new Color(0.2f, 0.45f, 0.3f), 26);
            ((RectTransform)plus.transform).Fixed(new Vector2(1, 0.5f), new Vector2(0, 0), new Vector2(40, 38));

            var hl = U.Rect("Highlight", root).Stretch(-2, -2, -2, -2);
            var hlImg = U.Img(hl, Color.white, U.Outline);

            var view = root.gameObject.AddComponent<CommandBlockView>();
            U.Set(view, "background", bg); U.Set(view, "icon", iconImg); U.Set(view, "groupBar", barImg); U.Set(view, "highlight", hlImg);
            U.Set(view, "indexText", idx); U.Set(view, "labelText", label); U.Set(view, "repeatText", repeat);
            U.Set(view, "selectButton", select); U.Set(view, "minusButton", minus); U.Set(view, "plusButton", plus);
            U.Set(view, "layoutElement", le); U.Set(view, "content", contentRt);
            return view;
        }

        private static LaserTimelineUI LaserTimeline(Transform parent)
        {
            var root = U.Rect("LaserTimeline", parent);
            U.Img(root, new Color(0.05f, 0.07f, 0.1f, 0.82f), U.Rounded);
            root.VLayout(6, U.Pad(16, 10), false, TextAnchor.UpperLeft);
            var t = U.Txt("Title", root, "Ritmul laserelor (prima căsuță = acum, apoi pașii următori)", 19, new Color(1f, 0.7f, 0.6f));
            t.Layout(prefH: 26);
            var rows = U.Rect("Rows", root); rows.VLayout(4, null, false, TextAnchor.UpperLeft);
            var row = U.Rect("RowTemplate", rows); row.HLayout(10, null, TextAnchor.MiddleLeft, false); row.Layout(prefH: 30);
            var label = U.Txt("Label", row, "Laser L", 20, U.TextColor, TextAlignmentOptions.MidlineLeft, FontStyles.Bold); label.Layout(prefW: 100);
            var cells = U.Rect("Cells", row); cells.HLayout(5, null, TextAnchor.MiddleLeft, false); cells.Layout(prefW: 12 * 31);
            var cell = U.Rect("Cell", cells); cell.Layout(prefH: 26, prefW: 26);
            U.Img(cell, Color.gray, U.Rounded);
            var ol = cell.gameObject.AddComponent<UnityEngine.UI.Outline>();
            ol.effectColor = Color.white; ol.effectDistance = new Vector2(2, -2);
            var ui = root.gameObject.AddComponent<LaserTimelineUI>();
            U.Set(ui, "rowsParent", rows);
            U.Set(ui, "rowTemplate", row.gameObject);
            return ui;
        }
    }
}
