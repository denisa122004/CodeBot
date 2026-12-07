using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace CodeBot.EditorTools
{
    /// <summary>
    /// Desenează procedural toate texturile și iconițele jocului și le salvează ca PNG.
    /// Formele sunt descrise prin funcții de distanță (SDF), cu margini netezite (antialiasing).
    /// Toate resursele sunt originale (create de acest cod).
    /// </summary>
    public static class TextureGen
    {
        public const string Folder = "Assets/CodeBot/Generated/Textures";
        public const string IconFolder = "Assets/CodeBot/Generated/Textures/Icons";

        // ------------------------------------------------------------------ pânza de desen

        private class Canvas
        {
            public readonly int W, H;
            public readonly Color[] Px;

            public Canvas(int w, int h, Color fill)
            {
                W = w; H = h; Px = new Color[w * h];
                for (int i = 0; i < Px.Length; i++) Px[i] = fill;
            }

            public void Blend(int x, int y, Color c, float a)
            {
                if (x < 0 || y < 0 || x >= W || y >= H || a <= 0f) return;
                int i = y * W + x;
                var dst = Px[i];
                float ca = c.a * Mathf.Clamp01(a);
                float outA = ca + dst.a * (1f - ca);
                if (outA <= 0f) { Px[i] = new Color(0, 0, 0, 0); return; }
                Color rgb = (c * ca + dst * dst.a * (1f - ca)) / outA;
                rgb.a = outA;
                Px[i] = rgb;
            }

            /// <summary>Desenează o formă dată prin distanța cu semn (negativ = înăuntru), în pixeli.</summary>
            public void Shape(Func<Vector2, float> sdf, Color c)
            {
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        float d = sdf(new Vector2(x + 0.5f, y + 0.5f));
                        float a = Mathf.Clamp01(0.5f - d);
                        if (a > 0f) Blend(x, y, c, a);
                    }
            }

            public void Apply(Func<int, int, Color, Color> f)
            {
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                        Px[y * W + x] = f(x, y, Px[y * W + x]);
            }
        }

        // ------------------------------------------------------------------ funcții de distanță

        private static float Circle(Vector2 p, Vector2 c, float r) => (p - c).magnitude - r;

        private static float Segment(Vector2 p, Vector2 a, Vector2 b, float halfWidth)
        {
            Vector2 pa = p - a, ba = b - a;
            float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Vector2.Dot(ba, ba));
            return (pa - ba * h).magnitude - halfWidth;
        }

        private static float Box(Vector2 p, Vector2 c, Vector2 half, float radius)
        {
            Vector2 q = new Vector2(Mathf.Abs(p.x - c.x), Mathf.Abs(p.y - c.y)) - half + Vector2.one * radius;
            return new Vector2(Mathf.Max(q.x, 0), Mathf.Max(q.y, 0)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - radius;
        }

        /// <summary>Arc de cerc între două unghiuri (grade, sens trigonometric), cu grosime.</summary>
        private static float Arc(Vector2 p, Vector2 c, float r, float fromDeg, float toDeg, float halfWidth)
        {
            Vector2 d = p - c;
            float ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
            float a0 = fromDeg, a1 = toDeg;
            float rel = Mathf.Repeat(ang - a0, 360f);
            float span = Mathf.Repeat(a1 - a0, 360f);
            if (span == 0f) span = 360f;
            if (rel <= span) return Mathf.Abs(d.magnitude - r) - halfWidth;
            Vector2 e0 = c + new Vector2(Mathf.Cos(a0 * Mathf.Deg2Rad), Mathf.Sin(a0 * Mathf.Deg2Rad)) * r;
            Vector2 e1 = c + new Vector2(Mathf.Cos(a1 * Mathf.Deg2Rad), Mathf.Sin(a1 * Mathf.Deg2Rad)) * r;
            return Mathf.Min((p - e0).magnitude, (p - e1).magnitude) - halfWidth;
        }

        private static float Triangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            // distanța cu semn față de un triunghi (Inigo Quilez)
            Vector2 e0 = b - a, e1 = c - b, e2 = a - c;
            Vector2 v0 = p - a, v1 = p - b, v2 = p - c;
            Vector2 pq0 = v0 - e0 * Mathf.Clamp01(Vector2.Dot(v0, e0) / Vector2.Dot(e0, e0));
            Vector2 pq1 = v1 - e1 * Mathf.Clamp01(Vector2.Dot(v1, e1) / Vector2.Dot(e1, e1));
            Vector2 pq2 = v2 - e2 * Mathf.Clamp01(Vector2.Dot(v2, e2) / Vector2.Dot(e2, e2));
            float s = Mathf.Sign(e0.x * e2.y - e0.y * e2.x);
            Vector2 d = Vector2.Min(Vector2.Min(
                new Vector2(Vector2.Dot(pq0, pq0), s * (v0.x * e0.y - v0.y * e0.x)),
                new Vector2(Vector2.Dot(pq1, pq1), s * (v1.x * e1.y - v1.y * e1.x))),
                new Vector2(Vector2.Dot(pq2, pq2), s * (v2.x * e2.y - v2.y * e2.x)));
            return -Mathf.Sqrt(d.x) * Mathf.Sign(d.y);
        }

        private static float Union(params float[] d)
        {
            float m = float.MaxValue;
            foreach (var v in d) m = Mathf.Min(m, v);
            return m;
        }

        // zgomot periodic (tileable) pentru texturi
        private static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                int h = x * 374761393 + y * 668265263 + seed * 1442695041;
                h = (h ^ (h >> 13)) * 1274126177;
                return ((h ^ (h >> 16)) & 0xffff) / 65535f;
            }
        }

        private static float ValueNoise(float x, float y, int period, int seed)
        {
            int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
            float fx = x - x0, fy = y - y0;
            fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
            int X0 = ((x0 % period) + period) % period, Y0 = ((y0 % period) + period) % period;
            int X1 = (X0 + 1) % period, Y1 = (Y0 + 1) % period;
            float a = Hash(X0, Y0, seed), b = Hash(X1, Y0, seed), c = Hash(X0, Y1, seed), d = Hash(X1, Y1, seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
        }

        private static float Fbm(float u, float v, int baseFreq, int seed)
        {
            float sum = 0f, amp = 0.5f;
            int f = baseFreq;
            for (int o = 0; o < 4; o++)
            {
                sum += amp * ValueNoise(u * f, v * f, f, seed + o * 31);
                amp *= 0.5f; f *= 2;
            }
            return sum;
        }

        // ------------------------------------------------------------------ salvare

        private static string Save(Canvas c, string folder, string name)
        {
            GenGuard.EnsureFolder(folder);
            string path = $"{folder}/{name}.png";
            if (!GenGuard.CanWrite(path)) return path;
            var tex = new Texture2D(c.W, c.H, TextureFormat.RGBA32, false);
            tex.SetPixels(c.Px);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            GenGuard.Record(path);
            return path;
        }

        private static void ConfigureTexture(string path, bool srgb = true, bool alpha = false, TextureWrapMode wrap = TextureWrapMode.Repeat)
        {
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            if (imp == null) return;
            imp.textureType = TextureImporterType.Default;
            imp.sRGBTexture = srgb;
            imp.alphaIsTransparency = alpha;
            imp.wrapMode = wrap;
            imp.mipmapEnabled = true;
            imp.filterMode = FilterMode.Bilinear;
            imp.anisoLevel = 2;
            imp.SaveAndReimport();
        }

        private static void ConfigureSprite(string path, Vector4 border)
        {
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            if (imp == null) return;
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.alphaIsTransparency = true;
            imp.mipmapEnabled = false;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.filterMode = FilterMode.Bilinear;
            imp.spriteBorder = border;
            imp.spritePixelsPerUnit = 100;
            imp.SaveAndReimport();
        }

        public static Texture2D LoadTex(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{Folder}/{name}.png");
        public static Sprite LoadSprite(string name) => AssetDatabase.LoadAssetAtPath<Sprite>($"{IconFolder}/{name}.png");

        // ------------------------------------------------------------------ generare

        public static void GenerateAll()
        {
            GenerateSurfaceTextures();
            GenerateUiSprites();
            GenerateIcons();
        }

        private static void GenerateSurfaceTextures()
        {
            const int S = 256;

            // podea laborator: placă deschisă, margini teșite, șuruburi în colțuri
            var lab = new Canvas(S, S, new Color(0.80f, 0.84f, 0.88f));
            lab.Apply((x, y, c) =>
            {
                float n = Fbm(x / (float)S, y / (float)S, 8, 1) * 0.06f;
                float edge = Mathf.Min(Mathf.Min(x, y), Mathf.Min(S - 1 - x, S - 1 - y));
                float bevel = edge < 10 ? (x < y ? 0.08f : -0.10f) : 0f;
                float line = (Mathf.Abs(x - S / 2) < 1 || Mathf.Abs(y - S / 2) < 1) ? -0.05f : 0f;
                return new Color(c.r + n + bevel + line, c.g + n + bevel + line, c.b + n + bevel + line, 1f);
            });
            foreach (var p in new[] { new Vector2(22, 22), new Vector2(S - 22, 22), new Vector2(22, S - 22), new Vector2(S - 22, S - 22) })
                lab.Shape(q => Circle(q, p, 6f), new Color(0.55f, 0.6f, 0.66f));
            ConfigureTexture(Save(lab, Folder, "floor_lab"));

            // podea grădină: piatră cu mușchi
            var garden = new Canvas(S, S, Color.white);
            garden.Apply((x, y, c) =>
            {
                float u = x / (float)S, v = y / (float)S;
                float stone = Fbm(u, v, 4, 7);
                float moss = Mathf.Clamp01((Fbm(u, v, 8, 13) - 0.45f) * 4f);
                Color s = Color.Lerp(new Color(0.55f, 0.56f, 0.5f), new Color(0.68f, 0.68f, 0.6f), stone);
                Color m = new Color(0.33f, 0.55f, 0.25f);
                float edge = Mathf.Min(Mathf.Min(x, y), Mathf.Min(S - 1 - x, S - 1 - y));
                float rim = edge < 8 ? -0.12f : 0f;
                Color o = Color.Lerp(s, m, moss * 0.8f);
                return new Color(o.r + rim, o.g + rim, o.b + rim, 1f);
            });
            ConfigureTexture(Save(garden, Folder, "floor_garden"));

            // podea centrală: metal închis, model în romburi, dungi de avertizare pe margini
            var plant = new Canvas(S, S, new Color(0.24f, 0.26f, 0.3f));
            plant.Apply((x, y, c) =>
            {
                float d = ((x + y) % 32 < 3 || ((x - y + 1024) % 32) < 3) ? 0.05f : 0f;
                float n = Fbm(x / (float)S, y / (float)S, 16, 3) * 0.05f;
                float edge = Mathf.Min(Mathf.Min(x, y), Mathf.Min(S - 1 - x, S - 1 - y));
                if (edge < 14)
                {
                    bool stripe = ((x + y) / 16) % 2 == 0;
                    return stripe ? new Color(0.95f, 0.7f, 0.1f) : new Color(0.12f, 0.12f, 0.12f);
                }
                return new Color(c.r + d + n, c.g + d + n, c.b + d + n, 1f);
            });
            ConfigureTexture(Save(plant, Folder, "floor_plant"));

            // panou de perete (laborator)
            var wall = new Canvas(S, S, new Color(0.88f, 0.9f, 0.93f));
            wall.Apply((x, y, c) =>
            {
                float seam = (y % 64 < 2) ? -0.18f : 0f;
                float vseam = (x % 128 < 2) ? -0.12f : 0f;
                bool stripe = y > 150 && y < 170;
                float n = Fbm(x / (float)S, y / (float)S, 8, 5) * 0.04f;
                if (stripe) return new Color(0.15f, 0.65f, 0.95f);
                return new Color(c.r + seam + vseam + n, c.g + seam + vseam + n, c.b + seam + vseam + n, 1f);
            });
            ConfigureTexture(Save(wall, Folder, "wall_panel"));

            // metal (utilaje)
            var metal = new Canvas(S, S, Color.white);
            metal.Apply((x, y, c) =>
            {
                float n = Fbm(x / (float)S, y / (float)S * 0.25f, 16, 9);
                float v = 0.35f + n * 0.25f + ((y % 48) < 2 ? -0.1f : 0f);
                return new Color(v, v * 1.02f, v * 1.06f, 1f);
            });
            ConfigureTexture(Save(metal, Folder, "metal"));

            // apă: unde (caustice) tileable
            var water = new Canvas(S, S, Color.white);
            water.Apply((x, y, c) =>
            {
                float u = x / (float)S, v = y / (float)S;
                float w = 0f;
                w += Mathf.Sin((u * 4f + Fbm(u, v, 4, 21) * 2f) * Mathf.PI * 2f);
                w += Mathf.Sin((v * 3f + Fbm(v, u, 4, 22) * 2f) * Mathf.PI * 2f);
                float caustic = Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(w) * 0.7f), 4f);
                Color deep = new Color(0.10f, 0.42f, 0.62f), light = new Color(0.55f, 0.88f, 0.98f);
                var o = Color.Lerp(deep, light, caustic * 0.8f + Fbm(u, v, 8, 23) * 0.2f);
                o.a = 1f;
                return o;
            });
            ConfigureTexture(Save(water, Folder, "water"));

            // smocuri de iarbă (cu transparență)
            var grass = new Canvas(128, 128, new Color(0, 0, 0, 0));
            var rnd = new System.Random(5);
            for (int i = 0; i < 26; i++)
            {
                float bx = 10 + (float)rnd.NextDouble() * 108;
                float h = 50 + (float)rnd.NextDouble() * 70;
                float lean = ((float)rnd.NextDouble() - 0.5f) * 30f;
                float shade = 0.75f + (float)rnd.NextDouble() * 0.35f;
                var col = new Color(0.32f * shade, 0.68f * shade, 0.24f * shade, 1f);
                var b = new Vector2(bx, 0);
                grass.Shape(q => Triangle(q, b + new Vector2(-4, 0), b + new Vector2(4, 0), b + new Vector2(lean, h)), col);
            }
            ConfigureTexture(Save(grass, Folder, "grass"), true, true, TextureWrapMode.Clamp);

            // particulă moale
            var soft = new Canvas(64, 64, new Color(1, 1, 1, 0));
            soft.Apply((x, y, c) =>
            {
                float d = (new Vector2(x + 0.5f, y + 0.5f) - new Vector2(32, 32)).magnitude / 32f;
                float a = Mathf.Clamp01(1f - d);
                return new Color(1, 1, 1, a * a);
            });
            ConfigureTexture(Save(soft, Folder, "particle_soft"), true, true, TextureWrapMode.Clamp);

            // săgeata de direcție de sub robot
            var arrow = new Canvas(128, 128, new Color(1, 1, 1, 0));
            arrow.Shape(q => Union(
                Triangle(q, new Vector2(64, 122), new Vector2(22, 72), new Vector2(106, 72)),
                Box(q, new Vector2(64, 52), new Vector2(16, 26), 4f)), Color.white);
            ConfigureTexture(Save(arrow, Folder, "direction_arrow"), true, true, TextureWrapMode.Clamp);
        }

        private static void GenerateUiSprites()
        {
            // dreptunghi rotunjit (9-slice) pentru butoane și panouri
            var r = new Canvas(64, 64, new Color(1, 1, 1, 0));
            r.Shape(q => Box(q, new Vector2(32, 32), new Vector2(31, 31), 14f), Color.white);
            ConfigureSprite(Save(r, IconFolder, "ui_rounded"), new Vector4(20, 20, 20, 20));

            // contur rotunjit (evidențiere)
            var o = new Canvas(64, 64, new Color(1, 1, 1, 0));
            o.Shape(q => Mathf.Abs(Box(q, new Vector2(32, 32), new Vector2(29, 29), 13f)) - 2.5f, Color.white);
            ConfigureSprite(Save(o, IconFolder, "ui_outline"), new Vector4(20, 20, 20, 20));

            // cerc
            var c = new Canvas(64, 64, new Color(1, 1, 1, 0));
            c.Shape(q => Circle(q, new Vector2(32, 32), 30f), Color.white);
            ConfigureSprite(Save(c, IconFolder, "ui_circle"), Vector4.zero);
        }

        private static void GenerateIcons()
        {
            const int S = 128;
            var white = Color.white;
            var clear = new Color(1, 1, 1, 0);
            Vector2 C = new Vector2(64, 64);

            Icon("icon_forward", q => Union(
                Segment(q, new Vector2(64, 22), new Vector2(64, 84), 10f),
                Triangle(q, new Vector2(64, 114), new Vector2(28, 74), new Vector2(100, 74))));

            Icon("icon_left", q => Union(
                Segment(q, new Vector2(92, 20), new Vector2(92, 56), 9f),
                Arc(q, new Vector2(64, 56), 28f, 0f, 180f, 9f),
                Triangle(q, new Vector2(14, 60), new Vector2(58, 60), new Vector2(36, 26))));

            Icon("icon_right", q => Union(
                Segment(q, new Vector2(36, 20), new Vector2(36, 56), 9f),
                Arc(q, new Vector2(64, 56), 28f, 0f, 180f, 9f),
                Triangle(q, new Vector2(70, 60), new Vector2(114, 60), new Vector2(92, 26))));

            Icon("icon_jump", q => Union(
                Arc(q, new Vector2(60, 46), 38f, 20f, 180f, 8f),
                Triangle(q, new Vector2(86, 72), new Vector2(116, 50), new Vector2(84, 34)),
                Segment(q, new Vector2(10, 14), new Vector2(118, 14), 5f)));

            Icon("icon_interact", q => Union(
                Arc(q, C, 38f, 120f, 60f, 8f),
                Segment(q, new Vector2(64, 64), new Vector2(64, 110), 8f)));

            Icon("icon_wait", q => Union(
                Segment(q, new Vector2(28, 112), new Vector2(100, 112), 7f),
                Segment(q, new Vector2(28, 16), new Vector2(100, 16), 7f),
                Mathf.Abs(Triangle(q, new Vector2(36, 104), new Vector2(92, 104), new Vector2(64, 64))) - 4f,
                Triangle(q, new Vector2(64, 64), new Vector2(38, 24), new Vector2(90, 24))));

            Icon("icon_repeat", q => Union(
                Arc(q, C, 38f, 30f, 170f, 8f),
                Arc(q, C, 38f, 210f, 350f, 8f),
                Triangle(q, new Vector2(10, 74), new Vector2(46, 74), new Vector2(28, 46)),
                Triangle(q, new Vector2(82, 54), new Vector2(118, 54), new Vector2(100, 82))));

            Icon("icon_repeat_end", q => Union(
                Segment(q, new Vector2(84, 18), new Vector2(84, 110), 8f),
                Segment(q, new Vector2(44, 110), new Vector2(84, 110), 8f),
                Segment(q, new Vector2(44, 18), new Vector2(84, 18), 8f),
                Circle(q, new Vector2(40, 64), 10f)));

            Icon("icon_lock", q => Union(
                Box(q, new Vector2(64, 46), new Vector2(38, 30), 8f),
                Arc(q, new Vector2(64, 76), 24f, 0f, 180f, 8f),
                Segment(q, new Vector2(40, 76), new Vector2(40, 70), 8f),
                Segment(q, new Vector2(88, 76), new Vector2(88, 70), 8f)));

            Icon("icon_check", q => Union(
                Segment(q, new Vector2(22, 66), new Vector2(52, 34), 11f),
                Segment(q, new Vector2(52, 34), new Vector2(108, 98), 11f)));

            Icon("icon_star", q =>
            {
                float d = float.MaxValue;
                for (int i = 0; i < 5; i++)
                {
                    float a0 = (90f + i * 72f) * Mathf.Deg2Rad, a1 = (90f + i * 72f + 144f) * Mathf.Deg2Rad;
                    var p0 = C + new Vector2(Mathf.Cos(a0), Mathf.Sin(a0)) * 56f;
                    var p1 = C + new Vector2(Mathf.Cos(a1), Mathf.Sin(a1)) * 56f;
                    d = Mathf.Min(d, Triangle(q, C, p0, p1));
                }
                return d;
            });

            Icon("icon_pause", q => Union(
                Box(q, new Vector2(44, 64), new Vector2(12, 40), 4f),
                Box(q, new Vector2(84, 64), new Vector2(12, 40), 4f)));

            Icon("icon_play", q => Triangle(q, new Vector2(36, 112), new Vector2(36, 16), new Vector2(112, 64)));

            Icon("icon_stop", q => Box(q, C, new Vector2(40, 40), 8f));

            Icon("icon_help", q => Union(
                Arc(q, new Vector2(64, 82), 26f, -60f, 180f, 9f),
                Segment(q, new Vector2(77, 60), new Vector2(64, 46), 9f),
                Circle(q, new Vector2(64, 18), 10f)));

            Icon("icon_hint", q => Union(
                Circle(q, new Vector2(64, 76), 34f),
                Box(q, new Vector2(64, 26), new Vector2(18, 12), 4f)));

            Icon("icon_energy", q => Union(
                Triangle(q, new Vector2(74, 122), new Vector2(30, 58), new Vector2(68, 58)),
                Triangle(q, new Vector2(54, 6), new Vector2(98, 70), new Vector2(60, 70))));

            // rotiță (setări): inel + 8 dinți
            Icon("icon_settings", q =>
            {
                float d = Mathf.Abs(Circle(q, C, 30f)) - 12f;
                for (int i = 0; i < 8; i++)
                {
                    float a = i * 45f * Mathf.Deg2Rad;
                    d = Mathf.Min(d, Circle(q, C + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 46f, 11f));
                }
                return Mathf.Max(d, -Circle(q, C, 16f));
            });

            void Icon(string name, Func<Vector2, float> sdf)
            {
                var cv = new Canvas(S, S, clear);
                cv.Shape(sdf, white);
                ConfigureSprite(Save(cv, IconFolder, name), Vector4.zero);
            }
        }
    }
}
