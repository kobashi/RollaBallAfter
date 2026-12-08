using System.Collections.Generic;
using System.IO;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using MarbleGimmicks;
using RollaBallAfter.CameraSystem;
using RollaBallAfter.Lighting;
using RollaBallAfter.VFX;

namespace RollaBallAfter.Editor
{
    /// <summary>
    /// GP12・GP13 用の Prefab（Cinemachineカメラリグ、隠し階段、振り子、
    /// MovingHead照明＆グループ）と動作確認用サンプルシーンを一括生成するエディタビルダ。
    /// </summary>
    public static class GP12_13ShowcaseBuilder
    {
        private const string PrefabCameraDir = "Assets/Prefabs/Camera";
        private const string PrefabGimmicksDir = "Assets/Prefabs/Gimmicks";
        private const string PrefabLightingDir = "Assets/Prefabs/Lighting";
        private const string PrefabVfxDir = "Assets/Prefabs/VFX";
        private const string MaterialsDir = "Assets/Materials/GP12_13";
        private const string MeshesDir = "Assets/Meshes";
        private const string ShowcaseScenePath = "Assets/Scenes/GP12_13_StageShowcase.unity";

        [MenuItem("Tools/RollaBallAfter/Build GP12-13 Prefabs & Showcase Scene")]
        public static void BuildAll()
        {
            EnsureFolders();

            Mesh coneMesh = CreateOrLoadGodRayConeMesh();
            Material godRayMat = CreateOrLoadMaterial(
                $"{MaterialsDir}/GodRayBeam.mat",
                "RollaBall/VolumetricGodRay",
                new Color(0.3f, 0.85f, 1.0f, 0.85f)
            );
            Material skyboxMat = CreateOrLoadMaterial(
                $"{MaterialsDir}/RaymarchingInfiniteSpace.mat",
                "RollaBall/RaymarchingInfiniteSpace",
                Color.white
            );
            Material bodyMat = CreateOrLoadURPLitMaterial($"{MaterialsDir}/FixtureBody.mat", new Color(0.12f, 0.13f, 0.16f), 0.7f, 0.6f);
            Material lensMat = CreateOrLoadURPLitMaterial($"{MaterialsDir}/FixtureLens.mat", new Color(0.2f, 0.85f, 1.0f), 0.1f, 0.9f, true);
            Material stairMat = CreateOrLoadURPLitMaterial($"{MaterialsDir}/HiddenStairStep.mat", new Color(0.2f, 0.7f, 0.95f), 0.2f, 0.5f);
            Material pendulumArmMat = CreateOrLoadURPLitMaterial($"{MaterialsDir}/PendulumArm.mat", new Color(0.35f, 0.38f, 0.42f), 0.8f, 0.6f);
            Material pendulumBobMat = CreateOrLoadURPLitMaterial($"{MaterialsDir}/PendulumBob.mat", new Color(0.95f, 0.3f, 0.2f), 0.7f, 0.7f);
            Material floorMat = CreateOrLoadURPLitMaterial($"{MaterialsDir}/StageFloor.mat", new Color(0.16f, 0.18f, 0.22f), 0.1f, 0.4f);
            Material wallMat = CreateOrLoadURPLitMaterial($"{MaterialsDir}/ObstacleWall.mat", new Color(0.28f, 0.32f, 0.38f), 0.2f, 0.4f);
            Material caveRockMat = CreateOrLoadURPLitMaterial($"{MaterialsDir}/CaveRock.mat", new Color(0.20f, 0.22f, 0.26f), 0.1f, 0.3f);

            Material jumpThrusterMat = CreateOrLoadMaterial(
                $"{MaterialsDir}/JumpThrusterParticle.mat",
                "RollaBall/JumpThrusterParticle",
                Color.white
            );
            if (jumpThrusterMat.HasProperty("_TintColor")) jumpThrusterMat.SetColor("_TintColor", Color.white);
            if (jumpThrusterMat.HasProperty("_Intensity")) jumpThrusterMat.SetFloat("_Intensity", 2.0f);

            Material landingRippleMat = CreateOrLoadMaterial(
                $"{MaterialsDir}/LandingRippleVFX.mat",
                "RollaBall/LandingRippleVFX",
                new Color(0.3f, 0.9f, 1.0f, 1.0f)
            );

            GameObject camRigPrefab = BuildCinemachineRigPrefab();
            GameObject hiddenStairsPrefab = BuildHiddenStairsPrefab(stairMat);
            GameObject pendulumPrefab = BuildPendulumPrefab(pendulumArmMat, pendulumBobMat);
            GameObject movingHeadPrefab = BuildMovingHeadPrefab(coneMesh, godRayMat, bodyMat, lensMat);
            GameObject movingHeadGroupPrefab = BuildMovingHeadGroupPrefab(movingHeadPrefab);
            GameObject jumpThrusterPrefab = BuildJumpThrusterPrefab(jumpThrusterMat);
            GameObject landingRipplePrefab = BuildLandingRipplePrefab(landingRippleMat, jumpThrusterMat);

            PlayerAudioSynthesizer.PlayerSoundSet playerSounds = PlayerAudioSynthesizer.GeneratePlayerSounds();
            PlayerAudioSynthesizer.ApplyToPlayerSetPrefab(playerSounds);
            ApplyVFXToPlayerSetPrefab(jumpThrusterPrefab, landingRipplePrefab, landingRippleMat);

            BuildShowcaseScene(
                camRigPrefab,
                hiddenStairsPrefab,
                pendulumPrefab,
                movingHeadPrefab,
                movingHeadGroupPrefab,
                skyboxMat,
                floorMat,
                wallMat,
                caveRockMat,
                playerSounds,
                jumpThrusterPrefab,
                landingRipplePrefab,
                landingRippleMat
            );

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[GP12_13ShowcaseBuilder] All GP12-13 prefabs and GP12_13_StageShowcase.unity built successfully.");
        }

