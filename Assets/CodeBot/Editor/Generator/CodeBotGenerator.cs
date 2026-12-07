using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CodeBot.EditorTools
{
    /// <summary>
    /// Punctul de intrare al generatorului.
    /// - Din editor: meniul „CodeBot ▸ Generează tot”.
    /// - Din linia de comandă: -executeMethod CodeBot.EditorTools.CodeBotGenerator.RunBatch [-codebotForce]
    ///
    /// Generatorul poate fi rulat de mai multe ori: actualizează asset-urile pe loc (păstrează GUID-urile)
    /// și nu suprascrie fișierele modificate manual fără confirmare (vezi GenGuard).
    /// </summary>
    public static class CodeBotGenerator
    {
        [MenuItem("CodeBot/Generează tot", priority = 1)]
        public static void GenerateAllMenu()
        {
            if (!EditorUtility.DisplayDialog("CodeBot", "Generez texturile, materialele, prefaburile, animațiile, sunetele, nivelurile și scenele?\n\nScena deschisă acum va fi închisă (salvează modificările înainte).", "Generează", "Anulează"))
                return;
            if (!UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            GenerateAll();
            EditorUtility.DisplayDialog("CodeBot", Summary(), "OK");
        }

        [MenuItem("CodeBot/Doar nivelurile (din Tools/levels.json)", priority = 2)]
        public static void LevelsOnlyMenu()
        {
            GenGuard.Begin();
            DataGen.GenerateLevels();
            GenGuard.End();
            AssetDatabase.SaveAssets();
            Debug.Log("[CodeBot] Niveluri regenerate. " + Summary());
        }

        public static void RunBatch()
        {
            try
            {
                GenerateAll();
                Debug.Log("[CodeBot] Generare terminată. " + Summary());
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        private static string Summary() =>
            GenGuard.Skipped.Count == 0
                ? "Toate fișierele au fost generate."
                : $"Fișiere păstrate (modificate manual): {string.Join(", ", GenGuard.Skipped)}";

        public static void GenerateAll()
        {
            GenGuard.Begin();
            try
            {
                Step("Texturi", 0.05f); TextureGen.GenerateAll();
                Step("Meshuri", 0.12f); MeshGen.GenerateAll();
                Step("Materiale", 0.18f); MaterialGen.GenerateAll();
                Step("Font", 0.25f); var font = FontGen.Generate();
                Step("Animații", 0.32f); var ctrl = AnimGen.GenerateAll();
                Step("Sunete", 0.4f); var sounds = AudioGen.GenerateAll();
                Step("Prefaburi", 0.5f); PrefabGen.GenerateAll(font, ctrl, sounds);
                Step("Date", 0.65f);
                var catalog = DataGen.GenerateLevels();
                var themes = DataGen.GenerateThemes();
                var skin = DataGen.GenerateSkin();
                var res = DataGen.GenerateResources(catalog, themes, sounds);
                Step("Setări proiect", 0.72f); ProjectSetup();
                Step("Scene", 0.8f);
                UiBuilder.Init(font);
                var fx = SceneGen.PostFx();
                SceneGen.BuildMainMenu(res, skin, fx);
                SceneGen.BuildGame(res, skin, fx);
                SetBuildScenes();
                AssetDatabase.SaveAssets();
            }
            finally
            {
                GenGuard.End();
                EditorUtility.ClearProgressBar();
            }
            if (!Application.isBatchMode)
                UnityEditor.SceneManagement.EditorSceneManager.OpenScene(SceneGen.MenuPath);
        }

        private static void Step(string name, float p)
        {
            Debug.Log("[CodeBot] Generez: " + name);
            if (!Application.isBatchMode) EditorUtility.DisplayProgressBar("CodeBot", name, p);
        }

        public static void SetBuildScenes()
        {
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(SceneGen.MenuPath, true),
                new EditorBuildSettingsScene(SceneGen.GamePath, true)
            };
        }

        /// <summary>Setări Player, calitate și URP (umbre, HDR pentru strălucire, MSAA).</summary>
        public static void ProjectSetup()
        {
            PlayerSettings.companyName = "UGAL - Lupu Denisa Eleonora";
            PlayerSettings.productName = "CodeBot";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, "ro.ugal.codebot");
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.WebGL, "ro.ugal.codebot");
            PlayerSettings.bundleVersion = "1.0.0";
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1600;
            PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = false;
            PlayerSettings.visibleInBackground = true;
            PlayerSettings.allowFullscreenSwitch = true;
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
            PlayerSettings.WebGL.decompressionFallback = false;
            var icon = TextureGen.LoadTex("app_icon");
            if (icon != null) PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);

            foreach (var guid in AssetDatabase.FindAssets("t:UniversalRenderPipelineAsset", new[] { "Assets" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
                if (urp == null) continue;
                urp.shadowDistance = 90f;
                urp.shadowCascadeCount = 2;
                urp.supportsHDR = true;
                urp.msaaSampleCount = 4;
                urp.supportsCameraDepthTexture = false;
                urp.supportsCameraOpaqueTexture = false;
                EditorUtility.SetDirty(urp);
            }
            AssetDatabase.SaveAssets();
        }
    }
}
