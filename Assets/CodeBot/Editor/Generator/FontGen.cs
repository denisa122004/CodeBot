using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace CodeBot.EditorTools
{
    /// <summary>
    /// Fontul jocului: LiberationSans (licență SIL OFL, inclus în TMP Essential Resources din pachetul uGUI).
    /// Creează un font asset TextMeshPro static care conține explicit diacriticele românești
    /// (ă â î ș ț, inclusiv variantele cu sedilă) și simbolurile folosite în interfață.
    /// </summary>
    public static class FontGen
    {
        public const string FontAssetPath = "Assets/CodeBot/Generated/Fonts/CodeBot SDF.asset";
        private const string TtfPath = "Assets/TextMesh Pro/Fonts/LiberationSans.ttf";
        private const string SettingsPath = "Assets/TextMesh Pro/Resources/TMP Settings.asset";

        public const string Characters =
            " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~" +
            "ĂăÂâÎîȘșȚțŞşŢţ" +
            "„”“’‘«»–—…•·×÷°±→←↑↓■©";

        /// <summary>Importă TMP Essential Resources din pachetul uGUI, dacă lipsesc.</summary>
        public static void EnsureTmpEssentials()
        {
            if (File.Exists(TtfPath) && File.Exists(SettingsPath)) return;
            string pkg = null;
            foreach (var dir in Directory.GetDirectories("Library/PackageCache", "com.unity.ugui@*"))
            {
                var candidate = Path.Combine(dir, "Package Resources", "TMP Essential Resources.unitypackage");
                if (File.Exists(candidate)) { pkg = candidate; break; }
            }
            if (pkg == null) throw new FileNotFoundException("Nu găsesc TMP Essential Resources în pachetul com.unity.ugui.");
            ExtractUnityPackage(pkg);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            if (!File.Exists(TtfPath)) throw new FileNotFoundException("Importul TMP Essential Resources a eșuat.", TtfPath);
        }

        /// <summary>
        /// Despachetează un .unitypackage (arhivă tar.gz: un folder per GUID cu „asset”, „asset.meta”, „pathname”)
        /// direct în proiect, păstrând GUID-urile. Echivalent cu „Import TMP Essential Resources”,
        /// dar funcționează și în batch mode (unde importul interactiv de pachete este amânat).
        /// </summary>
        private static void ExtractUnityPackage(string pkg)
        {
            var files = new System.Collections.Generic.Dictionary<string, System.Collections.Generic.Dictionary<string, byte[]>>();
            using (var fs = File.OpenRead(pkg))
            using (var gz = new System.IO.Compression.GZipStream(fs, System.IO.Compression.CompressionMode.Decompress))
            {
                var header = new byte[512];
                while (gz.Read(header, 0, 512) == 512)
                {
                    string name = System.Text.Encoding.ASCII.GetString(header, 0, 100).TrimEnd('\0');
                    if (string.IsNullOrEmpty(name)) break;
                    string sizeOct = System.Text.Encoding.ASCII.GetString(header, 124, 12).Trim('\0', ' ');
                    long size = string.IsNullOrEmpty(sizeOct) ? 0 : System.Convert.ToInt64(sizeOct, 8);
                    var data = new byte[size];
                    int read = 0;
                    while (read < size) { int n = gz.Read(data, read, (int)size - read); if (n <= 0) break; read += n; }
                    long pad = (512 - size % 512) % 512;
                    if (pad > 0) gz.Read(new byte[pad], 0, (int)pad);
                    var parts = name.Trim('.', '/').Split('/');
                    if (parts.Length != 2) continue;
                    if (!files.TryGetValue(parts[0], out var entry)) files[parts[0]] = entry = new System.Collections.Generic.Dictionary<string, byte[]>();
                    entry[parts[1]] = data;
                }
            }
            foreach (var entry in files.Values)
            {
                if (!entry.TryGetValue("pathname", out var pn)) continue;
                string path = System.Text.Encoding.UTF8.GetString(pn).Split('\n')[0].Trim();
                if (!path.StartsWith("Assets/")) continue;
                if (entry.TryGetValue("asset", out var asset))
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(path));
                    File.WriteAllBytes(path, asset);
                }
                else Directory.CreateDirectory(path);
                if (entry.TryGetValue("asset.meta", out var meta)) File.WriteAllBytes(path + ".meta", meta);
            }
        }

        public static TMP_FontAsset Generate()
        {
            EnsureTmpEssentials();
            GenGuard.EnsureFolder("Assets/CodeBot/Generated/Fonts");
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
            if (existing != null && !GenGuard.CanWrite(FontAssetPath))
            {
                SetAsDefault(existing);
                return existing;
            }
            if (existing != null) AssetDatabase.DeleteAsset(FontAssetPath);

            var ttf = AssetDatabase.LoadAssetAtPath<Font>(TtfPath);
            // Atlas 1024×1024, eșantionare 48 px: încap toate caracterele necesare într-o singură textură.
            var fa = TMP_FontAsset.CreateFontAsset(ttf, 48, 5, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, false);
            fa.name = "CodeBot SDF";
            AssetDatabase.CreateAsset(fa, FontAssetPath);
            fa.atlasTextures[0].name = "CodeBot SDF Atlas";
            AssetDatabase.AddObjectToAsset(fa.atlasTextures[0], fa);
            fa.material.name = "CodeBot SDF Material";
            AssetDatabase.AddObjectToAsset(fa.material, fa);

            if (!fa.TryAddCharacters(Characters, out string missing))
                Debug.LogWarning("[CodeBot] Caractere lipsă din font: " + missing);

            // după generarea glifelor, fontul devine static: nu mai depinde de fișierul .ttf la rulare
            fa.atlasPopulationMode = AtlasPopulationMode.Static;
            // ca rezervă (caractere neprevăzute) folosim fontul dinamic din TMP Essentials
            var fallback = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF - Fallback.asset");
            if (fallback != null) fa.fallbackFontAssetTable = new System.Collections.Generic.List<TMP_FontAsset> { fallback };
            EditorUtility.SetDirty(fa);
            AssetDatabase.SaveAssets();
            GenGuard.Record(FontAssetPath);
            SetAsDefault(fa);
            return fa;
        }

        private static void SetAsDefault(TMP_FontAsset fa)
        {
            var settings = AssetDatabase.LoadAssetAtPath<TMP_Settings>(SettingsPath);
            if (settings == null) return;
            var so = new SerializedObject(settings);
            var p = so.FindProperty("m_defaultFontAsset");
            if (p != null && p.objectReferenceValue != fa)
            {
                p.objectReferenceValue = fa;
                so.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.SaveAssets();
            }
        }
    }
}
