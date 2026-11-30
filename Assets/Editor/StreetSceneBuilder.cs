using UnityEditor;
using UnityEngine;

namespace RHC7.EditorTools
{
    /// <summary>Builds the narrow street and townhouses visible through the laboratory windows.</summary>
    public static class StreetSceneBuilder
    {
        private const string MatFolder = "Assets/Materials/Game/Street";
        private static int _layer;
        private static Material _brick, _plaster, _stone, _trim, _roof, _windowDark, _windowLit, _door, _street, _sidewalk, _metal;

        public static void Build()
        {
            AssetDatabase.ImportAsset("Assets/Textures/Game/StreetSky.png", ImportAssetOptions.ForceUpdate);
            EnsureMaterials();
            _layer = EnsureLayer("StreetExterior");
            var cam = Camera.main;
            if (cam != null)
            {
                cam.cullingMask |= 1 << _layer;
                cam.farClipPlane = Mathf.Max(cam.farClipPlane, 100f);
            }

            var old = GameObject.Find("ExteriorCity");
            if (old != null) Object.DestroyImmediate(old);
            var oldWall = GameObject.Find("BackWallOpenings");
            if (oldWall != null) Object.DestroyImmediate(oldWall);

            var backWall = GameObject.Find("BackWall");
            if (backWall != null) backWall.SetActive(false);
            foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
                if (r.name == "WindowGlass") r.enabled = false;

            BuildWallOpenings();

            var root = new GameObject("ExteriorCity").transform;
            root.gameObject.layer = _layer;
            BuildGround(root);
            BuildHouses(root);
            BuildStreetProps(root);
            BuildSky(root);
            BuildLights(root);

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.0035f;
            RenderSettings.fogColor = new Color(0.40f, 0.44f, 0.48f);

            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
                UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene());
            Debug.Log("Street scene built.");
        }

        private static void BuildWallOpenings()
        {
            var wallMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Game/RoomWall.mat");
            if (wallMat == null) wallMat = _plaster;
            var root = new GameObject("BackWallOpenings").transform;
            root.position = Vector3.zero;

            float[] centers = { -6.4f, -3.2f, 0f, 3.2f, 6.4f };
            const float halfOpen = 0.95f;
            const float z = 6.68f;
            Cube(root, "WallBottom", new Vector3(0f, 0.875f, z), new Vector3(16.4f, 1.75f, 0.16f), wallMat, 0);
            Cube(root, "WallTop", new Vector3(0f, 5.375f, z), new Vector3(16.4f, 0.85f, 0.16f), wallMat, 0);
            float left = -8.2f;
            foreach (float c in centers)
            {
                float right = c - halfOpen;
                if (right > left + 0.01f)
                    Cube(root, "WallPier", new Vector3((left + right) * 0.5f, 3.35f, z),
                        new Vector3(right - left, 3.2f, 0.16f), wallMat, 0);
                left = c + halfOpen;
            }
            if (left < 8.2f - 0.01f)
                Cube(root, "WallPier", new Vector3((left + 8.2f) * 0.5f, 3.35f, z),
                    new Vector3(8.2f - left, 3.2f, 0.16f), wallMat, 0);
        }

        private static void BuildGround(Transform root)
        {
            Cube(root, "Road", new Vector3(0f, -0.08f, 11.5f), new Vector3(70f, 0.16f, 12f), _street, _layer);
            Cube(root, "NearPavement", new Vector3(0f, 0.04f, 7.8f), new Vector3(70f, 0.10f, 2.4f), _sidewalk, _layer);
            Cube(root, "FarPavement", new Vector3(0f, 0.04f, 14.7f), new Vector3(70f, 0.10f, 2.2f), _sidewalk, _layer);
            Cube(root, "NearKerb", new Vector3(0f, 0.10f, 8.95f), new Vector3(70f, 0.20f, 0.12f), _stone, _layer);
            Cube(root, "FarKerb", new Vector3(0f, 0.10f, 13.62f), new Vector3(70f, 0.20f, 0.12f), _stone, _layer);
        }

        private static void BuildHouses(Transform root)
        {
            float[] centers = { -12.2f, -6.1f, 0f, 6.1f, 12.2f };
            float[] heights = { 9.2f, 10.4f, 8.8f, 10.6f, 9.4f };
            Material[] walls = { _brick, _plaster, _stone, _brick, _plaster };
            for (int i = 0; i < centers.Length; i++)
                BuildHouse(root, "House" + i, centers[i], 16.0f, 5.8f, 5.0f,
                    heights[i], walls[i], 60 + i * 17);
        }