        private static void EnsureFolders()
        {
            CreateFolder("Assets", "Prefabs");
            CreateFolder("Assets/Prefabs", "Camera");
            CreateFolder("Assets/Prefabs", "Gimmicks");
            CreateFolder("Assets/Prefabs", "Lighting");
            CreateFolder("Assets/Prefabs", "VFX");
            CreateFolder("Assets", "Materials");
            CreateFolder("Assets/Materials", "GP12_13");
            CreateFolder("Assets", "Meshes");
            CreateFolder("Assets", "Scenes");
        }

        private static void CreateFolder(string parent, string name)
        {
            string full = $"{parent}/{name}";
            if (!AssetDatabase.IsValidFolder(full))
            {
                AssetDatabase.CreateFolder(parent, name);
            }
        }

        private static Mesh CreateOrLoadGodRayConeMesh()
        {
            string path = $"{MeshesDir}/GodRayCone.asset";
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null) return existing;

            const int segments = 32;
            Mesh mesh = new Mesh { name = "GodRayCone" };

            Vector3[] vertices = new Vector3[(segments + 1) * 2];
            Vector3[] normals = new Vector3[(segments + 1) * 2];
            Vector2[] uvs = new Vector2[(segments + 1) * 2];
            int[] triangles = new int[segments * 6];

            for (int i = 0; i <= segments; i++)
            {
                float angle = (float)i / segments * Mathf.PI * 2f;
                float cos = Mathf.Cos(angle);
                float sin = Mathf.Sin(angle);

                Vector3 sideNormal = new Vector3(cos, sin, -0.35f).normalized;

                // Apex ring (z = 0, small radius)
                int apexIdx = i * 2;
                vertices[apexIdx] = new Vector3(cos * 0.12f, sin * 0.12f, 0f);
                normals[apexIdx] = sideNormal;
                uvs[apexIdx] = new Vector2((float)i / segments, 1f);

                // Far ring (z = 1, radius = 1)
                int farIdx = i * 2 + 1;
                vertices[farIdx] = new Vector3(cos, sin, 1f);
                normals[farIdx] = sideNormal;
                uvs[farIdx] = new Vector2((float)i / segments, 0f);

                if (i < segments)
                {
                    int t = i * 6;
                    triangles[t + 0] = apexIdx;
                    triangles[t + 1] = farIdx;
                    triangles[t + 2] = apexIdx + 2;

                    triangles[t + 3] = apexIdx + 2;
                    triangles[t + 4] = farIdx;
                    triangles[t + 5] = farIdx + 2;
                }
            }

            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.uv = uvs;
            mesh.triangles = triangles;
            mesh.RecalculateBounds();

            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        private static Material CreateOrLoadMaterial(string path, string shaderName, Color color)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find(shaderName);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (shader != null && mat.shader != shader)
            {
                mat.shader = shader;
            }
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateOrLoadURPLitMaterial(string path, Color color, float metallic, float smoothness, bool emission = false)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);
            if (emission)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", color * 2f);
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static GameObject BuildCinemachineRigPrefab()
        {
            GameObject root = new GameObject("CinemachineCameraRig");
            CinemachineCameraRig rig = root.AddComponent<CinemachineCameraRig>();

            rig.standardFollowCam = CreateVirtualCam(root.transform, "VCM_1_StandardFollow", rig.standardFollowOffset, true, true);
            rig.topDownCam = CreateVirtualCam(root.transform, "VCM_2_TopDown_Default", rig.topDownOffset, false, true);
            rig.sideViewCam = CreateVirtualCam(root.transform, "VCM_3_SideView", rig.sideViewOffset, true, true);
            rig.closeChaseCam = CreateVirtualCam(root.transform, "VCM_4_WideChase", rig.wideChaseOffset, true, true);
            rig.firstPersonFollowCam = CreateVirtualCam(root.transform, "VCM_5_FirstPersonFollow", rig.firstPersonFollowOffset, true, true);

            rig.ApplyAllSettings();

            string path = $"{PrefabCameraDir}/CinemachineCameraRig.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static CinemachineCamera CreateVirtualCam(Transform parent, string name, Vector3 followOffset, bool useComposer, bool addDeoccluder)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            CinemachineCamera vcam = go.AddComponent<CinemachineCamera>();

            CinemachineFollow follow = go.AddComponent<CinemachineFollow>();
            follow.FollowOffset = followOffset;

            if (useComposer)
            {
                go.AddComponent<CinemachineRotationComposer>();
            }
            else
            {
                go.AddComponent<CinemachineHardLookAt>();
            }

            if (addDeoccluder)
            {
                CinemachineDeoccluder deoccluder = go.AddComponent<CinemachineDeoccluder>();
                deoccluder.IgnoreTag = "Player";
                deoccluder.MinimumDistanceFromTarget = 0.9f;
                deoccluder.AvoidObstacles.Enabled = true;
                deoccluder.AvoidObstacles.CameraRadius = 0.35f;
            }

            return vcam;
        }

        private static GameObject BuildHiddenStairsPrefab(Material stairMat)
        {
            GameObject root = new GameObject("HiddenStairs");
            BoxCollider trigger = root.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 0.5f, -1.2f);
            trigger.size = new Vector3(3.0f, 2.0f, 2.0f);

            HiddenStairs stairs = root.AddComponent<HiddenStairs>();
            stairs.stepMaterial = stairMat;
            stairs.InitializeSteps();

