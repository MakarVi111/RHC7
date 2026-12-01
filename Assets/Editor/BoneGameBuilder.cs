using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using TMPro;

namespace RHC7.EditorTools
{
    /// <summary>
    /// Builds the 16 cleanable bone prefabs from the hand-separated FBX scans,
    /// creates the 16 collection slots and wires the GameFlow scene references.
    /// Run from the menu or automatically after the scans are imported.
    /// </summary>
    public static class BoneGameBuilder
    {
        const string ModelFolder = "Assets/Models/Bones_Real2";
        const string PrefabFolder = "Assets/Resources/Bones";
        const string TagTemplatePath = PrefabFolder + "/NameTagTemplate.prefab";
        const string BoneMaterialPath = "Assets/Materials/Game/BoneCleanable.mat";

        [MenuItem("RHC7/Build Bone Game")]
        public static void Build()
        {
            AssetDatabase.Refresh();
            EnsureFolder("Assets/Resources");
            EnsureFolder(PrefabFolder);
            ConfigureModels();

            var boneMat = AssetDatabase.LoadAssetAtPath<Material>(BoneMaterialPath);
            if (boneMat == null)
            {
                Debug.LogError("[BoneGameBuilder] Missing " + BoneMaterialPath);
                return;
            }

            var tagTemplate = EnsureTagTemplate();
            if (tagTemplate == null)
            {
                Debug.LogError("[BoneGameBuilder] No tag template.");
                return;
            }

            var pages = BoneCatalog.PlayablePages();
            var built = new List<GameObject>();
            foreach (var page in pages)
            {
                string fbxPath = ModelFolder + "/" + page.id + ".fbx";
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
                if (model == null)
                {
                    Debug.LogError("[BoneGameBuilder] Missing model " + fbxPath);
                    continue;
                }
                built.Add(BuildPrefab(page, model, boneMat, tagTemplate));
            }

            CreateFinishedSlots();
            RemoveLegacyBones();
            WireGameFlow();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
                UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene());
            Debug.Log("[BoneGameBuilder] Built " + built.Count + " bone prefabs.");
        }