        private static void BuildHouse(Transform root, string name, float x, float frontZ, float w, float depth,
            float h, Material wall, int seed)
        {
            var b = new GameObject(name).transform;
            b.SetParent(root, false);
            b.gameObject.layer = _layer;
            float cz = frontZ + depth * 0.5f;

            Cube(b, "Body", new Vector3(x, h * 0.5f, cz), new Vector3(w, h, depth), wall, _layer);
            Cube(b, "Plinth", new Vector3(x, 0.4f, frontZ - 0.05f), new Vector3(w + 0.15f, 0.8f, 0.12f), _stone, _layer);
            Cube(b, "FloorBand", new Vector3(x, 3.15f, frontZ - 0.06f), new Vector3(w + 0.18f, 0.18f, 0.14f), _trim, _layer);
            Cube(b, "Cornice", new Vector3(x, h - 0.15f, frontZ - 0.06f), new Vector3(w + 0.28f, 0.25f, 0.18f), _trim, _layer);

            // corner pilasters
            Cube(b, "PilasterL", new Vector3(x - w * 0.5f + 0.12f, h * 0.5f, frontZ - 0.05f),
                new Vector3(0.22f, h, 0.10f), _trim, _layer);
            Cube(b, "PilasterR", new Vector3(x + w * 0.5f - 0.12f, h * 0.5f, frontZ - 0.05f),
                new Vector3(0.22f, h, 0.10f), _trim, _layer);

            var rnd = new System.Random(seed);
            // Upper floors: three tall windows per floor.
            for (int floor = 0; floor < 2; floor++)
            {
                float wy = 4.55f + floor * 2.55f;
                for (int col = 0; col < 3; col++)
                {
                    float wx = x - w * 0.5f + 1.25f + col * 1.75f;
                    AddWindow(b, wx, wy, 0.90f, 1.55f, frontZ, rnd.NextDouble() < 0.35);
                }
            }

            // Ground floor: two tall windows and a door.
            AddWindow(b, x - 1.75f, 1.45f, 1.05f, 1.65f, frontZ, rnd.NextDouble() < 0.25);
            AddWindow(b, x + 1.75f, 1.45f, 1.05f, 1.65f, frontZ, rnd.NextDouble() < 0.25);
            float doorX = x + (rnd.NextDouble() < 0.5 ? -0.55f : 0.55f);
            Cube(b, "Door", new Vector3(doorX, 1.22f, frontZ - 0.07f), new Vector3(1.15f, 2.44f, 0.10f), _door, _layer);
            Cube(b, "DoorFrameL", new Vector3(doorX - 0.64f, 1.26f, frontZ - 0.12f), new Vector3(0.12f, 2.52f, 0.14f), _trim, _layer);
            Cube(b, "DoorFrameR", new Vector3(doorX + 0.64f, 1.26f, frontZ - 0.12f), new Vector3(0.12f, 2.52f, 0.14f), _trim, _layer);
            Cube(b, "DoorLintel", new Vector3(doorX, 2.55f, frontZ - 0.12f), new Vector3(1.42f, 0.15f, 0.14f), _trim, _layer);
            Cube(b, "Step", new Vector3(doorX, 0.09f, frontZ - 0.34f), new Vector3(1.55f, 0.18f, 0.58f), _stone, _layer);
            Cube(b, "DoorLamp", new Vector3(doorX, 2.85f, frontZ - 0.30f), new Vector3(0.22f, 0.30f, 0.20f), _windowLit, _layer);

            // Shutters on the upper windows give the facades a lived-in silhouette.
            for (int floor = 0; floor < 2; floor++)
            {
                float wy = 4.55f + floor * 2.55f;
                for (int col = 0; col < 3; col++)
                {
                    float wx = x - w * 0.5f + 1.25f + col * 1.75f;
                    Cube(b, "ShutterL", new Vector3(wx - 0.60f, wy, frontZ - 0.035f), new Vector3(0.18f, 1.55f, 0.06f), _door, _layer);
                    Cube(b, "ShutterR", new Vector3(wx + 0.60f, wy, frontZ - 0.035f), new Vector3(0.18f, 1.55f, 0.06f), _door, _layer);
                }
            }

            GableRoof(b, x, frontZ, w, depth, h, 2.2f, _roof);
            Cube(b, "Chimney", new Vector3(x - w * 0.28f, h + 2.25f, cz), new Vector3(0.55f, 1.5f, 0.55f), _brick, _layer);
            Cube(b, "ChimneyCap", new Vector3(x - w * 0.28f, h + 3.05f, cz), new Vector3(0.72f, 0.16f, 0.72f), _stone, _layer);
        }

