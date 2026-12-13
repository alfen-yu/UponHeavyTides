using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UponHeavyTides.Level0;
using UponHeavyTides.Level1;
using UponHeavyTides.Player;

namespace UponHeavyTides.Editor
{
    public static class Level2SceneBuilder
    {
        [MenuItem("Tools/Upon Heavy Tides/Build Level 2 Coral Reef")]
        public static void BuildLevel2Scene()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Level1.unity", OpenSceneMode.Single);

            GameObject playerTemplate = GameObject.FindGameObjectWithTag("Player");
            if (playerTemplate == null)
            {
                var pm = Object.FindFirstObjectByType<PlayerMovement>();
                if (pm != null) playerTemplate = pm.gameObject;
            }
            GameObject camTemplate = Camera.main != null ? Camera.main.gameObject : null;

            GameObject playerClone = playerTemplate != null ? Object.Instantiate(playerTemplate) : null;
            GameObject camClone = camTemplate != null ? Object.Instantiate(camTemplate) : null;

            Scene level1 = SceneManager.GetActiveScene();
            Scene level2 = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(level2);

            if (playerClone != null) { SceneManager.MoveGameObjectToScene(playerClone, level2); playerClone.name = "Player"; StripForeignComponents(playerClone); }
            if (camClone != null) { SceneManager.MoveGameObjectToScene(camClone, level2); camClone.name = "Main Camera"; StripForeignComponents(camClone); }

            EditorSceneManager.CloseScene(level1, true);

            SetupAtmosphereAndLighting(camClone);

            GameObject envRoot = new GameObject("CoralReef_Environment");
            CreateFloorAndPurpleCliffs(envRoot.transform);
            CreateLightShafts(envRoot.transform);
            CreateRedCliffTerraces(envRoot.transform);
            CreateBrownCenterpiece(envRoot.transform);
            CreateYellowFloorFlora(envRoot.transform);

            if (playerClone != null)
            {
                var cc = playerClone.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
                playerClone.transform.position = new Vector3(0f, 1.05f, -19f);
                playerClone.transform.rotation = Quaternion.identity;
                if (cc != null) cc.enabled = true;
            }

            if (camClone != null && playerClone != null)
            {
                camClone.transform.position = new Vector3(0f, 2.8f, -24.5f);
                camClone.transform.LookAt(new Vector3(0f, 3.2f, 8f));
                var ct = camClone.GetComponent<CameraTracker>();
                if (ct != null)
                {
                    SerializedObject ctSo = new SerializedObject(ct);
                    var targetProp = ctSo.FindProperty("target");
                    if (targetProp != null) targetProp.objectReferenceValue = playerClone.transform;
                    ctSo.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            EditorSceneManager.SaveScene(level2, "Assets/Scenes/Level2.unity");
            AddSceneToBuildSettings("Assets/Scenes/Level2.unity");
            AssetDatabase.SaveAssets();
            Debug.Log("Level 2 Coral Reef environment built and saved to Assets/Scenes/Level2.unity");
        }

        private static void StripForeignComponents(GameObject root)
        {
            if (root == null) return;
            foreach (var c in root.GetComponentsInChildren<Level1Controller>(true)) Object.DestroyImmediate(c);
            foreach (var c in root.GetComponentsInChildren<Level1ObjectiveTrigger>(true)) Object.DestroyImmediate(c);
            foreach (var c in root.GetComponentsInChildren<Level0Controller>(true)) Object.DestroyImmediate(c);
            foreach (var c in root.GetComponentsInChildren<Level0StoryFlow>(true)) Object.DestroyImmediate(c);
            foreach (var c in root.GetComponentsInChildren<DialogueTrigger>(true)) Object.DestroyImmediate(c);
            foreach (var c in root.GetComponentsInChildren<ObjectiveTrigger>(true)) Object.DestroyImmediate(c);
            foreach (var c in root.GetComponentsInChildren<ClueDiscoveryTrigger>(true)) Object.DestroyImmediate(c);
        }

        private static void SetupAtmosphereAndLighting(GameObject camClone)
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.02f, 0.16f, 0.25f, 1f);
            RenderSettings.fogDensity = 0.015f;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.07f, 0.22f, 0.34f, 1f);