        static GameObject BuildPrefab(BonePage page, GameObject model, Material boneMat, GameObject tagTemplate)
        {
            string path = PrefabFolder + "/" + page.id + ".prefab";
            var old = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (old != null) AssetDatabase.DeleteAsset(path);

            var root = new GameObject(page.id);
            root.transform.position = Vector3.zero;
            root.transform.rotation = Quaternion.identity;
            root.transform.localScale = Vector3.one;

            var visual = (GameObject)PrefabUtility.InstantiatePrefab(model);
            visual.name = "Visual";
            visual.transform.SetParent(root.transform, false);
            visual.transform.localPosition = Vector3.zero;
            // The FBX importer puts the Z-up -> Y-up conversion and the unit
            // converison on the model root. Keep them on the visual child.
            visual.transform.localRotation = model.transform.localRotation;
            visual.transform.localScale = model.transform.localScale;

            var renderers = visual.GetComponentsInChildren<Renderer>(true);
            foreach (var r in renderers)
            {
                var mats = new Material[Mathf.Max(1, r.sharedMaterials.Length)];
                for (int i = 0; i < mats.Length; i++) mats[i] = boneMat;
                r.sharedMaterials = mats;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                r.receiveShadows = true;
            }

            var meshFilter = visual.GetComponentInChildren<MeshFilter>(true);
            var meshRenderer = visual.GetComponentInChildren<MeshRenderer>(true);

            var gameBone = root.AddComponent<GameBone>();
            gameBone.boneId = page.id;
            gameBone.displayName = page.title;
            gameBone.partName = ShortPart(page.title);
            gameBone.species = page.chapter == BoneChapter.Trex ? DinoSpecies.Trex : DinoSpecies.Triceratops;
            gameBone.isSkull = page.skull;
            gameBone.prepEuler = page.prepEuler;
            gameBone.identificationHint = HintFor(page.id);
            gameBone.boneMesh = meshFilter;
            gameBone.boneRenderer = meshRenderer;
            gameBone.boneMaterial = boneMat;

            // Collider on the bone root, sized to the visual's world footprint.
            var bounds = new Bounds(root.transform.position, Vector3.one * 0.2f);
            bool hasBounds = false;
            foreach (var r in renderers)
            {
                if (!hasBounds) { bounds = r.bounds; hasBounds = true; }
                else bounds.Encapsulate(r.bounds);
            }
            var box = root.AddComponent<BoxCollider>();
            box.center = bounds.center;
            box.size = bounds.size * 1.03f;

            // Tag
            var tag = (GameObject)PrefabUtility.InstantiatePrefab(tagTemplate);
            tag.name = page.id + "_NameTag";
            tag.transform.SetParent(root.transform, false);
            tag.transform.localPosition = Vector3.zero;
            tag.transform.localRotation = Quaternion.identity;
            tag.transform.localScale = Vector3.one * 0.78f;
            var specimenTag = tag.GetComponent<SpecimenTag>();
            if (specimenTag != null)
            {
                specimenTag.bone = gameBone;
                specimenTag.rise = 0.075f;
                specimenTag.side = 0.075f;
            }
            var tmp = tag.GetComponentInChildren<TMP_Text>(true);
            if (tmp != null)
            {
                tmp.text = page.TagText;
                tmp.enableAutoSizing = true;
                tmp.fontSizeMin = 1.2f;
                tmp.fontSizeMax = 3.2f;
                tmp.fontSize = 3.2f;
                tmp.textWrappingMode = TextWrappingModes.Normal;
                tmp.alignment = TextAlignmentOptions.Center;
            }
            tag.SetActive(false);
            gameBone.nameTag = specimenTag;

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        static string ShortPart(string title)
        {
            int dash = title.IndexOf(" —");
            if (dash > 0) return title.Substring(0, dash).Trim();
            return title;
        }

        static string HintFor(string id)
        {
            if (id.Contains("skull")) return "Массивный череп; ищите глазницы и зубной ряд.";
            if (id.Contains("jaw")) return "Парная кость с зубами; не путайте с черепом.";
            if (id.Contains("ilium")) return "Плоская пластина таза; сравните левую и правую.";
            if (id.Contains("femur")) return "Самая крупная кость задней конечности.";
            if (id.Contains("tibia")) return "Длинная кость голени; рядом видна тонкая малая берцовая.";
            if (id.Contains("foot")) return "Стопа: плюсневые кости и фаланги; сравните левую и правую.";
            if (id.Contains("forelimb")) return "Передняя конечность собрана целиком: плечо, предплечье, кисть.";
            if (id.Contains("hindlimb")) return "Задняя конечность собрана целиком: бедро, голень, стопа.";
            return "Сверьтесь с атласом.";
        }

        static GameObject EnsureTagTemplate()
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(TagTemplatePath);
            if (existing != null) return existing;

            var sourceTag = GameObject.Find("TrexSkull_NameTag");
            if (sourceTag == null)
            {
                // If the scene already has no legacy tag, search any specimen tag.
                var tags = Resources.FindObjectsOfTypeAll<SpecimenTag>();
                if (tags.Length > 0) sourceTag = tags[0].gameObject;
            }
            if (sourceTag == null)
            {
                Debug.LogError("[BoneGameBuilder] No source tag in the scene.");
                return null;
            }

            var clone = Object.Instantiate(sourceTag);
            clone.name = "NameTagTemplate";
            clone.transform.SetParent(null);
            clone.transform.position = Vector3.zero;
            clone.transform.rotation = Quaternion.identity;
            clone.transform.localScale = Vector3.one;
            clone.SetActive(false);
            var prefab = PrefabUtility.SaveAsPrefabAsset(clone, TagTemplatePath);
            Object.DestroyImmediate(clone);
            return prefab;
        }

