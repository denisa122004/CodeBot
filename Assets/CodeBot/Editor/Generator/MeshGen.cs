using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace CodeBot.EditorTools
{
    /// <summary>Meshuri low-poly simple, generate prin cod și salvate ca asset (.asset).</summary>
    public static class MeshGen
    {
        public const string Folder = "Assets/CodeBot/Generated/Meshes";

        public static Mesh Get(string name) => AssetDatabase.LoadAssetAtPath<Mesh>($"{Folder}/{name}.asset");

        /// <summary>Mesh-urile primitive Unity (Cube, Sphere, Cylinder...).</summary>
        public static Mesh Primitive(PrimitiveType t)
        {
            var go = GameObject.CreatePrimitive(t);
            var m = go.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(go);
            return m;
        }

        public static void GenerateAll()
        {
            Save("Cone6", Cone(6, 0.5f, 1f));
            Save("Cone8", Cone(8, 0.5f, 1f));
            Save("Crystal", Octahedron(0.22f, 0.36f));
            Save("Ring", Torus(0.42f, 0.05f, 24, 6));
            Save("RingThin", Torus(0.45f, 0.025f, 24, 5));
            Save("Rock", Rock(7));
            Save("Prism6", Cylinder(6, 0.5f, 1f));
        }

        private static void Save(string name, Mesh mesh)
        {
            GenGuard.EnsureFolder(Folder);
            string path = $"{Folder}/{name}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
            {
                if (!GenGuard.CanWrite(path)) return;
                existing.Clear();
                existing.vertices = mesh.vertices;
                existing.triangles = mesh.triangles;
                existing.normals = mesh.normals;
                existing.uv = mesh.uv;
                existing.RecalculateBounds();
                EditorUtility.SetDirty(existing);
                AssetDatabase.SaveAssetIfDirty(existing);
            }
            else
            {
                mesh.name = name;
                AssetDatabase.CreateAsset(mesh, path);
            }
            GenGuard.Record(path);
        }

        /// <summary>Construiește un mesh cu fețe plate (fiecare triunghi are propriile vârfuri) – aspect low-poly.</summary>
        private static Mesh Flat(List<Vector3> tris)
        {
            var m = new Mesh();
            var v = tris.ToArray();
            var idx = new int[v.Length];
            var uv = new Vector2[v.Length];
            for (int i = 0; i < idx.Length; i++) { idx[i] = i; uv[i] = new Vector2(v[i].x + 0.5f, v[i].y); }
            m.vertices = v;
            m.triangles = idx;
            m.uv = uv;
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        private static Mesh Cone(int sides, float radius, float height)
        {
            var t = new List<Vector3>();
            Vector3 apex = new Vector3(0, height, 0), center = Vector3.zero;
            for (int i = 0; i < sides; i++)
            {
                float a0 = i * Mathf.PI * 2 / sides, a1 = (i + 1) * Mathf.PI * 2 / sides;
                var p0 = new Vector3(Mathf.Cos(a0) * radius, 0, Mathf.Sin(a0) * radius);
                var p1 = new Vector3(Mathf.Cos(a1) * radius, 0, Mathf.Sin(a1) * radius);
                t.Add(p0); t.Add(apex); t.Add(p1);
                t.Add(p1); t.Add(center); t.Add(p0);
            }
            return Flat(t);
        }

        private static Mesh Cylinder(int sides, float radius, float height)
        {
            var t = new List<Vector3>();
            Vector3 top = new Vector3(0, height, 0), bottom = Vector3.zero;
            for (int i = 0; i < sides; i++)
            {
                float a0 = i * Mathf.PI * 2 / sides, a1 = (i + 1) * Mathf.PI * 2 / sides;
                var b0 = new Vector3(Mathf.Cos(a0) * radius, 0, Mathf.Sin(a0) * radius);
                var b1 = new Vector3(Mathf.Cos(a1) * radius, 0, Mathf.Sin(a1) * radius);
                var t0 = b0 + top; var t1 = b1 + top;
                t.Add(b0); t.Add(t0); t.Add(t1);
                t.Add(b0); t.Add(t1); t.Add(b1);
                t.Add(t0); t.Add(top); t.Add(t1);
                t.Add(b1); t.Add(bottom); t.Add(b0);
            }
            return Flat(t);
        }

        private static Mesh Octahedron(float radius, float halfHeight)
        {
            var t = new List<Vector3>();
            Vector3 up = new Vector3(0, halfHeight, 0), down = new Vector3(0, -halfHeight, 0);
            var ring = new Vector3[4];
            for (int i = 0; i < 4; i++) ring[i] = new Vector3(Mathf.Cos(i * Mathf.PI / 2) * radius, 0, Mathf.Sin(i * Mathf.PI / 2) * radius);
            for (int i = 0; i < 4; i++)
            {
                var a = ring[i]; var b = ring[(i + 1) % 4];
                t.Add(a); t.Add(up); t.Add(b);
                t.Add(b); t.Add(down); t.Add(a);
            }
            return Flat(t);
        }

        private static Mesh Torus(float radius, float tube, int segments, int sides)
        {
            var t = new List<Vector3>();
            Vector3 P(int s, int k)
            {
                float a = s * Mathf.PI * 2 / segments, b = k * Mathf.PI * 2 / sides;
                var center = new Vector3(Mathf.Cos(a) * radius, 0, Mathf.Sin(a) * radius);
                var dir = center.normalized;
                return center + dir * Mathf.Cos(b) * tube + Vector3.up * Mathf.Sin(b) * tube;
            }
            for (int s = 0; s < segments; s++)
                for (int k = 0; k < sides; k++)
                {
                    var a = P(s, k); var b = P(s + 1, k); var c = P(s + 1, k + 1); var d = P(s, k + 1);
                    t.Add(a); t.Add(d); t.Add(c);
                    t.Add(a); t.Add(c); t.Add(b);
                }
            return Flat(t);
        }

        /// <summary>Piatră: icosaedru cu vârfurile deplasate pseudo-aleator.</summary>
        private static Mesh Rock(int seed)
        {
            float g = (1f + Mathf.Sqrt(5f)) / 2f;
            var v = new List<Vector3>
            {
                new Vector3(-1, g, 0), new Vector3(1, g, 0), new Vector3(-1, -g, 0), new Vector3(1, -g, 0),
                new Vector3(0, -1, g), new Vector3(0, 1, g), new Vector3(0, -1, -g), new Vector3(0, 1, -g),
                new Vector3(g, 0, -1), new Vector3(g, 0, 1), new Vector3(-g, 0, -1), new Vector3(-g, 0, 1)
            };
            var rnd = new System.Random(seed);
            for (int i = 0; i < v.Count; i++)
            {
                float s = 0.8f + (float)rnd.NextDouble() * 0.35f;
                var p = v[i].normalized * 0.5f * s;
                p.y = Mathf.Max(p.y * 0.75f, -0.1f);
                v[i] = p;
            }
            int[] f =
            {
                0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
                3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1
            };
            var t = new List<Vector3>();
            for (int i = 0; i < f.Length; i += 3) { t.Add(v[f[i]]); t.Add(v[f[i + 1]]); t.Add(v[f[i + 2]]); }
            return Flat(t);
        }
    }
}