            if (camClone != null)
            {
                var cam = camClone.GetComponent<Camera>();
                if (cam != null)
                {
                    cam.clearFlags = CameraClearFlags.SolidColor;
                    cam.backgroundColor = new Color(0.015f, 0.13f, 0.22f, 1f);
                }
            }

            GameObject sunObj = new GameObject("CanyonSunLight");
            var sun = sunObj.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(0.45f, 0.88f, 1f);
            sun.intensity = 1.35f;
            sunObj.transform.rotation = Quaternion.Euler(65f, 0f, 0f);

            AddPointLight("Light_BackMistTop", new Vector3(0f, 15f, 22f), new Color(0.32f, 0.95f, 1f), 42f, 36f);
            AddPointLight("Light_CenterCanopy", new Vector3(0f, 5.5f, 11f), new Color(0.45f, 0.85f, 1f), 18f, 18f);
            AddPointLight("Light_CenterBlossom", new Vector3(0f, 5.0f, 11f), new Color(1f, 0.45f, 0.72f), 8f, 12f);

            AddPointLight("Light_LeftCliff_1", new Vector3(-14f, 5f, -4f), new Color(0.2f, 0.55f, 1f), 18f, 18f);
            AddPointLight("Light_LeftCliff_2", new Vector3(-15f, 6f, 8f), new Color(0.45f, 0.25f, 1f), 18f, 18f);
            AddPointLight("Light_RightCliff_1", new Vector3(14f, 5f, -4f), new Color(0.2f, 0.55f, 1f), 18f, 18f);
            AddPointLight("Light_RightCliff_2", new Vector3(15f, 6f, 8f), new Color(0.45f, 0.25f, 1f), 18f, 18f);