            string path = $"{PrefabGimmicksDir}/HiddenStairs.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject BuildPendulumPrefab(Material armMat, Material bobMat)
        {
            GameObject root = new GameObject("PendulumGimmick");
            PendulumGimmick pendulum = root.AddComponent<PendulumGimmick>();

            // Support Arch Top
            GameObject topBar = GameObject.CreatePrimitive(PrimitiveType.Cube);
            topBar.name = "SupportTopBar";
            topBar.transform.SetParent(root.transform, false);
            topBar.transform.localPosition = new Vector3(0f, 5.5f, 0f);
            topBar.transform.localScale = new Vector3(3.2f, 0.3f, 0.4f);
            topBar.GetComponent<Renderer>().sharedMaterial = armMat;

            // Pivot Arm
            GameObject armPivot = new GameObject("PendulumArm");
            armPivot.transform.SetParent(root.transform, false);
            armPivot.transform.localPosition = new Vector3(0f, 5.3f, 0f);

            Rigidbody rb = armPivot.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
            rb.mass = 20f;

            HingeJoint hinge = armPivot.AddComponent<HingeJoint>();
            hinge.axis = Vector3.forward;

            // Rod
            GameObject rod = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            rod.name = "Rod";
            rod.transform.SetParent(armPivot.transform, false);
            rod.transform.localPosition = new Vector3(0f, -2.0f, 0f);
            rod.transform.localScale = new Vector3(0.18f, 2.0f, 0.18f);
            rod.GetComponent<Renderer>().sharedMaterial = armMat;

            // Bob (Hammer / Sphere)
            GameObject bob = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            bob.name = "Bob";
            bob.transform.SetParent(armPivot.transform, false);
            bob.transform.localPosition = new Vector3(0f, -4.1f, 0f);
            bob.transform.localScale = new Vector3(1.4f, 1.4f, 1.4f);
            bob.GetComponent<Renderer>().sharedMaterial = bobMat;

            pendulum.pivotTransform = armPivot.transform;
            pendulum.armRigidbody = rb;
            pendulum.hingeJointComponent = hinge;

            string path = $"{PrefabGimmicksDir}/PendulumGimmick.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject BuildMovingHeadPrefab(Mesh coneMesh, Material godRayMat, Material bodyMat, Material lensMat)
        {
            GameObject root = new GameObject("MovingHeadLight");
            StageLightFixture fixture = root.AddComponent<StageLightFixture>();

            // Base
            GameObject baseObj = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            baseObj.name = "Base";
            baseObj.transform.SetParent(root.transform, false);
            baseObj.transform.localPosition = new Vector3(0f, 0.15f, 0f);
            baseObj.transform.localScale = new Vector3(0.7f, 0.15f, 0.7f);
            baseObj.GetComponent<Renderer>().sharedMaterial = bodyMat;
            Object.DestroyImmediate(baseObj.GetComponent<Collider>());

            // Yoke (Pan)
            GameObject yoke = new GameObject("YokePan");
            yoke.transform.SetParent(root.transform, false);
            yoke.transform.localPosition = new Vector3(0f, 0.45f, 0f);

            GameObject yokeBar = GameObject.CreatePrimitive(PrimitiveType.Cube);
            yokeBar.name = "YokeFrame";
            yokeBar.transform.SetParent(yoke.transform, false);
            yokeBar.transform.localScale = new Vector3(0.65f, 0.4f, 0.15f);
            yokeBar.GetComponent<Renderer>().sharedMaterial = bodyMat;
            Object.DestroyImmediate(yokeBar.GetComponent<Collider>());

            // Head (Tilt)
            GameObject head = new GameObject("HeadTilt");
            head.transform.SetParent(yoke.transform, false);
            head.transform.localPosition = new Vector3(0f, 0.25f, 0f);

            GameObject headHousing = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            headHousing.name = "HeadHousing";
            headHousing.transform.SetParent(head.transform, false);
            headHousing.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            headHousing.transform.localScale = new Vector3(0.42f, 0.3f, 0.42f);
            headHousing.GetComponent<Renderer>().sharedMaterial = bodyMat;
            Object.DestroyImmediate(headHousing.GetComponent<Collider>());

            // Lens
            GameObject lens = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            lens.name = "Lens";
            lens.transform.SetParent(head.transform, false);
            lens.transform.localPosition = new Vector3(0f, 0f, 0.31f);
            lens.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            lens.transform.localScale = new Vector3(0.32f, 0.02f, 0.32f);
            Renderer lensRend = lens.GetComponent<Renderer>();
            lensRend.sharedMaterial = lensMat;
            Object.DestroyImmediate(lens.GetComponent<Collider>());

            // Spot Light
            GameObject lightObj = new GameObject("SpotLight");
            lightObj.transform.SetParent(head.transform, false);
            lightObj.transform.localPosition = new Vector3(0f, 0f, 0.32f);
            Light spot = lightObj.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.spotAngle = 45f;
            spot.range = 25f;
            spot.intensity = 8f;

            // GodRay Cone
            GameObject godRayObj = new GameObject("GodRayCone");
            godRayObj.transform.SetParent(head.transform, false);
            godRayObj.transform.localPosition = new Vector3(0f, 0f, 0.32f);
            MeshFilter mf = godRayObj.AddComponent<MeshFilter>();
            mf.sharedMesh = coneMesh;
            MeshRenderer mr = godRayObj.AddComponent<MeshRenderer>();
            mr.sharedMaterial = godRayMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;

            fixture.yokePanTransform = yoke.transform;
            fixture.headTiltTransform = head.transform;
            fixture.spotLight = spot;
            fixture.lensRenderer = lensRend;
            fixture.godRayRenderer = mr;
            fixture.UpdateFixture(0f);

            string path = $"{PrefabLightingDir}/MovingHeadLight.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject BuildMovingHeadGroupPrefab(GameObject movingHeadPrefab)
        {
            GameObject root = new GameObject("MovingHeadGroup");
            StageLightGroup group = root.AddComponent<StageLightGroup>();

            for (int i = 0; i < 4; i++)
            {
                GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(movingHeadPrefab, root.transform);
                instance.name = $"MovingHead_{i + 1:00}";
                instance.transform.localPosition = new Vector3((i - 1.5f) * 3.5f, 0f, 0f);
            }

            group.CollectIfNeeded();
            group.ApplyGroupSettings();

            string path = $"{PrefabLightingDir}/MovingHeadGroup.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static void BuildShowcaseScene(
            GameObject camRigPrefab,
            GameObject hiddenStairsPrefab,
            GameObject pendulumPrefab,
            GameObject movingHeadPrefab,
            GameObject movingHeadGroupPrefab,
            Material skyboxMat,
            Material floorMat,
            Material wallMat,
            Material caveRockMat,
            PlayerAudioSynthesizer.PlayerSoundSet playerSounds,
            GameObject jumpThrusterPrefab,
            GameObject landingRipplePrefab,
            Material landingRippleMat)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            RenderSettings.skybox = skyboxMat;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.18f, 0.22f, 0.3f);

            // Directional Light
            GameObject dirLightObj = new GameObject("Directional Light");
            Light dirLight = dirLightObj.AddComponent<Light>();
            dirLight.type = LightType.Directional;
            dirLight.intensity = 0.8f;
            dirLight.color = new Color(0.85f, 0.9f, 1.0f);
            dirLightObj.transform.rotation = Quaternion.Euler(45f, -35f, 0f);

            // Raymarching Space Controller
            GameObject bgCtrlObj = new GameObject("RaymarchingSpaceController");
            RaymarchingSpaceController bgCtrl = bgCtrlObj.AddComponent<RaymarchingSpaceController>();
            bgCtrl.targetMaterial = skyboxMat;
            bgCtrl.ApplySettings();

            // Main Camera with CinemachineBrain
            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            camObj.transform.position = new Vector3(0f, 8f, -10f);
            Camera cam = camObj.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.Skybox;
            camObj.AddComponent<AudioListener>();
            UniversalAdditionalCameraData urpCamData = camObj.AddComponent<UniversalAdditionalCameraData>();
            urpCamData.requiresDepthOption = CameraOverrideOption.On;
            CinemachineBrain brain = camObj.AddComponent<CinemachineBrain>();
            brain.UpdateMethod = CinemachineBrain.UpdateMethods.LateUpdate;
            brain.BlendUpdateMethod = CinemachineBrain.BrainUpdateMethods.LateUpdate;

            // Player
            GameObject playerObj = InstantiatePlayer(new Vector3(0f, 0.5f, -6f), playerSounds, jumpThrusterPrefab, landingRipplePrefab, landingRippleMat);

            // Cinemachine Rig
            GameObject rigObj = (GameObject)PrefabUtility.InstantiatePrefab(camRigPrefab);
            CinemachineCameraRig rig = rigObj.GetComponent<CinemachineCameraRig>();
            rig.playerTarget = playerObj.transform;
            rig.brain = brain;
            rig.ApplyAllSettings();

            // Stage Geometry
            CreateBox("MainGround", new Vector3(0f, -0.5f, 0f), new Vector3(24f, 1f, 20f), floorMat);
            CreateBox("UpperPlatform", new Vector3(0f, 2.3f, 17.5f), new Vector3(12f, 1f, 8f), floorMat);
            // Obstacle Wall (great for testing CinemachineDeoccluder)
            CreateBox("CameraObstacleWall", new Vector3(0f, 1.5f, -2.5f), new Vector3(5f, 3f, 0.6f), wallMat);
            // Roof & Cave structures for testing overhead / enclosure camera occlusion
            BuildCameraOcclusionTestStructures(wallMat, caveRockMat);

            // Hidden Stairs
            GameObject stairsObj = (GameObject)PrefabUtility.InstantiatePrefab(hiddenStairsPrefab);
            stairsObj.transform.position = new Vector3(0f, 0.1f, 7.5f);

            // Pendulum
            GameObject pendulumObj = (GameObject)PrefabUtility.InstantiatePrefab(pendulumPrefab);
            pendulumObj.transform.position = new Vector3(0f, 0f, 2.5f);

            // MovingHead Group (4 lights along the back of the upper platform)
            GameObject groupObj = (GameObject)PrefabUtility.InstantiatePrefab(movingHeadGroupPrefab);
            groupObj.transform.position = new Vector3(0f, 2.8f, 20.5f);
            groupObj.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            StageLightGroup lightGroup = groupObj.GetComponent<StageLightGroup>();
            lightGroup.groupTrackTarget = playerObj.transform;
            lightGroup.ApplyGroupSettings();

            // Standalone MovingHead tracking player
            GameObject soloLight = (GameObject)PrefabUtility.InstantiatePrefab(movingHeadPrefab);
            soloLight.name = "MovingHead_PlayerTracker";
            soloLight.transform.position = new Vector3(-9.5f, 0f, 6.5f);
            StageLightFixture soloFix = soloLight.GetComponent<StageLightFixture>();
            soloFix.movingMode = StageLightFixture.MovingHeadMode.TrackTarget;
            soloFix.trackTarget = playerObj.transform;
            soloFix.baseColor = new Color(1.0f, 0.4f, 0.15f);
            soloFix.UpdateFixture(0f);

            EditorSceneManager.SaveScene(scene, ShowcaseScenePath);
        }

