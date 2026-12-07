using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace CodeBot.EditorTools
{
    /// <summary>
    /// Creează (sau actualizează pe loc) materialele URP ale jocului.
    /// Paleta: albastru/cyan, alb/gri și accente portocalii.
    /// </summary>
    public static class MaterialGen
    {
        public const string Folder = "Assets/CodeBot/Generated/Materials";

        private static Shader Lit => Shader.Find("Universal Render Pipeline/Lit");
        private static Shader Unlit => Shader.Find("Universal Render Pipeline/Unlit");
        private static Shader Particles => Shader.Find("Universal Render Pipeline/Particles/Unlit");

        public static Material Get(string name) => AssetDatabase.LoadAssetAtPath<Material>($"{Folder}/{name}.mat");

        /// <summary>Material opac Lit. Dacă există deja, îl actualizează (păstrează GUID-ul).</summary>
        public static Material LitMat(string name, Color color, float smooth = 0.35f, float metal = 0f,
                                      Texture2D tex = null, Vector2? tiling = null, Color? emission = null)
        {
            var m = Prepare(name, Lit, out bool write);
            if (!write) return m;
            m.SetColor("_BaseColor", color);
            m.SetTexture("_BaseMap", tex);
            m.SetTextureScale("_BaseMap", tiling ?? Vector2.one);
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Metallic", metal);
            SetSurface(m, false);
            if (emission.HasValue)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission.Value);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            else
            {
                m.DisableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", Color.black);
            }
            Finish(m, name);
            return m;
        }

        /// <summary>Material transparent (apă, fascicul laser, câmpuri).</summary>
        public static Material TransparentMat(string name, Color color, float smooth = 0.8f, Texture2D tex = null,
                                              Vector2? tiling = null, Color? emission = null)
        {
            var m = Prepare(name, Lit, out bool write);
            if (!write) return m;
            m.SetColor("_BaseColor", color);
            m.SetTexture("_BaseMap", tex);
            m.SetTextureScale("_BaseMap", tiling ?? Vector2.one);
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Metallic", 0f);
            SetSurface(m, true);
            if (emission.HasValue)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission.Value);
            }
            else m.DisableKeyword("_EMISSION");
            Finish(m, name);
            return m;
        }

        /// <summary>Material unlit (strălucitor, nu depinde de lumină).</summary>
        public static Material UnlitMat(string name, Color color, bool transparent = false, Texture2D tex = null)
        {
            var m = Prepare(name, Unlit, out bool write);
            if (!write) return m;
            m.SetColor("_BaseColor", color);
            m.SetTexture("_BaseMap", tex);
            SetSurface(m, transparent);
            Finish(m, name);
            return m;
        }

        /// <summary>Material pentru particule (aditiv, cu textură moale).</summary>
        public static Material ParticleMat(string name, Texture2D tex, bool additive = true)
        {
            var m = Prepare(name, Particles, out bool write);
            if (!write) return m;
            m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", additive ? 2f : 0f); // 2 = Additive, 0 = Alpha
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", additive ? (float)BlendMode.One : (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
            Finish(m, name);
            return m;
        }

        public static Material SkyboxMat(string name, Color sky, Color ground, float exposure, float sunSize, float atmosphere)
        {
            var m = Prepare(name, Shader.Find("Skybox/Procedural"), out bool write);
            if (!write) return m;
            m.SetColor("_SkyTint", sky);
            m.SetColor("_GroundColor", ground);
            m.SetFloat("_Exposure", exposure);
            m.SetFloat("_SunSize", sunSize);
            m.SetFloat("_AtmosphereThickness", atmosphere);
            Finish(m, name);
            return m;
        }

        private static Material Prepare(string name, Shader shader, out bool write)
        {
            GenGuard.EnsureFolder(Folder);
            string path = $"{Folder}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            write = m == null || GenGuard.CanWrite(path);
            if (m == null)
            {
                m = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(m, path);
            }
            else if (write && m.shader != shader)
            {
                m.shader = shader;
            }
            return m;
        }

        private static void SetSurface(Material m, bool transparent)
        {
            m.SetFloat("_Surface", transparent ? 1f : 0f);
            m.SetFloat("_Blend", 0f);
            m.SetOverrideTag("RenderType", transparent ? "Transparent" : "Opaque");
            // aceleași valori pe care le setează URP pentru „Alpha” cu „Preserve Specular” activ;
            // altfel URP le corectează la încărcare și fișierul pare modificat manual
            m.SetFloat("_BlendModePreserveSpecular", 1f);
            m.SetFloat("_SrcBlend", (float)BlendMode.One);
            m.SetFloat("_DstBlend", transparent ? (float)BlendMode.OneMinusSrcAlpha : (float)BlendMode.Zero);
            m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            m.SetFloat("_DstBlendAlpha", transparent ? (float)BlendMode.OneMinusSrcAlpha : (float)BlendMode.Zero);
            m.SetFloat("_ZWrite", transparent ? 0f : 1f);
            if (transparent) m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); else m.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = transparent ? (int)RenderQueue.Transparent : -1;
        }

        private static void Finish(Material m, string name)
        {
            EditorUtility.SetDirty(m);
            AssetDatabase.SaveAssetIfDirty(m);
            GenGuard.Record($"{Folder}/{name}.mat");
        }

        /// <summary>Toate materialele jocului.</summary>
        public static void GenerateAll()
        {
            var tFloorLab = TextureGen.LoadTex("floor_lab");
            var tFloorGarden = TextureGen.LoadTex("floor_garden");
            var tFloorPlant = TextureGen.LoadTex("floor_plant");
            var tWall = TextureGen.LoadTex("wall_panel");
            var tMetal = TextureGen.LoadTex("metal");
            var tWater = TextureGen.LoadTex("water");
            var tGrass = TextureGen.LoadTex("grass");
            var tSoft = TextureGen.LoadTex("particle_soft");
            var tArrow = TextureGen.LoadTex("direction_arrow");

            // robot
            LitMat("Robot_White", new Color(0.92f, 0.94f, 0.97f), 0.55f, 0.1f);
            LitMat("Robot_Gray", new Color(0.32f, 0.36f, 0.42f), 0.45f, 0.4f);
            LitMat("Robot_Blue", new Color(0.12f, 0.55f, 0.95f), 0.6f, 0.2f);
            LitMat("Robot_Visor", new Color(0.05f, 0.07f, 0.1f), 0.9f, 0.2f);
            LitMat("Robot_Eye", new Color(0.3f, 0.95f, 1f), 0.8f, 0f, null, null, new Color(0.3f, 0.95f, 1f) * 3f);
            LitMat("Robot_Orange", new Color(1f, 0.55f, 0.12f), 0.5f, 0f, null, null, new Color(1f, 0.5f, 0.1f) * 1.5f);
            TransparentMat("Robot_Arrow", new Color(0.3f, 0.9f, 1f, 0.55f), 0.2f, tArrow, null, new Color(0.2f, 0.8f, 1f));

            // zone: podele și ziduri (textura folosită vizibil)
            LitMat("Floor_Lab", Color.white, 0.4f, 0.05f, tFloorLab);
            LitMat("Floor_Lab_Alt", new Color(0.9f, 0.94f, 1f), 0.4f, 0.05f, tFloorLab);
            LitMat("Wall_Lab", Color.white, 0.45f, 0.1f, tWall);
            LitMat("Floor_Garden", Color.white, 0.2f, 0f, tFloorGarden);
            LitMat("Floor_Garden_Alt", new Color(0.92f, 0.98f, 0.9f), 0.2f, 0f, tFloorGarden);
            LitMat("Floor_Plant", Color.white, 0.5f, 0.5f, tFloorPlant);
            LitMat("Floor_Plant_Alt", new Color(0.85f, 0.9f, 1f), 0.5f, 0.5f, tFloorPlant);
            LitMat("Metal", Color.white, 0.55f, 0.6f, tMetal);
            LitMat("Metal_Dark", new Color(0.35f, 0.38f, 0.45f), 0.5f, 0.7f, tMetal);
            LitMat("Lab_Backdrop", new Color(0.32f, 0.37f, 0.44f), 0.3f, 0.1f, tFloorLab, new Vector2(30, 30));
            LitMat("Abyss", new Color(0.03f, 0.05f, 0.09f), 0.1f, 0f, null, null, new Color(0.02f, 0.06f, 0.12f));
            LitMat("Glow_Cyan", new Color(0.2f, 0.85f, 1f), 0.6f, 0f, null, null, new Color(0.2f, 0.85f, 1f) * 2.5f);
            LitMat("Glow_Orange", new Color(1f, 0.55f, 0.1f), 0.6f, 0f, null, null, new Color(1f, 0.5f, 0.08f) * 2.5f);
            LitMat("Glow_Green", new Color(0.3f, 1f, 0.55f), 0.6f, 0f, null, null, new Color(0.3f, 1f, 0.55f) * 2f);
            LitMat("Glow_Red", new Color(1f, 0.15f, 0.12f), 0.6f, 0f, null, null, new Color(1f, 0.12f, 0.1f) * 4f);
            LitMat("Glow_Purple", new Color(0.7f, 0.35f, 1f), 0.6f, 0f, null, null, new Color(0.65f, 0.3f, 1f) * 2.5f);
            LitMat("Screen_Dark", new Color(0.05f, 0.08f, 0.12f), 0.85f, 0f, null, null, new Color(0.05f, 0.3f, 0.45f));
            LitMat("Crate", new Color(0.82f, 0.6f, 0.32f), 0.3f, 0f);
            LitMat("Crate_Band", new Color(0.35f, 0.38f, 0.45f), 0.5f, 0.6f);
            LitMat("Goal_Base", new Color(0.85f, 0.88f, 0.92f), 0.5f, 0.2f);
            LitMat("Goal_Ring", new Color(0.3f, 1f, 0.6f), 0.6f, 0f, null, null, new Color(0.3f, 1f, 0.6f) * 2f);
            TransparentMat("Goal_Beam", new Color(0.4f, 1f, 0.7f, 0.25f), 0.2f, null, null, new Color(0.3f, 1f, 0.6f) * 1.5f);
            LitMat("Energy_Crystal", new Color(0.35f, 0.95f, 1f), 0.9f, 0f, null, null, new Color(0.2f, 0.85f, 1f) * 3f);
            TransparentMat("Laser_Beam", new Color(1f, 0.15f, 0.1f, 0.55f), 0.3f, null, null, new Color(1f, 0.1f, 0.05f) * 6f);
            TransparentMat("Teleport_Field", new Color(0.7f, 0.4f, 1f, 0.35f), 0.4f, null, null, new Color(0.6f, 0.3f, 1f) * 2f);
            TransparentMat("Water", new Color(0.55f, 0.85f, 1f, 0.82f), 0.92f, tWater, new Vector2(24, 24));

            // mecanisme: culoarea grupului (1 portocaliu, 2 cyan, 3 violet)
            LitMat("Group_1", new Color(1f, 0.55f, 0.1f), 0.5f, 0.1f, null, null, new Color(1f, 0.45f, 0.05f) * 0.8f);
            LitMat("Group_2", new Color(0.15f, 0.8f, 1f), 0.5f, 0.1f, null, null, new Color(0.1f, 0.7f, 1f) * 0.8f);
            LitMat("Group_3", new Color(0.75f, 0.4f, 1f), 0.5f, 0.1f, null, null, new Color(0.6f, 0.3f, 1f) * 0.8f);

            // grădină
            LitMat("Tree_Trunk", new Color(0.45f, 0.3f, 0.2f), 0.2f);
            LitMat("Tree_Leaves", new Color(0.3f, 0.65f, 0.3f), 0.25f);
            LitMat("Tree_Leaves_Light", new Color(0.45f, 0.78f, 0.35f), 0.25f);
            LitMat("Tree_Leaves_Tech", new Color(0.2f, 0.75f, 0.65f), 0.4f, 0.1f, null, null, new Color(0.05f, 0.25f, 0.2f));
            LitMat("Rock", new Color(0.55f, 0.56f, 0.58f), 0.2f);
            LitMat("Flower", new Color(1f, 0.6f, 0.2f), 0.3f, 0f, null, null, new Color(0.4f, 0.2f, 0f));
            var grass = LitMat("Grass", new Color(0.8f, 1f, 0.75f), 0.1f, 0f, tGrass);
            if (grass != null)
            {
                grass.SetFloat("_AlphaClip", 1f);
                grass.SetFloat("_Cutoff", 0.5f);
                grass.EnableKeyword("_ALPHATEST_ON");
                grass.SetFloat("_Cull", 0f); // ambele fețe
                grass.SetOverrideTag("RenderType", "TransparentCutout");
                grass.renderQueue = (int)RenderQueue.AlphaTest;
                EditorUtility.SetDirty(grass);
                AssetDatabase.SaveAssetIfDirty(grass);
                GenGuard.Record($"{Folder}/Grass.mat");
            }

            // particule
            ParticleMat("FX_Soft_Add", tSoft, true);
            ParticleMat("FX_Soft_Alpha", tSoft, false);

            // cer pentru fiecare zonă (skybox procedural)
            SkyboxMat("Sky_Lab", new Color(0.35f, 0.45f, 0.6f), new Color(0.12f, 0.14f, 0.18f), 0.6f, 0.02f, 0.6f);
            SkyboxMat("Sky_Garden", new Color(0.45f, 0.65f, 0.95f), new Color(0.35f, 0.45f, 0.4f), 1.25f, 0.05f, 1.0f);
            SkyboxMat("Sky_Plant", new Color(0.25f, 0.2f, 0.45f), new Color(0.05f, 0.05f, 0.08f), 0.55f, 0.03f, 2.2f);
        }
    }
}