        static void CreateFinishedSlots()
        {
            var crate = GameObject.Find("FinishedCrate");
            if (crate == null)
            {
                Debug.LogError("[BoneGameBuilder] FinishedCrate not found.");
                return;
            }
            var oldRoot = crate.transform.Find("FinishedSlots");
            if (oldRoot != null) Object.DestroyImmediate(oldRoot.gameObject);

            var slotRoot = new GameObject("FinishedSlots").transform;
            slotRoot.SetParent(crate.transform, false);
            slotRoot.localPosition = Vector3.zero;

            var slots = new List<Transform>();
            // 16 collection slots: four columns by four rows. The fitter keeps
            // every bone inside the crate walls even when the pile overlaps.
            for (int row = 0; row < 4; row++)
            {
                for (int col = 0; col < 4; col++)
                {
                    var slot = new GameObject("FinishedSlot" + (row * 4 + col + 1)).transform;
                    slot.SetParent(slotRoot, false);
                    slot.localPosition = new Vector3(
                        -0.75f + col * 0.50f,
                        0.22f,
                        -0.45f + row * 0.30f);
                    slot.localRotation = Quaternion.Euler(0f, 180f, 0f);
                    slots.Add(slot);
                }
            }

            var gf = Object.FindFirstObjectByType<GameFlow>();
            if (gf != null)
            {
                gf.finishedSlots = slots.ToArray();
                EditorUtility.SetDirty(gf);
            }
        }

        static void RemoveLegacyBones()
        {
            foreach (var name in new[] { "TrexSkull", "TrikeSkull", "TrexFemur" })
            {
                var go = GameObject.Find(name);
                if (go != null) Object.DestroyImmediate(go);
            }
            var gf = Object.FindFirstObjectByType<GameFlow>();
            if (gf != null)
            {
                gf.bones = new GameBone[0];
                EditorUtility.SetDirty(gf);
            }
        }

        static void WireGameFlow()
        {
            var gf = Object.FindFirstObjectByType<GameFlow>();
            if (gf == null) return;
            if (gf.cleaning == null) gf.cleaning = Object.FindFirstObjectByType<BoneCleaningV2>();
            if (gf.tools == null) gf.tools = Object.FindFirstObjectByType<ToolShelfInteraction>();
            if (gf.cam == null) gf.cam = Camera.main;
            if (gf.crateRoot == null)
            {
                var crate = GameObject.Find("SpecimenCrate");
                if (crate != null) gf.crateRoot = crate.transform;
            }
            if (gf.crateLid == null)
            {
                var lid = GameObject.Find("LidPivot");
                if (lid != null) gf.crateLid = lid.transform;
            }
            if (gf.referenceBook == null)
            {
                var book = GameObject.Find("ReferenceBook");
                if (book != null) gf.referenceBook = book.transform;
            }
            if (gf.bookLid == null && gf.referenceBook != null)
            {
                var lid = gf.referenceBook.Find("BookLid");
                if (lid != null) gf.bookLid = lid;
            }
            if (gf.prepPad == null)
            {
                var pad = GameObject.Find("BonePadV2");
                if (pad != null) gf.prepPad = pad.transform;
            }
            gf.totalBones = BoneCatalog.PlayablePages().Length;
            gf.mainBones = 12;
            gf.bonesPerDay = 4;
            EditorUtility.SetDirty(gf);
        }

        static void ConfigureModels()
        {
            var guids = AssetDatabase.FindAssets("t:Model", new[] { ModelFolder });
            foreach (var guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var imp = AssetImporter.GetAtPath(path) as ModelImporter;
                if (imp == null) continue;
                imp.isReadable = true;
                imp.materialImportMode = ModelImporterMaterialImportMode.None;
                imp.importAnimation = false;
                imp.importBlendShapes = false;
                imp.importCameras = false;
                imp.importLights = false;
                imp.meshCompression = ModelImporterMeshCompression.Off;
                imp.optimizeMeshPolygons = true;
                imp.optimizeMeshVertices = true;
                imp.SaveAndReimport();
            }
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            string name = Path.GetFileName(path);
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, name);
        }
    }
}