        private static GameObject InstantiatePlayer(
            Vector3 position,
            PlayerAudioSynthesizer.PlayerSoundSet playerSounds,
            GameObject jumpThrusterPrefab,
            GameObject landingRipplePrefab,
            Material landingRippleMat)
        {
            GameObject playerSetPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/PlayerSet.prefab");
            GameObject playerObj = null;
            if (playerSetPrefab != null)
            {
                Transform childPlayer = playerSetPrefab.transform.Find("Player");
                if (childPlayer != null)
                {
                    playerObj = Object.Instantiate(childPlayer.gameObject);
                    playerObj.name = "Player";
                }
            }

            if (playerObj == null)
            {
                playerObj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                playerObj.name = "Player";
                playerObj.tag = "Player";
                Rigidbody rb = playerObj.AddComponent<Rigidbody>();
                rb.mass = 1f;
                playerObj.AddComponent<PlayerController>();
            }

            Rigidbody playerRb = playerObj.GetComponent<Rigidbody>();
            if (playerRb != null)
            {
                playerRb.interpolation = RigidbodyInterpolation.Interpolate;
            }

            PlayerAudioSynthesizer.ConfigurePlayerAudio(playerObj, playerSounds);
            ConfigurePlayerVFX(playerObj, jumpThrusterPrefab, landingRipplePrefab, landingRippleMat);

            playerObj.transform.position = position;
            return playerObj;
        }