        private static void AddWindow(Transform parent, float x, float y, float w, float h, float frontZ, bool lit)
        {
            Cube(parent, "WindowFrame", new Vector3(x, y, frontZ - 0.02f), new Vector3(w + 0.20f, h + 0.20f, 0.06f), _trim, _layer);
            Cube(parent, "WindowPane", new Vector3(x, y, frontZ - 0.06f), new Vector3(w, h, 0.06f), lit ? _windowLit : _windowDark, _layer);
            Cube(parent, "WindowBarH", new Vector3(x, y + h * 0.18f, frontZ - 0.10f), new Vector3(w, 0.06f, 0.05f), _trim, _layer);
            Cube(parent, "WindowBarV", new Vector3(x, y, frontZ - 0.10f), new Vector3(0.06f, h, 0.05f), _trim, _layer);
            Cube(parent, "WindowSill", new Vector3(x, y - h * 0.5f - 0.07f, frontZ - 0.11f), new Vector3(w + 0.34f, 0.10f, 0.18f), _trim, _layer);
        }

        private static void GableRoof(Transform parent, float x, float frontZ, float w, float depth, float h,
            float roofHeight, Material mat)
        {
            var go = new GameObject("GableRoof");
            go.transform.SetParent(parent, false);
            go.gameObject.layer = _layer;
            var mf = go.AddComponent<MeshFilter>();
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            var mesh = new Mesh();
            mesh.name = "TownhouseGableRoof";
            float ov = 0.35f;
            float x1 = x - w * 0.5f - ov, x2 = x + w * 0.5f + ov;
            float z1 = frontZ - ov, z2 = frontZ + depth + ov, zc = frontZ + depth * 0.5f;
            float y0 = h, y1 = h + roofHeight;
            Vector3[] v =
            {
                new Vector3(x1, y0, z1), new Vector3(x2, y0, z1),
                new Vector3(x2, y1, zc), new Vector3(x1, y1, zc),
                new Vector3(x1, y0, z2), new Vector3(x2, y0, z2)
            };
            int[] tris = { 0, 2, 1, 0, 3, 2, 4, 5, 2, 4, 2, 3, 0, 4, 3, 1, 2, 5 };
            mesh.vertices = v;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            mf.sharedMesh = mesh;
        }

        private static void BuildStreetProps(Transform root)
        {
            var p = new GameObject("StreetProps").transform;
            p.SetParent(root, false);
            p.gameObject.layer = _layer;
            for (int i = 0; i < 3; i++)
            {
                float x = -9f + i * 9f;
                Cylinder(p, "LampPost", new Vector3(x, 1.8f, 9.4f), new Vector3(0.10f, 1.8f, 0.10f), _metal, _layer);
                Cube(p, "LampHead", new Vector3(x, 3.65f, 9.4f), new Vector3(0.36f, 0.45f, 0.36f), _windowLit, _layer);
                var lgo = new GameObject("LampLight");
                lgo.transform.SetParent(p, false);
                lgo.transform.position = new Vector3(x, 3.6f, 9.4f);
                var l = lgo.AddComponent<Light>();
                l.type = LightType.Point;
                l.color = new Color(1f, 0.72f, 0.42f);
                l.range = 6f;
                l.intensity = 1.5f;
                l.shadows = LightShadows.None;
                l.cullingMask = 1 << _layer;
            }
            // small street tree
            Cylinder(p, "TreeTrunk", new Vector3(12.4f, 1.25f, 9.8f), new Vector3(0.22f, 1.25f, 0.22f), _door, _layer);
            for (int i = 0; i < 3; i++)
            {
                var s = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                s.name = "TreeCrown";
                s.transform.SetParent(p, false);
                s.transform.localPosition = new Vector3(12.4f + (i - 1) * 0.42f, 2.9f + (i % 2) * 0.35f, 9.8f);
                s.transform.localScale = new Vector3(1.5f, 1.3f, 1.5f);
                Object.DestroyImmediate(s.GetComponent<Collider>());
                s.GetComponent<Renderer>().sharedMaterial = _metal;
                s.layer = _layer;
            }
        }

