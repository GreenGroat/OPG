using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ZeroMinute.Editor
{
    public static class ZeroMinuteProjectBuilder
    {
        private const string SceneFolder = "Assets/ZeroMinute/Scenes";
        private const string MainMenuPath = SceneFolder + "/MainMenu.unity";
        private const string GameScenePath = SceneFolder + "/GameScene.unity";

        [InitializeOnLoadMethod]
        private static void ProcessRebuildRequest()
        {
            EditorApplication.delayCall += () =>
            {
                string projectRoot = Directory.GetParent(Application.dataPath)!.FullName;
                string request = Path.Combine(projectRoot, "ZeroMinute.rebuild");
                if (!File.Exists(request)) return;
                File.Delete(request);
                RebuildScenes();
            };
        }

        [MenuItem("Zero Minute/Rebuild Scenes")]
        public static void RebuildScenes()
        {
            EnsureAssetFolder("Assets/ZeroMinute", "Scenes");

            Scene menuScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            GameObject menu = new GameObject("Main Menu");
            menu.AddComponent<MainMenu>();
            EditorSceneManager.SaveScene(menuScene, MainMenuPath);

            Scene gameScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            GameObject bootstrap = new GameObject("Zero Minute Bootstrap");
            bootstrap.AddComponent<ZeroMinuteBootstrap>();
            WorldArtLibrary artLibrary = bootstrap.AddComponent<WorldArtLibrary>();
            PopulateArtLibrary(artLibrary);
            EditorSceneManager.SaveScene(gameScene, GameScenePath);

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MainMenuPath, true),
                new EditorBuildSettingsScene(GameScenePath, true)
            };

            PlayerSettings.companyName = "Student Prototype Lab";
            PlayerSettings.productName = "Квартал Нулевой Минуты";
            PlayerSettings.bundleVersion = "1.0.0";
            PlayerSettings.defaultScreenWidth = 1600;
            PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;
            EnsureShaderIncluded("Universal Render Pipeline/Lit");
            EnsureShaderIncluded("Universal Render Pipeline/Unlit");

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Zero Minute: сцены и Build Settings обновлены.");
        }

        [MenuItem("Zero Minute/Build Complete Project")]
        public static void BuildAll()
        {
            RebuildScenes();

            string projectRoot = Directory.GetParent(Application.dataPath)!.FullName;
            string buildDirectory = Path.Combine(projectRoot, "Builds", "ZeroMinute");
            Directory.CreateDirectory(buildDirectory);
            string executable = Path.Combine(buildDirectory, "ZeroMinute.exe");

            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = new[] { MainMenuPath, GameScenePath },
                locationPathName = executable,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new System.Exception(
                    $"Zero Minute build failed: {report.summary.result}, errors: {report.summary.totalErrors}");
            }

            Debug.Log($"Zero Minute build succeeded: {executable}, {report.summary.totalSize} bytes");
        }

        private static void EnsureAssetFolder(string parent, string child)
        {
            string path = parent + "/" + child;
            if (!AssetDatabase.IsValidFolder(path))
            {
                AssetDatabase.CreateFolder(parent, child);
            }
        }

        private static void EnsureShaderIncluded(string shaderName)
        {
            Shader shader = Shader.Find(shaderName);
            if (shader == null) return;

            Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset");
            if (assets.Length == 0) return;
            SerializedObject settings = new SerializedObject(assets[0]);
            SerializedProperty shaders = settings.FindProperty("m_AlwaysIncludedShaders");
            if (shaders == null) return;

            for (int i = 0; i < shaders.arraySize; i++)
            {
                if (shaders.GetArrayElementAtIndex(i).objectReferenceValue == shader) return;
            }
            int index = shaders.arraySize;
            shaders.InsertArrayElementAtIndex(index);
            shaders.GetArrayElementAtIndex(index).objectReferenceValue = shader;
            settings.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void PopulateArtLibrary(WorldArtLibrary library)
        {
            EnsureAssetFolder("Assets/ZeroMinute", "GeneratedMaterials");

            const string yf = "Assets/Materials/YughuesFreeArchitecturalMaterials/Textures/";
            library.cobblestoneMaterial = CreateTexturedMaterial(
                "ZM_Cobblestone",
                yf + "T_YFAM_LaqueredPebbles_d.tga",
                yf + "T_YFAM_LaqueredPebbles_n.tga",
                new Color(0.55f, 0.58f, 0.62f),
                new Vector2(10f, 10f));
            library.roadMaterial = CreateTexturedMaterial(
                "ZM_RoadTiles",
                yf + "T_YFAM_TilesWorn_d.tga",
                yf + "T_YFAM_TilesWorn_n.tga",
                new Color(0.5f, 0.52f, 0.56f),
                new Vector2(8f, 8f));
            library.roofMaterial = CreateTexturedMaterial(
                "ZM_RoofTiles",
                yf + "T_YFAM_RoofTiles_d.tga",
                yf + "T_YFAM_RoofTiles_n.tga",
                Color.white,
                new Vector2(4f, 4f));
            library.terminalBodyMaterial = CreateTexturedMaterial(
                "ZM_TerminalMetal",
                "Assets/TextMesh Pro/Examples & Extras/Textures/Brushed Metal 3.jpg",
                null,
                new Color(0.42f, 0.48f, 0.52f),
                new Vector2(2f, 5f),
                metallic: 0.72f,
                smoothness: 0.58f);
            library.terminalScreenMaterial = CreateTexturedMaterial(
                "ZM_TerminalScreen",
                "Assets/Materials/Decimate/Grid Master/Textures/GM-Pattern-04.png",
                null,
                new Color(0.12f, 0.8f, 0.92f),
                new Vector2(2f, 2f),
                emission: new Color(0.06f, 0.75f, 1f) * 4f,
                smoothness: 0.4f);
            library.presentBarrierMaterial = CreateTexturedMaterial(
                "ZM_PresentBarrier",
                "Assets/Materials/Decimate/Grid Master/Textures/GM-Pattern-04.png",
                null,
                new Color(0.74f, 0.78f, 0.84f),
                new Vector2(5f, 3f),
                emission: new Color(0.42f, 0.48f, 0.58f) * 2.4f,
                metallic: 0.18f,
                smoothness: 0.48f);
            library.echoBarrierMaterial = CreateTexturedMaterial(
                "ZM_EchoBarrier",
                "Assets/Materials/Decimate/Grid Master/Textures/GM-Pattern-04.png",
                null,
                new Color(0.08f, 0.72f, 0.94f),
                new Vector2(5f, 3f),
                emission: new Color(0.02f, 0.65f, 1f) * 4.2f,
                metallic: 0.22f,
                smoothness: 0.55f);
            library.districtGateMaterial = CreateTexturedMaterial(
                "ZM_DistrictGate",
                "Assets/Materials/Decimate/Grid Master/Textures/GM-Pattern-04.png",
                null,
                new Color(0.54f, 0.68f, 0.72f),
                new Vector2(3f, 5f),
                emission: new Color(0.08f, 0.5f, 0.62f) * 3.2f,
                metallic: 0.45f,
                smoothness: 0.5f);
            library.towerGateMaterial = CreateTexturedMaterial(
                "ZM_TowerGate",
                "Assets/Materials/Decimate/Grid Master/Textures/GM-Pattern-04.png",
                null,
                new Color(0.2f, 0.8f, 0.92f),
                new Vector2(2f, 4f),
                emission: new Color(0.04f, 0.7f, 1f) * 4.5f,
                metallic: 0.5f,
                smoothness: 0.58f);
            library.checkpointMaterial = CreateTexturedMaterial(
                "ZM_Checkpoint",
                "Assets/Materials/Decimate/Grid Master/Textures/GM-Pattern-04.png",
                null,
                new Color(0.95f, 0.6f, 0.12f),
                new Vector2(2f, 1f),
                emission: new Color(1f, 0.38f, 0.04f) * 3.8f,
                metallic: 0.32f,
                smoothness: 0.45f);
            library.enemyBodyMaterial = CreateTexturedMaterial(
                "ZM_EnemyBody",
                yf + "T_YFAM_RubberDots_d.tga",
                yf + "T_YFAM_RubberDots_n.tga",
                new Color(0.42f, 0.035f, 0.07f),
                new Vector2(3f, 6f),
                emission: new Color(0.32f, 0.01f, 0.025f) * 1.5f,
                metallic: 0.28f,
                smoothness: 0.38f);
            library.playerBodyMaterial = CreateTexturedMaterial(
                "ZM_PlayerBody",
                yf + "T_YFAM_RubberDots_d.tga",
                yf + "T_YFAM_RubberDots_n.tga",
                new Color(0.08f, 0.62f, 0.46f),
                new Vector2(3f, 6f),
                emission: new Color(0.02f, 0.4f, 0.25f) * 1.4f,
                metallic: 0.2f,
                smoothness: 0.35f);
            library.medkitMaterial = CreateTexturedMaterial(
                "ZM_Medkit",
                "Assets/Materials/Decimate/Grid Master/Textures/GM-Pattern-04.png",
                null,
                new Color(0.18f, 0.95f, 0.45f),
                new Vector2(1f, 1f),
                emission: new Color(0.05f, 0.85f, 0.3f) * 4f,
                metallic: 0.18f,
                smoothness: 0.5f);
            library.clockMarkerMaterial = CreateTexturedMaterial(
                "ZM_ClockMarker",
                "Assets/Materials/Decimate/Grid Master/Textures/GM-Pattern-04.png",
                null,
                new Color(0.12f, 0.8f, 0.95f),
                new Vector2(1f, 3f),
                emission: new Color(0.03f, 0.7f, 1f) * 4f,
                metallic: 0.25f,
                smoothness: 0.48f);

            Material brickGray = CreateTexturedMaterial(
                "ZM_BricksGray", yf + "T_YFAM_BricksGray_d.tga", yf + "T_YFAM_BricksGray_n.tga",
                new Color(0.72f, 0.76f, 0.82f), new Vector2(3f, 5f));
            Material brickRed = CreateTexturedMaterial(
                "ZM_BricksRed", yf + "T_YFAM_BricksRedRough_d.tga", yf + "T_YFAM_BricksRedRough_n.tga",
                new Color(0.72f, 0.62f, 0.58f), new Vector2(3f, 5f));
            Material brickWeathered = CreateTexturedMaterial(
                "ZM_BricksWeathered", yf + "T_YFAM_BricksWeathered_d.tga", yf + "T_YFAM_BricksWeathered_n.tga",
                new Color(0.68f, 0.7f, 0.72f), new Vector2(4f, 6f));
            Material plaster = CreateTexturedMaterial(
                "ZM_Plaster", yf + "T_YFAM_PlasterBoard_d.tga", yf + "T_YFAM_PlasterBoard_n.tga",
                new Color(0.68f, 0.75f, 0.82f), new Vector2(4f, 5f));
            Material gabion = CreateTexturedMaterial(
                "ZM_Gabion", yf + "T_YFAM_GabionWall_d.tga", yf + "T_YFAM_GabionWall_n.tga",
                new Color(0.62f, 0.66f, 0.7f), new Vector2(3f, 4f));
            Material plywood = CreateTexturedMaterial(
                "ZM_Plywood", yf + "T_YFAM_Plywood_d.tga", yf + "T_YFAM_Plywood_n.tga",
                new Color(0.72f, 0.63f, 0.5f), new Vector2(3f, 4f));
            Material rubber = CreateTexturedMaterial(
                "ZM_IndustrialRubber", yf + "T_YFAM_RubberDots_d.tga", yf + "T_YFAM_RubberDots_n.tga",
                new Color(0.34f, 0.38f, 0.42f), new Vector2(4f, 6f), metallic: 0.18f);

            library.hubMaterials = new[] { brickGray, plaster, gabion };
            library.marketMaterials = new[] { brickRed, plywood, brickWeathered };
            library.archiveMaterials = new[] { plaster, brickGray, gabion };
            library.foundryMaterials = new[] { brickWeathered, rubber, brickRed };
            library.towerMaterials = new[] { brickGray, gabion, plaster };

            const string windowTexture = "Assets/Materials/window.png";
            library.highRiseMaterials = new[]
            {
                CreateTexturedMaterial(
                    "ZM_HighRiseBlue", windowTexture, null, new Color(0.5f, 0.65f, 0.82f),
                    new Vector2(5f, 12f), emission: new Color(0.08f, 0.25f, 0.5f) * 2.2f,
                    metallic: 0.15f, smoothness: 0.48f),
                CreateTexturedMaterial(
                    "ZM_HighRiseWarm", windowTexture, null, new Color(0.74f, 0.63f, 0.48f),
                    new Vector2(6f, 14f), emission: new Color(0.55f, 0.24f, 0.06f) * 1.7f,
                    metallic: 0.12f, smoothness: 0.44f),
                CreateTexturedMaterial(
                    "ZM_HighRiseDark", windowTexture, null, new Color(0.32f, 0.4f, 0.5f),
                    new Vector2(4f, 10f), emission: new Color(0.04f, 0.18f, 0.32f) * 1.8f,
                    metallic: 0.2f, smoothness: 0.5f)
            };

            const string prefabRoot = "Assets/Materials/Decimate/Grid Master/URP/Prefabs/";
            library.hubProps = LoadPrefabs(
                prefabRoot + "GM-Ring.prefab",
                prefabRoot + "GM-Obelisk.prefab",
                prefabRoot + "GM-Plinth.prefab",
                prefabRoot + "GM-Pyramid.prefab");
            library.marketProps = LoadPrefabs(
                "Assets/Prefabs/Home.prefab",
                "Assets/Tree.prefab",
                prefabRoot + "GM-Arch.prefab",
                prefabRoot + "GM-Stairs.prefab",
                prefabRoot + "GM-Steps.prefab");
            library.archiveProps = LoadPrefabs(
                prefabRoot + "GM-Grid.prefab",
                prefabRoot + "GM-Support.prefab",
                prefabRoot + "GM-Arch.prefab",
                prefabRoot + "GM-Corner.prefab",
                prefabRoot + "GM-Stud.prefab");
            library.foundryProps = LoadPrefabs(
                prefabRoot + "GM-Gear.prefab",
                prefabRoot + "GM-Beam.prefab",
                prefabRoot + "GM-Barrier.prefab",
                prefabRoot + "GM-Link.prefab",
                prefabRoot + "GM-Hex.prefab");
            library.towerProps = LoadPrefabs(
                prefabRoot + "GM-Obelisk.prefab",
                prefabRoot + "GM-Wing.prefab",
                prefabRoot + "GM-Pyramid.prefab",
                prefabRoot + "GM-Ramp.prefab",
                prefabRoot + "GM-Arch.prefab");

            const string coins = "Assets/Materials/PolyKebap/Stylized Coin Pack/Prefabs/Gold Coins/";
            library.shardPrefabs = LoadPrefabs(
                coins + "Coin_Gold_Gear.prefab",
                coins + "Coin_Gold_Crown.prefab",
                coins + "Coin_Gold_Lightning.prefab",
                coins + "Coin_Gold_Star.prefab",
                coins + "Coin_Gold_Gem.prefab");
        }

        private static Material[] LoadMaterials(params int[] numbers)
        {
            Material[] result = new Material[numbers.Length];
            for (int i = 0; i < numbers.Length; i++)
            {
                string path =
                    $"Assets/Materials/Decimate/Grid Master/URP/Materials/GM-Grid-{numbers[i]:00}-URP.mat";
                result[i] = AssetDatabase.LoadAssetAtPath<Material>(path);
            }
            return result;
        }

        private static GameObject[] LoadPrefabs(params string[] paths)
        {
            GameObject[] result = new GameObject[paths.Length];
            for (int i = 0; i < paths.Length; i++)
            {
                result[i] = AssetDatabase.LoadAssetAtPath<GameObject>(paths[i]);
            }
            return result;
        }

        private static Material CreateTexturedMaterial(
            string name,
            string albedoPath,
            string normalPath,
            Color tint,
            Vector2 tiling,
            Color? emission = null,
            float metallic = 0.05f,
            float smoothness = 0.3f)
        {
            string assetPath = $"Assets/ZeroMinute/GeneratedMaterials/{name}.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            Shader shader = Shader.Find("Universal Render Pipeline/Lit")
                            ?? Shader.Find("Universal Render Pipeline/Unlit");

            if (material == null)
            {
                material = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(material, assetPath);
            }
            else if (material.shader != shader)
            {
                material.shader = shader;
            }

            Texture2D albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(albedoPath);
            Texture2D normal = string.IsNullOrEmpty(normalPath)
                ? null
                : AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);

            material.SetTexture("_BaseMap", albedo);
            material.SetTextureScale("_BaseMap", tiling);
            material.SetColor("_BaseColor", tint);
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Smoothness", smoothness);

            if (normal != null)
            {
                material.SetTexture("_BumpMap", normal);
                material.EnableKeyword("_NORMALMAP");
            }

            if (emission.HasValue)
            {
                material.SetTexture("_EmissionMap", albedo);
                material.SetTextureScale("_EmissionMap", tiling);
                material.SetColor("_EmissionColor", emission.Value);
                material.EnableKeyword("_EMISSION");
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            else
            {
                material.DisableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", Color.black);
            }

            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