        [MenuItem("Tools/RollaBallAfter/Setup Player Jump & Land Audio & VFX")]
        public static void SetupPlayerAudioAndVFXMenu()
        {
            EnsureFolders();
            Material jumpThrusterMat = CreateOrLoadMaterial(
                $"{MaterialsDir}/JumpThrusterParticle.mat",
                "RollaBall/JumpThrusterParticle",
                Color.white
            );
            Material landingRippleMat = CreateOrLoadMaterial(
                $"{MaterialsDir}/LandingRippleVFX.mat",
                "RollaBall/LandingRippleVFX",
                new Color(0.3f, 0.9f, 1.0f, 1.0f)
            );
            GameObject thrusterPrefab = BuildJumpThrusterPrefab(jumpThrusterMat);
            GameObject ripplePrefab = BuildLandingRipplePrefab(landingRippleMat, jumpThrusterMat);

            PlayerAudioSynthesizer.PlayerSoundSet sounds = PlayerAudioSynthesizer.GeneratePlayerSounds();
            PlayerAudioSynthesizer.ApplyToPlayerSetPrefab(sounds);
            ApplyVFXToPlayerSetPrefab(thrusterPrefab, ripplePrefab, landingRippleMat);

            int updated = 0;
            PlayerController[] controllers = Object.FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
            foreach (PlayerController pc in controllers)
            {
                PlayerAudioSynthesizer.ConfigurePlayerAudio(pc.gameObject, sounds);
                ConfigurePlayerVFX(pc.gameObject, thrusterPrefab, ripplePrefab, landingRippleMat);
                EditorUtility.SetDirty(pc);
                updated++;
            }

            if (updated > 0)
            {
                EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[GP12_13ShowcaseBuilder] Configured Audio & VFX on PlayerSet.prefab and {updated} scene PlayerController(s).");
        }

        public static void ApplyVFXToPlayerSetPrefab(GameObject thrusterPrefab, GameObject ripplePrefab, Material rippleMat)
        {
            const string prefabPath = "Assets/Prefabs/PlayerSet.prefab";
            if (!File.Exists(prefabPath)) return;

            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                PlayerController pc = root.GetComponentInChildren<PlayerController>(true);
                if (pc != null)
                {
                    ConfigurePlayerVFX(pc.gameObject, thrusterPrefab, ripplePrefab, rippleMat);
                    PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        public static void ConfigurePlayerVFX(GameObject playerObj, GameObject thrusterPrefab, GameObject ripplePrefab, Material rippleMat)
        {
            if (playerObj == null) return;

            PlayerVFXController vfx = playerObj.GetComponent<PlayerVFXController>();
            if (vfx == null)
            {
                vfx = playerObj.AddComponent<PlayerVFXController>();
            }
            vfx.jumpThrusterPrefab = thrusterPrefab;
            vfx.landingRipplePrefab = ripplePrefab;
            vfx.rippleFallbackMaterial = rippleMat;

            PlayerController pc = playerObj.GetComponent<PlayerController>();
            if (pc != null)
            {
                pc.vfxController = vfx;
            }
        }

        private static GameObject BuildJumpThrusterPrefab(Material particleMat)
        {
            GameObject root = new GameObject("JumpThrusterVFX");
            ParticleSystem ps = root.AddComponent<ParticleSystem>();

            var main = ps.main;
            main.duration = 0.45f;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.85f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(6.5f, 12.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.16f, 0.34f);
            main.gravityModifier = 0.9f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 256;

            var emission = ps.emission;
            emission.enabled = false;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 26f;
            shape.radius = 0.16f;

            var colOverLifetime = ps.colorOverLifetime;
            colOverLifetime.enabled = true;
            Gradient grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.55f, 0.92f, 1f), 0.45f), new GradientColorKey(new Color(0.2f, 0.5f, 1f), 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.85f, 0.55f), new GradientAlphaKey(0f, 1f) }
            );
            colOverLifetime.color = grad;