        private static void BuildSky(Transform root)
        {
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Game/StreetSky.png");
            if (tex == null) return;
            var mat = AssetDatabase.LoadAssetAtPath<Material>(MatFolder + "/StreetSky.mat");
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                mat.name = "StreetSky";
                AssetDatabase.CreateAsset(mat, MatFolder + "/StreetSky.mat");
            }
            mat.SetTexture("_BaseMap", tex);
            mat.SetTexture("_MainTex", tex);
            mat.SetColor("_BaseColor", Color.white);
            EditorUtility.SetDirty(mat);
            var sky = Cube(root, "SkyBackdrop", new Vector3(0f, 15f, 40f), new Vector3(60f, 34f, 0.2f), mat, _layer);
            var r = sky.GetComponent<Renderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        private static void BuildLights(Transform root)
        {
            AddPoint(root, "FacadeWarmA", new Vector3(-8f, 6f, 10.5f), new Color(1f, 0.78f, 0.55f), 12f, 22f);
            AddPoint(root, "FacadeWarmB", new Vector3(0f, 6.5f, 10.5f), new Color(1f, 0.80f, 0.58f), 12f, 22f);
            AddPoint(root, "FacadeWarmC", new Vector3(8f, 6f, 10.5f), new Color(1f, 0.78f, 0.55f), 12f, 22f);

            var spotGo = new GameObject("StreetFill");
            spotGo.transform.SetParent(root, false);
            spotGo.transform.position = new Vector3(0f, 10f, 8f);
            spotGo.transform.rotation = Quaternion.LookRotation(new Vector3(0f, 3f, 18f) - spotGo.transform.position);
            var spot = spotGo.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.color = new Color(1f, 0.82f, 0.62f);
            spot.intensity = 18f;
            spot.range = 40f;
            spot.spotAngle = 110f;
            spot.shadows = LightShadows.None;
            spot.cullingMask = 1 << _layer;

            var keyGo = new GameObject("StreetKey");
            keyGo.transform.SetParent(root, false);
            keyGo.transform.rotation = Quaternion.Euler(30f, 165f, 0f);
            var key = keyGo.AddComponent<Light>();
            key.type = LightType.Directional;
            key.color = new Color(1f, 0.84f, 0.68f);
            key.intensity = 0.85f;
            key.shadows = LightShadows.None;
            key.cullingMask = 1 << _layer;
        }

        private static void AddPoint(Transform root, string name, Vector3 pos, Color color, float intensity, float range)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.transform.position = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None;
            l.cullingMask = 1 << _layer;
        }

        private static GameObject Cube(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat, int layer)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            var col = go.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);
            go.GetComponent<Renderer>().sharedMaterial = mat;
            go.layer = layer;
            return go;
        }

        private static GameObject Cylinder(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat, int layer)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            var col = go.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);
            go.GetComponent<Renderer>().sharedMaterial = mat;
            go.layer = layer;
            return go;
        }

        private static void EnsureMaterials()
        {
            if (!AssetDatabase.IsValidFolder(MatFolder))
            {
                if (!AssetDatabase.IsValidFolder("Assets/Materials/Game")) AssetDatabase.CreateFolder("Assets/Materials", "Game");
                AssetDatabase.CreateFolder("Assets/Materials/Game", "Street");
            }
            var normal = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/PBR/PlasterNormal/normal.png");
            _brick = Mat("Brick", new Color(0.44f, 0.24f, 0.18f), 0.18f, normal);
            _plaster = Mat("Plaster", new Color(0.68f, 0.62f, 0.51f), 0.12f, normal);
            _stone = Mat("Stone", new Color(0.53f, 0.51f, 0.45f), 0.15f, normal);
            _trim = Mat("Trim", new Color(0.78f, 0.71f, 0.58f), 0.10f, normal);
            _roof = Mat("Roof", new Color(0.20f, 0.21f, 0.20f), 0.22f, normal);
            _windowDark = Mat("WindowDark", new Color(0.04f, 0.065f, 0.085f), 0.85f, null);
            _windowLit = Mat("WindowLit", new Color(0.16f, 0.10f, 0.05f), 0.50f, null, new Color(1f, 0.64f, 0.28f) * 2.0f);
            _door = Mat("Door", new Color(0.13f, 0.085f, 0.05f), 0.25f, null);
            _street = Mat("Road", new Color(0.19f, 0.20f, 0.20f), 0.12f, normal);
            _sidewalk = Mat("Pavement", new Color(0.43f, 0.41f, 0.36f), 0.14f, normal);
            _metal = Mat("Metal", new Color(0.12f, 0.13f, 0.14f), 0.45f, null);
        }

        private static Material Mat(string name, Color color, float smoothness, Texture2D normal, Color? emission = null)
        {
            string path = MatFolder + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                m.name = name;
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetColor("_BaseColor", color);
            m.SetColor("_Color", color);
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_Metallic", 0f);
            if (normal != null)
            {
                m.SetTexture("_BumpMap", normal);
                m.EnableKeyword("_NORMALMAP");
                m.SetFloat("_BumpScale", 0.55f);
            }
            if (emission.HasValue)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission.Value);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            EditorUtility.SetDirty(m);
            return m;
        }

        private static int EnsureLayer(string name)
        {
            int existing = LayerMask.NameToLayer(name);
            if (existing >= 0) return existing;
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (assets == null || assets.Length == 0) return 31;
            var so = new SerializedObject(assets[0]);
            var layers = so.FindProperty("layers");
            for (int i = 8; i < layers.arraySize; i++)
            {
                var el = layers.GetArrayElementAtIndex(i);
                if (string.IsNullOrEmpty(el.stringValue))
                {
                    el.stringValue = name;
                    so.ApplyModifiedProperties();
                    AssetDatabase.SaveAssets();
                    return i;
                }
            }
            return 31;
        }
    }
}