            AddPointLight("Light_FloorGlow_L", new Vector3(-4.5f, 1.4f, -8f), new Color(0.35f, 0.92f, 1f), 8f, 12f);
            AddPointLight("Light_FloorGlow_R", new Vector3(4.5f, 1.4f, -8f), new Color(0.65f, 0.45f, 1f), 8f, 12f);
            AddPointLight("Light_FloorGlow_Mid", new Vector3(0f, 1.5f, 0f), new Color(0.45f, 0.9f, 1f), 9f, 14f);
        }

        private static void AddPointLight(string name, Vector3 pos, Color col, float intensity, float range)
        {
            GameObject obj = new GameObject(name);
            obj.transform.position = pos;
            var l = obj.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = col;
            l.intensity = intensity;
            l.range = range;
        }

        private static void CreateFloorAndPurpleCliffs(Transform parent)
        {
            GameObject purpleRoot = new GameObject("PurpleZone_ToweringCliffs");
            purpleRoot.transform.SetParent(parent, false);

            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            Material floorMat = new Material(urpLit);
            Texture2D floorTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/UnderwaterAssets/Unity/Barnacles_BaseMap.png");
            Texture2D floorNorm = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/UnderwaterAssets/Unity/Barnacles_Normal.png");
            if (floorTex != null)
            {
                floorMat.SetTexture("_BaseMap", floorTex);
                floorMat.SetTextureScale("_BaseMap", new Vector2(14f, 14f));
            }
            if (floorNorm != null)
            {
                floorMat.SetTexture("_BumpMap", floorNorm);
                floorMat.SetTextureScale("_BumpMap", new Vector2(14f, 14f));
            }
            floorMat.SetColor("_BaseColor", new Color(0.12f, 0.34f, 0.44f));
            floorMat.SetFloat("_Smoothness", 0.15f);

            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "YellowZone_SeabedFloor";
            floor.transform.SetParent(parent, false);
            floor.transform.position = new Vector3(0f, -0.5f, 0f);
            floor.transform.localScale = new Vector3(70f, 1f, 75f);
            floor.GetComponent<Renderer>().sharedMaterial = floorMat;

            List<GameObject> rockPrefabs = LoadSingleRockPrefabs();
            Random.InitState(42);

            for (int row = 0; row < 26; row++)
            {
                float z = -26f + row * 2.2f;
                foreach (float side in new[] { -1f, 1f })
                {
                    for (int tier = 0; tier < 3; tier++)
                    {
                        float x = side * (22.5f + tier * 2.2f + Random.Range(-0.6f, 0.6f));
                        float y = tier * 4.8f;
                        GameObject rock = InstantiateRock(rockPrefabs, row + tier, purpleRoot.transform, $"CliffSide_{row}_{side}_{tier}");
                        rock.transform.position = new Vector3(x, y, z);
                        rock.transform.rotation = Quaternion.Euler(Random.Range(-10f, 10f), Random.Range(0f, 360f), Random.Range(-10f, 10f));
                        NormalizeToMaxSize(rock, Random.Range(7.5f, 11.5f));
                        if (tier == 0) SnapBottomToY(rock, -0.2f);
                    }
                }
            }

            for (int col = 0; col < 18; col++)
            {
                float x = -22f + col * 2.6f;
                for (int tier = 0; tier < 3; tier++)
                {
                    float y = tier * 5.0f;
                    float z = 25f + tier * 1.5f + Random.Range(-0.6f, 0.6f);
                    GameObject rock = InstantiateRock(rockPrefabs, col + tier * 2, purpleRoot.transform, $"CliffBack_{col}_{tier}");
                    rock.transform.position = new Vector3(x, y, z);
                    rock.transform.rotation = Quaternion.Euler(Random.Range(-10f, 10f), Random.Range(0f, 360f), Random.Range(-10f, 10f));
                    NormalizeToMaxSize(rock, Random.Range(8f, 12f));
                    if (tier == 0) SnapBottomToY(rock, -0.2f);
                }
            }

            GameObject kelpSilhouettes = LoadPrefab("Assets/Jonathan Foust/Prefabs/Mugwort.prefab");
            Material silhouetteMat = new Material(urpLit);
            silhouetteMat.SetColor("_BaseColor", new Color(0.05f, 0.16f, 0.25f));
            silhouetteMat.SetFloat("_Smoothness", 0.05f);

            for (int i = 0; i < 36; i++)
            {
                if (kelpSilhouettes == null) continue;
                GameObject sil = (GameObject)PrefabUtility.InstantiatePrefab(kelpSilhouettes);
                sil.name = $"PurpleCliffSilhouette_{i}";
                sil.transform.SetParent(purpleRoot.transform, false);
                sil.transform.position = new Vector3(Random.Range(-18f, 18f), 0f, Random.Range(21f, 24.5f));
                sil.transform.rotation = Quaternion.Euler(Random.Range(-8f, 8f), Random.Range(0f, 360f), Random.Range(-10f, 10f));
                NormalizeToMaxSize(sil, Random.Range(9f, 13f));
                SnapBottomToY(sil, 0f);
                RemoveAllColliders(sil);
                ApplyMaterial(sil, silhouetteMat);
            }
        }

        private static void CreateLightShafts(Transform parent)
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            Material shaftMat = new Material(urpLit);
            shaftMat.SetColor("_BaseColor", new Color(0.3f, 0.9f, 1f, 0.075f));
            shaftMat.SetFloat("_Surface", 1f);
            shaftMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            shaftMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One);
            shaftMat.SetInt("_ZWrite", 0);
            shaftMat.renderQueue = 3000;
            shaftMat.SetColor("_EmissionColor", new Color(0.28f, 0.88f, 1f) * 0.65f);
            shaftMat.EnableKeyword("_EMISSION");

            Vector3[] positions =
            {
                new Vector3(0f, 14f, 19f),
                new Vector3(-4.5f, 14f, 21f),
                new Vector3(4.5f, 14f, 21f),
                new Vector3(-2.5f, 14f, 15f),
                new Vector3(2.5f, 14f, 15f)
            };
            for (int i = 0; i < positions.Length; i++)
            {
                GameObject shaft = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                shaft.name = $"SunRay_{i}";
                shaft.transform.SetParent(parent, false);
                shaft.transform.position = positions[i];
                shaft.transform.rotation = Quaternion.Euler(5f, 0f, Random.Range(-5f, 5f));
                shaft.transform.localScale = new Vector3(4.2f, 15f, 4.2f);
                Object.DestroyImmediate(shaft.GetComponent<Collider>());
                shaft.GetComponent<Renderer>().sharedMaterial = shaftMat;
            }
        }

        private static void CreateRedCliffTerraces(Transform parent)
        {
            GameObject redRoot = new GameObject("RedZone_CliffCorals");
            redRoot.transform.SetParent(parent, false);

            Material bluePurpleGlow = CreateCoralMaterial("Assets/UnderwaterAssets/Unity/AcroporaBlue_BaseMap.png", "Assets/UnderwaterAssets/Unity/Acropora_Normal.png", new Color(0.25f, 0.55f, 1f), new Color(0.22f, 0.65f, 1f) * 1.4f);
            Material violetGlow = CreateCoralMaterial("Assets/UnderwaterAssets/Unity/VaseTALL_BaseMap.png", "Assets/UnderwaterAssets/Unity/VaseTALL_Normal.png", new Color(0.62f, 0.35f, 1f), new Color(0.55f, 0.25f, 1f) * 1.35f);
            Material cyanGlow = CreateCoralMaterial("Assets/UnderwaterAssets/Unity/BranchCoralWide_BaseMap.png", "Assets/UnderwaterAssets/Unity/BranchCoralWide_Normal.png", new Color(0.2f, 0.92f, 1f), new Color(0.18f, 0.88f, 1f) * 1.45f);
            Material tealBushMat = CreateCoralMaterial("Assets/UnderwaterAssets/Unity/FeatherBush_BaseMap.png", "Assets/UnderwaterAssets/Unity/FeatherBush_Normal.png", new Color(0.15f, 0.85f, 0.78f), new Color(0.1f, 0.6f, 0.65f) * 0.9f);

            GameObject mugwort = LoadPrefab("Assets/Jonathan Foust/Prefabs/Mugwort.prefab");
            GameObject fanLeaf = LoadPrefab("Assets/Jonathan Foust/Prefabs/Fan Leaf.prefab");
            GameObject aresha1 = LoadPrefab("Assets/Jonathan Foust/Prefabs/Day Aresha Bush_1.prefab");
            GameObject aresha2 = LoadPrefab("Assets/Jonathan Foust/Prefabs/Day Aresha Bush_2.prefab");
            GameObject kelpRadial = LoadPrefab("Assets/Jonathan Foust/Prefabs/Fish-Hook Kelp Bush_Radial.prefab");
            GameObject kelpRadial2 = LoadPrefab("Assets/Jonathan Foust/Prefabs/Fish-Hook Kelp Bush_Radial_2.prefab");
            GameObject evergreen = LoadPrefab("Assets/Jonathan Foust/Prefabs/Chinese Evergreen.prefab");

            if (mugwort != null)
            {
                for (int i = 0; i < 64; i++)
                {
                    float side = (i % 2 == 0) ? -1f : 1f;
                    float z = -23f + (i / 2) * 1.55f + Random.Range(-0.35f, 0.35f);
                    float x = side * Random.Range(14.5f, 18.2f);

                    GameObject bioPlant = (GameObject)PrefabUtility.InstantiatePrefab(mugwort);
                    bioPlant.name = $"CliffMugwort_{i}";
                    bioPlant.transform.SetParent(redRoot.transform, false);
                    bioPlant.transform.position = new Vector3(x, 0f, z);
                    bioPlant.transform.rotation = Quaternion.Euler(Random.Range(-7f, 7f), Random.Range(0f, 360f), side * Random.Range(-10f, 4f));
                    NormalizeToMaxSize(bioPlant, Random.Range(10.5f, 12.8f));
                    SnapBottomToY(bioPlant, 0f);
                    RemoveAllColliders(bioPlant);

                    Material chosen = (i % 3 == 0) ? cyanGlow : ((i % 3 == 1) ? bluePurpleGlow : violetGlow);
                    ApplyMaterial(bioPlant, chosen, 0.9f);
                }
            }

            for (int i = 0; i < 26; i++)
            {
                float side = (i % 2 == 0) ? -1f : 1f;
                float z = -19f + (i / 2) * 3.1f;

                GameObject bushPrefab = (i % 3 == 0) ? aresha1 : ((i % 3 == 1) ? kelpRadial2 : aresha2);
                if (bushPrefab != null)
                {
                    GameObject midCone = (GameObject)PrefabUtility.InstantiatePrefab(bushPrefab);
                    midCone.name = $"RedBaseCluster_{i}";
                    midCone.transform.SetParent(redRoot.transform, false);
                    midCone.transform.position = new Vector3(side * Random.Range(11.8f, 14.8f), 0f, z + Random.Range(-0.6f, 0.6f));
                    midCone.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
                    NormalizeToMaxSize(midCone, Random.Range(2.8f, 4.2f));
                    SnapBottomToY(midCone, 0f);
                    RemoveAllColliders(midCone);
                    ApplyMaterial(midCone, violetGlow, 0.6f);
                }

                GameObject lowPrefab = (i % 2 == 0) ? evergreen : kelpRadial;
                if (lowPrefab != null)
                {
                    GameObject lowBush = (GameObject)PrefabUtility.InstantiatePrefab(lowPrefab);
                    lowBush.name = $"RedBaseBush_{i}";
                    lowBush.transform.SetParent(redRoot.transform, false);
                    lowBush.transform.position = new Vector3(side * Random.Range(9.5f, 12.8f), 0f, z + Random.Range(-0.8f, 0.8f));
                    lowBush.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
                    NormalizeToMaxSize(lowBush, Random.Range(2.0f, 3.0f));
                    SnapBottomToY(lowBush, 0f);
                    RemoveAllColliders(lowBush);
                    ApplyMaterial(lowBush, i % 2 == 0 ? cyanGlow : tealBushMat, 0.55f);
                }
            }

            if (fanLeaf != null)
            {
                for (int i = 0; i < 16; i++)
                {
                    float side = (i % 2 == 0) ? -1f : 1f;
                    float z = -16f + (i / 2) * 4.5f;
                    GameObject fan = (GameObject)PrefabUtility.InstantiatePrefab(fanLeaf);
                    fan.name = $"RedSeaFan_{i}";
                    fan.transform.SetParent(redRoot.transform, false);
                    fan.transform.position = new Vector3(side * Random.Range(13.5f, 16.5f), 0f, z);
                    fan.transform.rotation = Quaternion.Euler(Random.Range(-8f, 8f), Random.Range(0f, 360f), 0f);
                    NormalizeToMaxSize(fan, Random.Range(3.2f, 4.4f));
                    SnapBottomToY(fan, 0f);
                    RemoveAllColliders(fan);
                    ApplyMaterial(fan, i % 2 == 0 ? tealBushMat : bluePurpleGlow, 0.6f);
                }
            }
        }

        private static void CreateBrownCenterpiece(Transform parent)
        {
            GameObject brownRoot = new GameObject("BrownZone_Centerpiece");
            brownRoot.transform.SetParent(parent, false);
            brownRoot.transform.position = new Vector3(0f, 0f, 6f);

            Material canopyMat = CreateCoralMaterial("Assets/UnderwaterAssets/Unity/TubeCorals_BaseMap.png", "Assets/UnderwaterAssets/Unity/TubeCorals_Normal.png", new Color(0.28f, 0.72f, 1f), new Color(0.55f, 0.25f, 0.9f) * 0.65f);
            Material blossomMat = CreateCoralMaterial("Assets/UnderwaterAssets/Unity/Flower_BaseMap.png", "Assets/UnderwaterAssets/Unity/Flower_Normal.png", new Color(1f, 0.58f, 0.72f), new Color(0.95f, 0.42f, 0.65f) * 0.5f);

            GameObject rafflesia = LoadPrefab("Assets/Jonathan Foust/Prefabs/Rafflesia.prefab");
            GameObject fanLeaf = LoadPrefab("Assets/Jonathan Foust/Prefabs/Fan Leaf.prefab");
            GameObject flower = LoadPrefab("Assets/Jonathan Foust/Prefabs/Water Lily Flower.prefab");
            GameObject tree = LoadPrefab("Assets/Jonathan Foust/Prefabs/Mugwort.prefab");
            GameObject bush = LoadPrefab("Assets/Jonathan Foust/Prefabs/Day Aresha Bush_1.prefab");

            if (bush != null)
            {
                GameObject trunk = (GameObject)PrefabUtility.InstantiatePrefab(bush);
                trunk.name = "CenterpieceTrunk";
                trunk.transform.SetParent(brownRoot.transform, false);
                trunk.transform.localPosition = Vector3.zero;
                NormalizeToMaxSize(trunk, 2.6f);
                RemoveAllColliders(trunk);
                ApplyMaterial(trunk, canopyMat);
            }

            if (rafflesia != null)
            {
                GameObject cap = (GameObject)PrefabUtility.InstantiatePrefab(rafflesia);
                cap.name = "CenterpieceCanopy";
                cap.transform.SetParent(brownRoot.transform, false);
                cap.transform.localPosition = new Vector3(0f, 2.2f, 0f);
                NormalizeToMaxSize(cap, 7.0f);
                RemoveAllColliders(cap);
                ApplyMaterial(cap, canopyMat);
            }
            else if (fanLeaf != null)
            {
                GameObject cap = (GameObject)PrefabUtility.InstantiatePrefab(fanLeaf);
                cap.name = "CenterpieceCanopy";
                cap.transform.SetParent(brownRoot.transform, false);
                cap.transform.localPosition = new Vector3(0f, 2.2f, 0f);
                NormalizeToMaxSize(cap, 7.0f);
                RemoveAllColliders(cap);
                ApplyMaterial(cap, canopyMat);
            }

            if (tree != null)
            {
                GameObject crown = (GameObject)PrefabUtility.InstantiatePrefab(tree);
                crown.name = "CenterpieceCrown";
                crown.transform.SetParent(brownRoot.transform, false);
                crown.transform.localPosition = new Vector3(0f, 2.5f, 0f);
                NormalizeToMaxSize(crown, 4.2f);
                RemoveAllColliders(crown);
                ApplyMaterial(crown, blossomMat);
            }

            if (flower != null)
            {
                for (int i = 0; i < 10; i++)
                {
                    GameObject fl = (GameObject)PrefabUtility.InstantiatePrefab(flower);
                    fl.name = $"CenterpieceBlossom_{i}";
                    fl.transform.SetParent(brownRoot.transform, false);
                    float ang = i * Mathf.PI * 2f / 10f;
                    fl.transform.localPosition = new Vector3(Mathf.Cos(ang) * 0.9f, 3.8f + (i % 3) * 0.7f, Mathf.Sin(ang) * 0.9f);
                    NormalizeToMaxSize(fl, 0.8f);
                    RemoveAllColliders(fl);
                    ApplyMaterial(fl, blossomMat);
                }
            }
        }

        private static void CreateYellowFloorFlora(Transform parent)
        {
            GameObject yellowRoot = new GameObject("YellowZone_FloorFlora");
            yellowRoot.transform.SetParent(parent, false);

            Material[] floorMats =
            {
                CreateCoralMaterial("Assets/UnderwaterAssets/Unity/Leafplants_BaseColor.png", "Assets/UnderwaterAssets/Unity/Leafplants_Normal.png", new Color(0.28f, 0.92f, 1f), new Color(0.18f, 0.85f, 1f) * 0.75f),
                CreateCoralMaterial("Assets/UnderwaterAssets/Unity/Flower_BaseMap.png", "Assets/UnderwaterAssets/Unity/Flower_Normal.png", new Color(0.68f, 0.45f, 1f), new Color(0.52f, 0.28f, 1f) * 0.75f),
                CreateCoralMaterial("Assets/UnderwaterAssets/Unity/Flower_Seeds_BaseMap.png", "Assets/UnderwaterAssets/Unity/Flower_Seeds_Normal.png", new Color(1f, 0.55f, 0.92f), new Color(0.95f, 0.35f, 0.85f) * 0.75f),
                CreateCoralMaterial("Assets/UnderwaterAssets/Unity/Leafplants_BaseColorALT2.png", "Assets/UnderwaterAssets/Unity/Leafplants_Normal.png", new Color(0.32f, 0.58f, 1f), new Color(0.22f, 0.45f, 1f) * 0.65f)
            };

            string[] floorPrefabPaths =
            {
                "Assets/Jonathan Foust/Prefabs/Dogram Plant.prefab",
                "Assets/Jonathan Foust/Prefabs/Fish-Hook Kelp_1.prefab",
                "Assets/Jonathan Foust/Prefabs/Fish-Hook Kelp_2.prefab",
                "Assets/Jonathan Foust/Prefabs/Fish-Hook Kelp_3.prefab",
                "Assets/Jonathan Foust/Prefabs/Day Aresha Bush_3.prefab",
                "Assets/Jonathan Foust/Prefabs/Day Aresha Bush_4.prefab",
                "Assets/Jonathan Foust/Prefabs/Water Lily Flower.prefab"
            };

            List<GameObject> floorPrefabs = new List<GameObject>();
            foreach (string p in floorPrefabPaths)
            {
                var loaded = LoadPrefab(p);
                if (loaded != null) floorPrefabs.Add(loaded);
            }

            if (floorPrefabs.Count == 0) return;

            Random.InitState(777);
            for (int i = 0; i < 420; i++)
            {
                float x = Random.Range(-10.5f, 10.5f);
                float z = Random.Range(-21f, 13f);
                if (Mathf.Abs(x) < 1.8f && z < -15f) continue;

                GameObject prefab = floorPrefabs[i % floorPrefabs.Count];
                GameObject plant = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                plant.name = $"FloorFlora_{i}";
                plant.transform.SetParent(yellowRoot.transform, false);
                plant.transform.position = new Vector3(x, 0f, z);
                plant.transform.rotation = Quaternion.Euler(Random.Range(-8f, 8f), Random.Range(0f, 360f), Random.Range(-8f, 8f));
                RemoveAllColliders(plant);

                float targetHeight = Random.Range(0.45f, 0.98f);
                CapHeightAtMaxOneMeter(plant, targetHeight);
                SnapBottomToY(plant, 0f);
                ApplyMaterial(plant, floorMats[i % floorMats.Length]);
            }
        }

        private static Material CreateCoralMaterial(string basePath, string normalPath, Color baseColor, Color emissionColor)
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            Material mat = new Material(urpLit);
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(basePath);
            Texture2D norm = AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);
            if (tex != null) mat.SetTexture("_BaseMap", tex);
            if (norm != null) mat.SetTexture("_BumpMap", norm);
            mat.SetColor("_BaseColor", baseColor);
            mat.SetColor("_EmissionColor", emissionColor);
            mat.EnableKeyword("_EMISSION");
            mat.SetFloat("_Smoothness", 0.25f);
            return mat;
        }

        private static GameObject LoadPrefab(string path)
        {
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        private static List<GameObject> LoadSingleRockPrefabs()
        {
            string[] rockGuids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Rocks and Boulders 2" });
            List<GameObject> list = new List<GameObject>();
            foreach (string g in rockGuids)
            {
                var p = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(g));
                if (p != null && !p.name.ToLowerInvariant().Contains("grup")) list.Add(p);
            }
            return list;
        }

        private static GameObject InstantiateRock(List<GameObject> prefabs, int index, Transform parent, string name)
        {
            GameObject rock = prefabs.Count > 0
                ? (GameObject)PrefabUtility.InstantiatePrefab(prefabs[index % prefabs.Count])
                : GameObject.CreatePrimitive(PrimitiveType.Cube);
            rock.name = name;
            rock.transform.SetParent(parent, false);
            if (rock.GetComponent<Collider>() == null) rock.AddComponent<BoxCollider>();
            return rock;
        }

        private static void NormalizeToMaxSize(GameObject go, float targetMaxDim)
        {
            var renderers = go.GetComponentsInChildren<Renderer>(true);
            if (renderers == null || renderers.Length == 0) return;
            Bounds total = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) total.Encapsulate(renderers[i].bounds);
            float maxDim = Mathf.Max(total.size.x, Mathf.Max(total.size.y, total.size.z));
            if (maxDim > 0.01f)
            {
                go.transform.localScale *= (targetMaxDim / maxDim);
            }
        }

        private static void CapHeightAtMaxOneMeter(GameObject go, float desiredHeight)
        {
            float clamped = Mathf.Clamp(desiredHeight, 0.25f, 1.0f);
            var renderers = go.GetComponentsInChildren<Renderer>(true);
            if (renderers == null || renderers.Length == 0) return;
            Bounds total = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) total.Encapsulate(renderers[i].bounds);
            if (total.size.y > 0.01f)
            {
                go.transform.localScale *= (clamped / total.size.y);
            }
        }

        private static void RemoveAllColliders(GameObject go)
        {
            foreach (var c in go.GetComponentsInChildren<Collider>(true))
            {
                Object.DestroyImmediate(c);
            }
        }

        private static void SnapBottomToY(GameObject go, float targetY)
        {
            var renderers = go.GetComponentsInChildren<Renderer>(true);
            if (renderers == null || renderers.Length == 0) return;
            Bounds total = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) total.Encapsulate(renderers[i].bounds);
            float deltaY = targetY - total.min.y;
            go.transform.position += new Vector3(0f, deltaY, 0f);
        }

        private static void ApplyMaterial(GameObject go, Material tintTemplate, float emissionStrength = 0.45f)
        {
            if (tintTemplate == null) return;
            Color tintColor = tintTemplate.HasProperty("_BaseColor") ? tintTemplate.GetColor("_BaseColor") : Color.white;
            Color emitColor = tintTemplate.HasProperty("_EmissionColor") ? tintTemplate.GetColor("_EmissionColor") * emissionStrength : Color.black;

            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                Material orig = r.sharedMaterial;
                if (orig == null)
                {
                    r.sharedMaterial = tintTemplate;
                    continue;
                }
                Material tinted = new Material(orig);
                if (tinted.HasProperty("_BaseColor"))
                {
                    Color origCol = tinted.GetColor("_BaseColor");
                    tinted.SetColor("_BaseColor", Color.Lerp(origCol, tintColor, 0.72f));
                }
                else if (tinted.HasProperty("_Color"))
                {
                    tinted.color = Color.Lerp(tinted.color, tintColor, 0.72f);
                }
                if (tinted.HasProperty("_EmissionColor"))
                {
                    Texture baseTex = tinted.HasProperty("_BaseMap") ? tinted.GetTexture("_BaseMap") : null;
                    if (baseTex != null && tinted.HasProperty("_EmissionMap"))
                    {
                        tinted.SetTexture("_EmissionMap", baseTex);
                    }
                    tinted.SetColor("_EmissionColor", emitColor);
                    tinted.EnableKeyword("_EMISSION");
                }
                r.sharedMaterial = tinted;
            }
        }

        private static void AddSceneToBuildSettings(string scenePath)
        {
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!list.Exists(s => s.path == scenePath))
            {
                list.Add(new EditorBuildSettingsScene(scenePath, true));
                EditorBuildSettings.scenes = list.ToArray();
            }
        }
    }
}