            var sizeOverLifetime = ps.sizeOverLifetime;
            sizeOverLifetime.enabled = true;
            AnimationCurve sizeCurve = new AnimationCurve(
                new Keyframe(0f, 1f),
                new Keyframe(0.7f, 0.65f),
                new Keyframe(1f, 0.05f)
            );
            sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, sizeCurve);

            var collision = ps.collision;
            collision.enabled = true;
            collision.type = ParticleSystemCollisionType.World;
            collision.mode = ParticleSystemCollisionMode.Collision3D;
            collision.bounce = 0.45f;
            collision.dampen = 0.25f;
            collision.lifetimeLoss = 0.1f;
            collision.radiusScale = 0.5f;
            collision.quality = ParticleSystemCollisionQuality.High;
            collision.enableDynamicColliders = true;

            ParticleSystemRenderer renderer = root.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.velocityScale = 0.08f;
            renderer.lengthScale = 1.6f;
            if (particleMat != null) renderer.sharedMaterial = particleMat;

            string path = $"{PrefabVfxDir}/JumpThrusterVFX.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject BuildLandingRipplePrefab(Material rippleMat, Material sparkMat)
        {
            GameObject root = new GameObject("LandingRippleVFX");
            LandingRippleEffect effect = root.AddComponent<LandingRippleEffect>();

            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "RippleQuad";
            Object.DestroyImmediate(quad.GetComponent<Collider>());
            quad.transform.SetParent(root.transform, false);
            quad.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            MeshRenderer mr = quad.GetComponent<MeshRenderer>();
            if (rippleMat != null) mr.sharedMaterial = rippleMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            effect.rippleQuadRenderer = mr;

            GameObject sparksObj = new GameObject("RadialSparks");
            sparksObj.transform.SetParent(root.transform, false);
            sparksObj.transform.localPosition = new Vector3(0f, 0.05f, 0f);
            sparksObj.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);

            ParticleSystem sparks = sparksObj.AddComponent<ParticleSystem>();
            var main = sparks.main;
            main.duration = 0.6f;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.55f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(3.5f, 7.0f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.18f);
            main.gravityModifier = 0.65f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = sparks.emission;
            emission.enabled = false;

            var shape = sparks.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 78f;
            shape.radius = 0.25f;

            var colOverLifetime = sparks.colorOverLifetime;
            colOverLifetime.enabled = true;
            Gradient sGrad = new Gradient();
            sGrad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.5f, 0.9f, 1f), 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) }
            );
            colOverLifetime.color = sGrad;

            var collision = sparks.collision;
            collision.enabled = true;
            collision.type = ParticleSystemCollisionType.World;
            collision.mode = ParticleSystemCollisionMode.Collision3D;
            collision.bounce = 0.35f;
            collision.dampen = 0.35f;
            collision.quality = ParticleSystemCollisionQuality.High;

            ParticleSystemRenderer sparksRend = sparksObj.GetComponent<ParticleSystemRenderer>();
            sparksRend.renderMode = ParticleSystemRenderMode.Stretch;
            sparksRend.velocityScale = 0.06f;
            sparksRend.lengthScale = 1.5f;
            if (sparkMat != null) sparksRend.sharedMaterial = sparkMat;

            effect.radialSparks = sparks;

            string path = $"{PrefabVfxDir}/LandingRippleVFX.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static void BuildCameraOcclusionTestStructures(Material wallMat, Material roofMat)
        {
            // Left Side: Open-sided Roof Shelter (CameraTestRoof)
            GameObject roofRoot = new GameObject("CameraTestRoof");
            Vector3[] pillarPositions =
            {
                new Vector3(-10.5f, 1.4f, -4.6f),
                new Vector3(-5.5f, 1.4f, -4.6f),
                new Vector3(-10.5f, 1.4f, 1.6f),
                new Vector3(-5.5f, 1.4f, 1.6f)
            };
            for (int i = 0; i < pillarPositions.Length; i++)
            {
                GameObject pillar = CreateBox($"Pillar_{i + 1:00}", pillarPositions[i], new Vector3(0.45f, 2.8f, 0.45f), wallMat);
                pillar.transform.SetParent(roofRoot.transform, true);
            }
            GameObject roofSlab = CreateBox("RoofSlab", new Vector3(-8.0f, 2.95f, -1.5f), new Vector3(5.8f, 0.45f, 7.0f), roofMat);
            roofSlab.transform.SetParent(roofRoot.transform, true);

            // Right Side: Tunnel / Cave (CameraTestCave)
            GameObject caveRoot = new GameObject("CameraTestCave");
            GameObject leftWall = CreateBox("CaveWallLeft", new Vector3(5.4f, 1.85f, -0.5f), new Vector3(0.7f, 3.7f, 9.0f), roofMat);
            leftWall.transform.SetParent(caveRoot.transform, true);

            GameObject rightWall = CreateBox("CaveWallRight", new Vector3(10.6f, 1.85f, -0.5f), new Vector3(0.7f, 3.7f, 9.0f), roofMat);
            rightWall.transform.SetParent(caveRoot.transform, true);

            GameObject ceiling = CreateBox("CaveCeiling", new Vector3(8.0f, 3.75f, -0.5f), new Vector3(5.9f, 0.75f, 9.0f), roofMat);
            ceiling.transform.SetParent(caveRoot.transform, true);

            float[] archZ = { -4.2f, -0.5f, 3.2f };
            for (int i = 0; i < archZ.Length; i++)
            {
                GameObject arch = CreateBox($"CaveArch_{i + 1:00}", new Vector3(8.0f, 3.25f, archZ[i]), new Vector3(4.6f, 0.4f, 0.5f), wallMat);
                arch.transform.SetParent(caveRoot.transform, true);
            }

            GameObject caveLightObj = new GameObject("CaveInteriorLight");
            caveLightObj.transform.SetParent(caveRoot.transform, false);
            caveLightObj.transform.position = new Vector3(8.0f, 2.6f, -0.5f);
            Light caveLight = caveLightObj.AddComponent<Light>();
            caveLight.type = LightType.Point;
            caveLight.color = new Color(1.0f, 0.78f, 0.52f);
            caveLight.range = 10f;
            caveLight.intensity = 4.0f;
        }

        private static GameObject CreateBox(string name, Vector3 pos, Vector3 scale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.position = pos;
            go.transform.localScale = scale;
            if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        // ------------------------------------------------------------------
        // Scene Shortcut & Manual Screenshot Capture
        // ------------------------------------------------------------------

        [MenuItem("Tools/RollaBallAfter/Open GP12-13 Showcase Scene")]
        public static void OpenShowcaseScene()
        {
            if (!File.Exists(ShowcaseScenePath))
            {
                BuildAll();
            }
            EditorSceneManager.OpenScene(ShowcaseScenePath, OpenSceneMode.Single);
        }

        [MenuItem("Tools/RollaBallAfter/Capture GP12-13 Manual Screenshots")]
        public static void CaptureManualScreenshots()
        {
            BuildAll();
            EditorSceneManager.OpenScene(ShowcaseScenePath, OpenSceneMode.Single);

            string outDir = Path.Combine(Directory.GetCurrentDirectory(), "docs", "images", "gp12_13");
            if (!Directory.Exists(outDir))
            {
                Directory.CreateDirectory(outDir);
            }

            GameObject camGo = new GameObject("TempGP12_13CaptureCam");
            Camera cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.fieldOfView = 60f;
            UniversalAdditionalCameraData urpCamData = camGo.AddComponent<UniversalAdditionalCameraData>();
            urpCamData.requiresDepthOption = CameraOverrideOption.On;

            RaymarchingSpaceController bgCtrl = Object.FindFirstObjectByType<RaymarchingSpaceController>();
            GameObject pendulumGo = GameObject.Find("PendulumGimmick");
            Transform pendulumArm = pendulumGo != null ? pendulumGo.transform.Find("PendulumArm") : null;
            Quaternion origArmRot = pendulumArm != null ? pendulumArm.localRotation : Quaternion.identity;

            PlayerController playerCtrl = Object.FindFirstObjectByType<PlayerController>();
            Vector3 origPlayerPos = playerCtrl != null ? playerCtrl.transform.position : new Vector3(0f, 0.5f, -6f);
            GameObject tempThruster = null;
            GameObject tempRipple = null;

            try
            {
                // 1. 全体俯瞰
                RenderLookAtPng(cam, new Vector3(0f, 14f, -18f), new Vector3(0f, 2f, 4f),
                    Path.Combine(outDir, "gp12_13_overview.png"), 1280, 720);

                // 2. カメラ2番（TopDown デフォルト視点）
                RenderLookAtPng(cam, new Vector3(0f, 20.5f, -11f), new Vector3(0f, 0.5f, -6f),
                    Path.Combine(outDir, "cam_02_topdown.png"), 1280, 720);

                // 3. カメラ5番（FPS/Person風フォロー視点）
                RenderLookAtPng(cam, new Vector3(0f, 1.65f, -8.6f), new Vector3(0f, 1.25f, -2.0f),
                    Path.Combine(outDir, "cam_05_fps_follow.png"), 1280, 720);

                // 4. 屋根・壁・洞窟のカメラ遮蔽テスト構造
                RenderLookAtPng(cam, new Vector3(0f, 9.5f, -13.5f), new Vector3(0f, 1.8f, -1.0f),
                    Path.Combine(outDir, "cam_roof_cave.png"), 1280, 720);

                // 5. 隠し階段（Editモード時は展開状態）
                RenderLookAtPng(cam, new Vector3(-5.0f, 4.2f, 6.2f), new Vector3(0f, 1.5f, 11.0f),
                    Path.Combine(outDir, "gimmick_hidden_stairs.png"), 1280, 720);

                // 6. 振り子（少し傾けて動きが分かる状態で撮影）
                if (pendulumArm != null) pendulumArm.localRotation = Quaternion.Euler(0f, 0f, 32f);
                RenderLookAtPng(cam, new Vector3(5.5f, 3.8f, -3.5f), new Vector3(0f, 2.0f, 2.5f),
                    Path.Combine(outDir, "gimmick_pendulum.png"), 1280, 720);
                if (pendulumArm != null) pendulumArm.localRotation = origArmRot;

                // 7. MovingHead照明グループ＋GodRay（深度ソフトフェード）
                RenderLookAtPng(cam, new Vector3(-7.5f, 6.0f, 8.0f), new Vector3(0f, 2.8f, 19.0f),
                    Path.Combine(outDir, "lighting_movinghead_godray.png"), 1280, 720);

                // 8. レイマーチング背景 4パターン（7, 8, 9, 0キー）
                if (bgCtrl != null)
                {
                    bgCtrl.SetPattern(RaymarchingSpaceController.SpacePattern.InfiniteCubeLattice);
                    RenderCameraToPng(cam, new Vector3(0f, 8f, -14f), Quaternion.Euler(-12f, 0f, 0f),
                        Path.Combine(outDir, "bg_07_lattice.png"), 1280, 720);

                    bgCtrl.SetPattern(RaymarchingSpaceController.SpacePattern.CyberTunnelRings);
                    RenderCameraToPng(cam, new Vector3(0f, 8f, -14f), Quaternion.Euler(-6f, 0f, 0f),
                        Path.Combine(outDir, "bg_08_tunnel.png"), 1280, 720);

                    bgCtrl.SetPattern(RaymarchingSpaceController.SpacePattern.FractalFoldSpace);
                    RenderCameraToPng(cam, new Vector3(0f, 8f, -14f), Quaternion.Euler(-12f, 0f, 0f),
                        Path.Combine(outDir, "bg_09_fractal.png"), 1280, 720);

                    bgCtrl.SetPattern(RaymarchingSpaceController.SpacePattern.InfiniteOrbGrid);
                    RenderCameraToPng(cam, new Vector3(0f, 8f, -14f), Quaternion.Euler(-12f, 0f, 0f),
                        Path.Combine(outDir, "bg_10_orbgrid.png"), 1280, 720);
                }

                // 9. ジャンプ噴射パーティクル（地面との物理干渉をシミュレーションして撮影）
                GameObject thrusterPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabVfxDir}/JumpThrusterVFX.prefab");
                if (thrusterPrefab != null)
                {
                    if (playerCtrl != null)
                    {
                        playerCtrl.transform.position = origPlayerPos + Vector3.up * 1.1f;
                    }
                    Vector3 spawnPos = (playerCtrl != null ? playerCtrl.transform.position : origPlayerPos + Vector3.up * 1.1f) + Vector3.down * 0.45f;
                    tempThruster = Object.Instantiate(thrusterPrefab, spawnPos, Quaternion.Euler(90f, 0f, 0f));
                    ParticleSystem ps = tempThruster.GetComponent<ParticleSystem>();
                    if (ps != null)
                    {
                        var main = ps.main;
                        main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.35f, 0.9f, 1.0f, 1.0f), Color.white);
                        ps.Emit(42);
                        ps.Simulate(0.18f, true, false);
                    }
                    RenderLookAtPng(cam, origPlayerPos + new Vector3(2.8f, 1.8f, -3.2f), origPlayerPos + Vector3.up * 0.6f,
                        Path.Combine(outDir, "vfx_jump_thruster.png"), 1280, 720);
                    if (playerCtrl != null)
                    {
                        playerCtrl.transform.position = origPlayerPos;
                    }
                    Object.DestroyImmediate(tempThruster);
                    tempThruster = null;
                }

                // 10. 着地衝撃波リップル VFX（強着地状態の同心円＋スパークを撮影）
                GameObject ripplePrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabVfxDir}/LandingRippleVFX.prefab");
                if (ripplePrefab != null)
                {
                    Vector3 ripplePos = new Vector3(origPlayerPos.x, 0.03f, origPlayerPos.z);
                    tempRipple = Object.Instantiate(ripplePrefab, ripplePos, Quaternion.identity);
                    LandingRippleEffect rippleFx = tempRipple.GetComponent<LandingRippleEffect>();
                    if (rippleFx != null && rippleFx.rippleQuadRenderer != null)
                    {
                        rippleFx.rippleQuadRenderer.transform.localScale = new Vector3(5.5f, 5.5f, 1f);
                        MaterialPropertyBlock mpb = new MaterialPropertyBlock();
                        rippleFx.rippleQuadRenderer.GetPropertyBlock(mpb);
                        mpb.SetColor("_Color", new Color(1.0f, 0.55f, 0.15f, 1.0f));
                        mpb.SetFloat("_Progress", 0.48f);
                        mpb.SetFloat("_RingCount", 3.0f);
                        mpb.SetFloat("_Intensity", 2.6f);
                        rippleFx.rippleQuadRenderer.SetPropertyBlock(mpb);
                    }
                    if (rippleFx != null && rippleFx.radialSparks != null)
                    {
                        var sMain = rippleFx.radialSparks.main;
                        sMain.startColor = new ParticleSystem.MinMaxGradient(new Color(1.0f, 0.55f, 0.15f, 1.0f), Color.white);
                        rippleFx.radialSparks.Emit(28);
                        rippleFx.radialSparks.Simulate(0.15f, true, false);
                    }
                    RenderLookAtPng(cam, origPlayerPos + new Vector3(3.4f, 3.0f, -3.8f), ripplePos + Vector3.up * 0.25f,
                        Path.Combine(outDir, "vfx_landing_ripple.png"), 1280, 720);
                    Object.DestroyImmediate(tempRipple);
                    tempRipple = null;
                }
            }
            finally
            {
                if (tempThruster != null) Object.DestroyImmediate(tempThruster);
                if (tempRipple != null) Object.DestroyImmediate(tempRipple);
                if (playerCtrl != null) playerCtrl.transform.position = origPlayerPos;
                if (bgCtrl != null)
                {
                    bgCtrl.SetPattern(RaymarchingSpaceController.SpacePattern.InfiniteCubeLattice);
                }
                if (pendulumArm != null)
                {
                    pendulumArm.localRotation = origArmRot;
                }
                Object.DestroyImmediate(camGo);
            }

            Debug.Log("[GP12_13ShowcaseBuilder] Captured all GP12-13 screenshots to: " + outDir);
        }

        private static void RenderLookAtPng(Camera cam, Vector3 pos, Vector3 lookAt, string filePath, int width, int height)
        {
            Quaternion rot = Quaternion.LookRotation((lookAt - pos).normalized, Vector3.up);
            RenderCameraToPng(cam, pos, rot, filePath, width, height);
        }

        private static void RenderCameraToPng(Camera cam, Vector3 pos, Quaternion rot, string filePath, int width, int height)
        {
            cam.transform.position = pos;
            cam.transform.rotation = rot;

            RenderTexture rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            RenderTexture prevActive = RenderTexture.active;
            RenderTexture prevTarget = cam.targetTexture;

            cam.targetTexture = rt;
            RenderTexture.active = rt;
            cam.Render();

            Texture2D tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();

            cam.targetTexture = prevTarget;
            RenderTexture.active = prevActive;
            Object.DestroyImmediate(rt);

            byte[] bytes = tex.EncodeToPNG();
            Object.DestroyImmediate(tex);
            File.WriteAllBytes(filePath, bytes);
        }
    }
}
