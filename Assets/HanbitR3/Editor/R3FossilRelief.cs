#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace HanbitPlans
{
    public static class R3FossilRelief
    {
        const string Folder = "Assets/HanbitR3/FossilPath/Art";
        static readonly string[] Names = { "Ammonite", "FossilFish", "ThreeToedTrack" };

        // Local -Z faces the visitor. Existing prefab edits always win.
        public static GameObject Place(Transform parent, int index, Vector3 worldPosition, float yawDegrees)
        {
            if (index < 0 || index >= Names.Length) throw new ArgumentOutOfRangeException(nameof(index));
            if (Application.isPlaying) throw new InvalidOperationException("Build the fossil study in Edit Mode.");
            string path = Folder + "/" + Names[index] + ".prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (!prefab)
            {
                if (File.Exists(path) || !string.IsNullOrEmpty(AssetDatabase.AssetPathToGUID(path)))
                    throw new IOException("Cannot load existing prefab. Preserving " + path);
                EnsureFolder(Folder);
                prefab = Build(index, path);
            }
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            instance.transform.SetPositionAndRotation(worldPosition, Quaternion.Euler(0, yawDegrees, 0));
            PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
            Undo.RegisterCreatedObjectUndo(instance, "Place fossil");
            return instance;
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int i = path.LastIndexOf('/');
            if (i < 0) throw new IOException("Project Assets folder unavailable.");
            string root = path.Substring(0, i);
            EnsureFolder(root);
            if (string.IsNullOrEmpty(AssetDatabase.CreateFolder(root, path.Substring(i + 1))))
                throw new IOException("Cannot create " + path);
        }

        static void SaveAsset(UnityEngine.Object asset, string name)
        {
            string path = AssetDatabase.GenerateUniqueAssetPath(Folder + "/" + name);
            if (string.IsNullOrEmpty(path) || File.Exists(path)) throw new IOException("Refusing to overwrite " + path);
            AssetDatabase.CreateAsset(asset, path);
        }

        // One small sRGB palette and one lit material for all three exhibits.
        static Material Palette()
        {
            const string file = "Sandstone.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(Folder + "/" + file);
            if (existing) return existing;
            Shader shader = GraphicsSettings.currentRenderPipeline == null
                ? Shader.Find("Standard") : GraphicsSettings.currentRenderPipeline.defaultShader;
            if (!shader) throw new InvalidOperationException("No lit shader for the active render pipeline.");
            int[] swatches = {
                0x73523E, 0x684936, 0x75523A, 0x775741, 0xAC8362, 0x956C4B, 0x583F31, 0x473326,
                0xE8C590, 0xFFE7BC, 0xD7A769, 0xBD884A, 0x30261C, 0xE7B459, 0xF7D38D, 0x865C3E
            };
            var tex = new Texture2D(16, 1, TextureFormat.RGBA32, false, false)
                { name = "Fossil pigments", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            for (int i = 0; i < swatches.Length; ++i)
            {
                int rgb = swatches[i];
                tex.SetPixel(i, 0, new Color32((byte)(rgb >> 16), (byte)((rgb >> 8) & 255), (byte)(rgb & 255), 255));
            }
            tex.Apply(false, false);
            SaveAsset(tex, "Pigments.asset");
            var mat = new Material(shader) { name = "Sandstone" };
            foreach (string key in new[] { "_BaseMap", "_MainTex", "_BaseColorMap" })
                if (mat.HasProperty(key)) mat.SetTexture(key, tex);
            foreach (string key in new[] { "_Smoothness", "_Glossiness" })
                if (mat.HasProperty(key)) mat.SetFloat(key, .14f);
            SaveAsset(mat, file);
            return mat;
        }

        static GameObject Build(int id, string path)
        {
            Material mat = Palette();
            var root = new GameObject(Names[id]);
            try
            {
                var slab = new Surface();
                slab.Rock(id);
                slab.Attach(root, "Rock", mat);
                var carving = new Surface();
                if (id == 0) carving.Shell();
                else if (id == 1) carving.Fish();
                else carving.Foot();
                carving.Attach(root, "Relief", mat);
                var result = PrefabUtility.SaveAsPrefabAsset(root, path);
                if (!result) throw new IOException("Cannot create " + path + ". Run outside asset editing batches.");
                return result;
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        // Each child is a single static mesh. No per-bone objects or runtime updates.
        sealed class Surface
        {
            readonly List<Vector3> vertices = new List<Vector3>();
            readonly List<Vector2> uv = new List<Vector2>();
            readonly List<int> indices = new List<int>();

            void Tri(Vector3 a, Vector3 b, Vector3 c, int color)
            {
                if (Vector3.Cross(b - a, c - a).sqrMagnitude < 1e-16f) return;
                int n = vertices.Count;
                vertices.Add(a); vertices.Add(b); vertices.Add(c);
                Vector2 pigment = new Vector2((color + .5f) / 16f, .5f);
                uv.Add(pigment); uv.Add(pigment); uv.Add(pigment);
                indices.Add(n); indices.Add(n + 1); indices.Add(n + 2);
            }

            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int color)
            {
                Tri(a, b, c, color); Tri(a, c, d, color);
            }

            public void Attach(GameObject root, string label, Material material)
            {
                if (vertices.Count == 0 || vertices.Count > 65535) throw new InvalidOperationException("Fossil mesh size");
                var mesh = new Mesh { name = root.name + "_" + label };
                mesh.SetVertices(vertices);
                mesh.SetUVs(0, uv);
                mesh.SetTriangles(indices, 0);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                SaveAsset(mesh, mesh.name + ".asset");
                var part = new GameObject(label);
                part.transform.SetParent(root.transform, false);
                part.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = part.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = true;
            }

            static Vector3 V(float x, float y, float depth = 0) => new Vector3(x, y, -depth);
            static Vector3 Polar(float a) => V(Mathf.Cos(a), Mathf.Sin(a));

            public void Rock(int id)
            {
                const int count = 22;
                var ring = new Vector3[count];
                float w = id == 0 ? .90f : id == 1 ? 1.175f : 1f;
                float h = id == 0 ? .86f : id == 1 ? .82f : .98f;
                var rng = new System.Random(945 + id);
                for (int i = 0; i < count; i++)
                {
                    float a = -2 * Mathf.PI * i / count;
                    float r = .953f + .047f * (float)rng.NextDouble();
                    ring[i] = V(w * Mathf.Cos(a) * r, h * Mathf.Sin(a) * r);
                }
                for (int i = 0; i < count; i++)
                {
                    Vector3 a = ring[i], b = ring[(i + 1) % count];
                    Vector3 lip = Vector3.forward * .065f;
                    Vector3 back = Vector3.forward * .32f;
                    Vector3 p = a * .936f, q = b * .936f;
                    Tri(Vector3.zero, p, q, rng.Next(4));
                    Quad(p, a + lip, b + lip, q, 4 + rng.Next(2));
                    Quad(a + lip, a * .97f + back, b * .97f + back, b + lip, 6 + rng.Next(2));
                    Tri(back, b * .97f + back, a * .97f + back, 7);
                }
                for (int i = 0; i <= id; i++)
                {
                    float x = (i - id * .5f) * .078f;
                    Ridge(V(x, -.80f * h), V(x, -.70f * h), .017f, .017f, 13);
                }
            }

            // A faceted half-round section extruded along the fossil line.
            void Ridge(Vector3 a, Vector3 b, float ra, float rb, int color, float rise = .76f)
            {
                Vector3 side = V(a.y - b.y, b.x - a.x).normalized;
                Vector3 u = a + side * ra, v = b + side * rb;
                for (int i = 1; i <= 5; i++)
                {
                    float t = i * Mathf.PI / 5;
                    Vector3 offset = side * Mathf.Cos(t) + Vector3.back * (rise * Mathf.Sin(t));
                    Vector3 p = a + offset * ra, q = b + offset * rb;
                    Quad(u, v, q, p, color);
                    Tri(a, u, p, color);
                    Tri(b, q, v, color);
                    u = p; v = q;
                }
            }

            void Knob(float x, float y, float rx, float ry, float baseDepth, float height, int color)
            {
                const int n = 12;
                for (int i = 0; i < n; i++)
                {
                    Vector3 u = Polar(-2 * Mathf.PI * i / n), v = Polar(-2 * Mathf.PI * (i + 1) / n);
                    Vector3 p = V(x, y, baseDepth), q = V(x, y, baseDepth + height * .75f);
                    Vector3 a = V(u.x * rx, u.y * ry), b = V(v.x * rx, v.y * ry);
                    Quad(q + a * .72f, p + a, p + b, q + b * .72f, color);
                    Tri(V(x, y, baseDepth + height), q + a * .72f, q + b * .72f, color);
                }
            }

            public void Shell()
            {
                const int steps = 110;
                Vector3 origin = V(.045f, -.03f);
                Vector3 last = Vector3.zero;
                float prevWidth = 0;
                for (int i = 0; i <= steps; i++)
                {
                    float t = i / (float)steps, angle = t * Mathf.PI * 4.9f + 1.9f;
                    float r = .032f * Mathf.Exp(t * 2.54f);
                    Vector3 point = origin + Polar(angle) * r;
                    if (i > 0) Ridge(last, point, prevWidth, .46f * r, 10, .62f);
                    if (i % 2 == 0 && i > 4)
                    {
                        Vector3 mid = point + Vector3.back * (.28f * r);
                        Vector3 inner = point - Polar(angle - .18f) * (.4f * r) + Vector3.back * (.115f * r);
                        Vector3 outer = point + Polar(angle + .23f) * (.42f * r) + Vector3.back * (.11f * r);
                        Ridge(inner, mid, .02f * r, .052f * r, 9);
                        Ridge(mid, outer, .052f * r, .019f * r, 9);
                    }
                    last = point; prevWidth = .46f * r;
                }
                Knob(origin.x, origin.y, .03f, .03f, 0, .021f, 8);
            }

            public void Fish()
            {
                for (int k = -4; k <= 4; k++)
                    Ridge(V(.65f, -.04f), V(1.008f - .035f * (4 - Mathf.Abs(k)), k * .067f), .022f, .005f, 8);
                for (int j = 0; j < 15; j++)
                {
                    float x = -.56f + j * .085f, y = .04f * Mathf.Cos(x * 4) - .01f;
                    float s = (x + .16f) / .94f, length = .34f * (1 - s * s);
                    for (int sign = -1; sign <= 1; sign += 2)
                    {
                        float r = sign * length;
                        Vector3 knee = V(x + .035f, y + r * .62f);
                        Ridge(V(x, y), knee, .019f, .014f, 9);
                        Ridge(knee, V(x + .14f, y + r), .014f, .004f, 8);
                    }
                    Knob(x, y, .044f, .05f, 0, .046f, 8);
                }
                for (int i = 0; i < 7; i++)
                    Ridge(V(-.36f + .054f * i, .29f), V(.014f + .031f * i, .53f - i * .03f), .013f, .006f, 11);
                Vector3 snout = V(-1.015f, -.025f), top = V(-.63f, .22f), gill = V(-.55f, -.155f);
                Vector3 hub = V(-.74f, -.02f, .065f);
                Tri(snout, top, hub, 9); Tri(top, gill, hub, 8);
                Tri(gill, snout, hub, 10);
                Ridge(V(-.96f, -.105f), V(-.58f, -.195f), .016f, .043f, 9);
                Knob(-.755f, .03f, .063f, .062f, .019f, .059f, 12);
            }

            public void Foot()
            {
                for (int i = -1; i <= 1; ++i)
                {
                    float length = i == 0 ? .735f : .475f;
                    Vector3 a = V(i * .24f, 0), b = V(i * .388f, length * .64f);
                    Vector3 c = V(i * .45f, length * .84f);
                    Ridge(V(0, -.32f), a, .157f, .12f, 8);
                    Ridge(a, b, .12f, .091f, 8);
                    Ridge(b, c, .091f, .061f, 8);
                    Ridge(c, V(i * .52f, length), .062f, .002f, 11);
                    Knob(a.x, a.y, .126f, .122f, .02f, .096f, 9);
                    Knob(b.x, b.y, .092f, .09f, .012f, .071f, 9);
                }
                Knob(0, -.34f, .225f, .21f, 0, .148f, 10);
            }
        }
    }
}
#endif
