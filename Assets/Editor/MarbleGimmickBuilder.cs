using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using TMPro;
using MarbleGimmicks;

namespace MarbleGimmicks.Editor
{
    /// <summary>
    /// マーブルマッドネス系ギミックのPhysicsMaterial、Material、Prefab、
    /// および動作確認用サンプルシーンを一括生成するエディタビルダ。
    /// </summary>
    public static class MarbleGimmickBuilder
    {
        private const string PrefabDir = "Assets/Prefabs/Gimmicks";
        private const string MaterialDir = "Assets/Materials/Gimmicks";
        private const string PhysicsMatDir = "Assets/PhysicsMaterials";
        private const string SampleScenePath = "Assets/Scenes/GimmickShowcase.unity";

        private class GimmickAssets
        {
            public PhysicsMaterial icePhysMat;
            public PhysicsMaterial trampolinePhysMat;
            public PhysicsMaterial bumperPhysMat;
            public PhysicsMaterial highFrictionPhysMat;

            public Material frameMat;
            public Material boostMat;
            public Material trapMat;
            public Material iceMat;
            public Material trampolineMat;
            public Material doorMat;
            public Material hazardMat;
            public Material platformMat;
            public Material conveyorMat;
            public Material beltDarkMat;
            public Material stickyZoneMat;
            public Material floorMat;
            public Material rampMat;
            public Material cubeNormalMat;
            public Material cubeHighFrictionMat;
            public Material cubeBouncyMat;

            public GimmickAudioSynthesizer.SoundSet sounds;
            public AudioMixerGroup mixerGroup;
        }

        [MenuItem("Tools/Marble Gimmicks/Build All Prefabs & Sample Scene")]
        public static void BuildAll()
        {
            EnsureFolders();
            GimmickAssets assets = CreatePhysicsAndRenderAssets();
            assets.sounds = GimmickAudioSynthesizer.GenerateAllSounds();
            assets.mixerGroup = LoadMasterMixerGroup();

            GameObject speedBooster = BuildSpeedBoosterPrefab(assets);
            GameObject stickyTrap = BuildStickyTrapPrefab(assets);
            GameObject stickyZone = BuildStickyZonePrefab(assets);
            GameObject slipZone = BuildSlipZonePrefab(assets);
            GameObject trampoline = BuildTrampolinePrefab(assets);
            GameObject slidingDoor = BuildSlidingDoorPrefab(assets);
            GameObject spinningSweeper = BuildSpinningSweeperPrefab(assets);
            GameObject movingPlatform = BuildMovingPlatformPrefab(assets);
            GameObject stickyMovingPlatform = BuildStickyMovingPlatformPrefab(assets);
            GameObject conveyorBelt = BuildConveyorBeltPrefab(assets);
            GameObject rollerConveyor = BuildRollerConveyorPrefab(assets);

            BuildShowcaseScene(
                assets,
                speedBooster,
                stickyTrap,
                stickyZone,
                slipZone,
                trampoline,
                slidingDoor,
                spinningSweeper,
                movingPlatform,
                stickyMovingPlatform,
                conveyorBelt,
                rollerConveyor
            );

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[MarbleGimmickBuilder] All 11 gimmick prefabs and GimmickShowcase scene built successfully.");
        }

        private static void EnsureFolders()
        {
            CreateFolderIfMissing("Assets", "Prefabs");
            CreateFolderIfMissing("Assets/Prefabs", "Gimmicks");
            CreateFolderIfMissing("Assets", "Materials");
            CreateFolderIfMissing("Assets/Materials", "Gimmicks");
            CreateFolderIfMissing("Assets", "PhysicsMaterials");
            CreateFolderIfMissing("Assets", "Scenes");
        }

        private static void CreateFolderIfMissing(string parent, string folderName)
        {
            string full = parent + "/" + folderName;
            if (!AssetDatabase.IsValidFolder(full))
            {
                AssetDatabase.CreateFolder(parent, folderName);
            }
        }

        private static GimmickAssets CreatePhysicsAndRenderAssets()
        {
            // 旧拡張子(.physicsMaterial)の残骸があれば削除（Unity標準は.physicMaterial）
            string[] legacyPaths =
            {
                PhysicsMatDir + "/SlipperyIce.physicsMaterial",
                PhysicsMatDir + "/BouncyTrampoline.physicsMaterial",
                PhysicsMatDir + "/BouncyBumper.physicsMaterial",
                PhysicsMatDir + "/HighFriction.physicsMaterial"
            };
            foreach (string legacyPath in legacyPaths)
            {
                if (AssetDatabase.LoadAssetAtPath<Object>(legacyPath) != null)
                {
                    AssetDatabase.DeleteAsset(legacyPath);
                }
            }

            var a = new GimmickAssets
            {
                icePhysMat = CreateOrUpdatePhysicsMaterial(
                    PhysicsMatDir + "/SlipperyIce.physicMaterial", 0f, 0f, 0f,
                    PhysicsMaterialCombine.Minimum, PhysicsMaterialCombine.Minimum),
                trampolinePhysMat = CreateOrUpdatePhysicsMaterial(
                    PhysicsMatDir + "/BouncyTrampoline.physicMaterial", 0.2f, 0.2f, 0.9f,
                    PhysicsMaterialCombine.Average, PhysicsMaterialCombine.Maximum),
                bumperPhysMat = CreateOrUpdatePhysicsMaterial(
                    PhysicsMatDir + "/BouncyBumper.physicMaterial", 0f, 0f, 1.0f,
                    PhysicsMaterialCombine.Minimum, PhysicsMaterialCombine.Maximum),
                highFrictionPhysMat = CreateOrUpdatePhysicsMaterial(
                    PhysicsMatDir + "/HighFriction.physicMaterial", 1.0f, 1.0f, 0f,
                    PhysicsMaterialCombine.Maximum, PhysicsMaterialCombine.Minimum),

                frameMat = CreateOrUpdateMaterial(MaterialDir + "/GimmickFrame.mat", new Color(0.22f, 0.24f, 0.28f), 0.35f, 0.5f, false, Color.black),
                boostMat = CreateOrUpdateMaterial(MaterialDir + "/GimmickBoost.mat", new Color(0.0f, 0.95f, 0.65f), 0.1f, 0.8f, true, new Color(0.0f, 0.7f, 0.45f)),
                trapMat = CreateOrUpdateMaterial(MaterialDir + "/GimmickTrap.mat", new Color(0.75f, 0.15f, 0.95f), 0.2f, 0.6f, true, new Color(0.4f, 0.05f, 0.55f)),
                iceMat = CreateOrUpdateMaterial(MaterialDir + "/GimmickIce.mat", new Color(0.55f, 0.88f, 1.0f), 0.0f, 0.95f, false, Color.black),
                trampolineMat = CreateOrUpdateMaterial(MaterialDir + "/GimmickTrampoline.mat", new Color(1.0f, 0.55f, 0.05f), 0.1f, 0.7f, true, new Color(0.5f, 0.2f, 0.0f)),
                doorMat = CreateOrUpdateMaterial(MaterialDir + "/GimmickDoor.mat", new Color(0.2f, 0.55f, 0.95f), 0.5f, 0.6f, false, Color.black),
                hazardMat = CreateOrUpdateMaterial(MaterialDir + "/GimmickHazard.mat", new Color(0.95f, 0.18f, 0.18f), 0.2f, 0.7f, true, new Color(0.5f, 0.05f, 0.05f)),
                platformMat = CreateOrUpdateMaterial(MaterialDir + "/GimmickPlatform.mat", new Color(0.2f, 0.78f, 0.95f), 0.3f, 0.65f, false, Color.black),
                conveyorMat = CreateOrUpdateMaterial(MaterialDir + "/GimmickConveyor.mat", new Color(0.95f, 0.8f, 0.1f), 0.2f, 0.5f, false, Color.black),
                beltDarkMat = CreateOrUpdateMaterial(MaterialDir + "/GimmickBeltDark.mat", new Color(0.11f, 0.12f, 0.14f), 0.05f, 0.25f, false, Color.black),
                stickyZoneMat = CreateOrUpdateMaterial(MaterialDir + "/GimmickStickyZone.mat", new Color(0.45f, 0.12f, 0.55f), 0.0f, 0.85f, false, Color.black),
                floorMat = CreateOrUpdateMaterial(MaterialDir + "/ShowcaseFloor.mat", new Color(0.16f, 0.18f, 0.22f), 0.05f, 0.35f, false, Color.black),
                rampMat = CreateOrUpdateMaterial(MaterialDir + "/ShowcaseRamp.mat", new Color(0.32f, 0.36f, 0.42f), 0.1f, 0.4f, false, Color.black),
                cubeNormalMat = CreateOrUpdateMaterial(MaterialDir + "/PhysicsCubeNormal.mat", new Color(0.85f, 0.85f, 0.88f), 0.1f, 0.4f, false, Color.black),
                cubeHighFrictionMat = CreateOrUpdateMaterial(MaterialDir + "/PhysicsCubeHighFriction.mat", new Color(0.62f, 0.38f, 0.18f), 0.0f, 0.15f, false, Color.black),
                cubeBouncyMat = CreateOrUpdateMaterial(MaterialDir + "/PhysicsCubeBouncy.mat", new Color(1.0f, 0.3f, 0.65f), 0.1f, 0.85f, true, new Color(0.35f, 0.05f, 0.2f))
            };
            return a;
        }

        private static AudioMixerGroup LoadMasterMixerGroup()
        {
            AudioMixer mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>("Assets/Sounds/MainAudioMixer.mixer");
            if (mixer == null) return null;
            AudioMixerGroup[] groups = mixer.FindMatchingGroups("Master");
            return (groups != null && groups.Length > 0) ? groups[0] : null;
        }

        private static void AttachGimmickAudio(
            GameObject root,
            GimmickAssets assets,
            AudioClip operatingClip,
            AudioClip interactionClip,
            AudioClip primaryEventClip,
            AudioClip secondaryEventClip)
        {
            GimmickAudioController ctrl = root.AddComponent<GimmickAudioController>();
            ctrl.operatingClip = operatingClip;
            ctrl.interactionClip = interactionClip;
            ctrl.primaryEventClip = primaryEventClip;
            ctrl.secondaryEventClip = secondaryEventClip;
            ctrl.outputMixerGroup = assets.mixerGroup;
            ctrl.spatialBlend = 1.0f;
            ctrl.rolloffMode = AudioRolloffMode.Linear;
            ctrl.minDistance = 12f;
            ctrl.maxDistance = 28f;
        }

        private static PhysicsMaterial CreateOrUpdatePhysicsMaterial(
            string path, float dynamicFriction, float staticFriction, float bounciness,
            PhysicsMaterialCombine frictionCombine, PhysicsMaterialCombine bounceCombine)
        {
            PhysicsMaterial pm = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(path);
            if (pm == null)
            {
                pm = new PhysicsMaterial
                {
                    dynamicFriction = dynamicFriction,
                    staticFriction = staticFriction,
                    bounciness = bounciness,
                    frictionCombine = frictionCombine,
                    bounceCombine = bounceCombine
                };
                AssetDatabase.CreateAsset(pm, path);
            }
            else
            {
                pm.dynamicFriction = dynamicFriction;
                pm.staticFriction = staticFriction;
                pm.bounciness = bounciness;
                pm.frictionCombine = frictionCombine;
                pm.bounceCombine = bounceCombine;
            }

            SerializedObject so = new SerializedObject(pm);
            var pDyn = so.FindProperty("m_DynamicFriction");
            var pStat = so.FindProperty("m_StaticFriction");
            var pBounce = so.FindProperty("m_Bounciness");
            var pFricComb = so.FindProperty("m_FrictionCombine");
            var pBounceComb = so.FindProperty("m_BounceCombine");
            if (pDyn != null) pDyn.floatValue = dynamicFriction;
            if (pStat != null) pStat.floatValue = staticFriction;
            if (pBounce != null) pBounce.floatValue = bounciness;
            if (pFricComb != null) pFricComb.intValue = (int)frictionCombine;
            if (pBounceComb != null) pBounceComb.intValue = (int)bounceCombine;
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(pm);
            AssetDatabase.SaveAssetIfDirty(pm);
            return pm;
        }

        private static Material CreateOrUpdateMaterial(
            string path, Color baseColor, float metallic, float smoothness, bool emission, Color emissionColor)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader != shader)
            {
                mat.shader = shader;
            }

            mat.SetColor("_BaseColor", baseColor);
            mat.SetColor("_Color", baseColor);
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);

            if (emission)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emissionColor);
            }
            else
            {
                mat.DisableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", Color.black);
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        // ------------------------------------------------------------------
        // Prefab Builders (Primitive Combinations)
        // ------------------------------------------------------------------

        private static GameObject BuildSpeedBoosterPrefab(GimmickAssets assets)
        {
            GameObject root = new GameObject("SpeedBooster");

            // ベースプレート
            CreatePrimitiveChild(root.transform, "BasePlate", PrimitiveType.Cube,
                new Vector3(0f, 0.05f, 0f), Vector3.zero, new Vector3(3.0f, 0.1f, 5.0f), assets.frameMat, true);

            // 3段のV字シェブロン矢印（+Z / 加速方向を向く ∧ 形）
            float[] zOffsets = { -1.3f, 0f, 1.3f };
            foreach (float z in zOffsets)
            {
                CreatePrimitiveChild(root.transform, "ChevronL", PrimitiveType.Cube,
                    new Vector3(-0.42f, 0.12f, z), new Vector3(0f, -38f, 0f), new Vector3(1.2f, 0.06f, 0.25f), assets.boostMat, false);
                CreatePrimitiveChild(root.transform, "ChevronR", PrimitiveType.Cube,
                    new Vector3(0.42f, 0.12f, z), new Vector3(0f, 38f, 0f), new Vector3(1.2f, 0.06f, 0.25f), assets.boostMat, false);
            }

            BoxCollider trigger = root.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 0.6f, 0f);
            trigger.size = new Vector3(2.8f, 1.2f, 4.8f);

            root.AddComponent<SpeedBooster>();
            AttachGimmickAudio(root, assets, assets.sounds.boostLoop, null, assets.sounds.boostBurst, null);

            return SaveAsPrefab(root, PrefabDir + "/SpeedBooster.prefab");
        }

        private static GameObject BuildStickyTrapPrefab(GimmickAssets assets)
        {
            GameObject root = new GameObject("StickyTrap");

            // 外周リングベース（段差による衝突反発を防ぐため薄くフラットに配置）
            CreatePrimitiveChild(root.transform, "OuterBase", PrimitiveType.Cylinder,
                new Vector3(0f, 0.01f, 0f), Vector3.zero, new Vector3(4.5f, 0.01f, 4.5f), assets.frameMat, false);

            // 中央吸着コア
            CreatePrimitiveChild(root.transform, "MagnetCore", PrimitiveType.Cylinder,
                new Vector3(0f, 0.015f, 0f), Vector3.zero, new Vector3(2.2f, 0.015f, 2.2f), assets.trapMat, false);

            // 四隅の磁力ピラー
            Vector3[] pillarOffsets =
            {
                new Vector3(-1.7f, 0.35f, -1.7f),
                new Vector3(1.7f, 0.35f, -1.7f),
                new Vector3(-1.7f, 0.35f, 1.7f),
                new Vector3(1.7f, 0.35f, 1.7f)
            };
            for (int i = 0; i < pillarOffsets.Length; i++)
            {
                CreatePrimitiveChild(root.transform, "Pillar_" + i, PrimitiveType.Cylinder,
                    pillarOffsets[i], Vector3.zero, new Vector3(0.25f, 0.35f, 0.25f), assets.trapMat, true);
            }

            SphereCollider trigger = root.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 0.5f, 0f);
            trigger.radius = 2.4f;

            root.AddComponent<StickyTrap>();
            AttachGimmickAudio(root, assets, assets.sounds.trapLoop, assets.sounds.trapLoop, assets.sounds.trapEscape, null);

            return SaveAsPrefab(root, PrefabDir + "/StickyTrap.prefab");
        }

        private static GameObject BuildStickyZonePrefab(GimmickAssets assets)
        {
            GameObject root = new GameObject("StickyZone");

            // 粘着マット本体（段差で跳ね返らないよう極薄にし、見た目のみ配置）
            CreatePrimitiveChild(root.transform, "StickySurface", PrimitiveType.Cube,
                new Vector3(0f, 0.01f, 0f), Vector3.zero, new Vector3(4.0f, 0.02f, 7.5f), assets.stickyZoneMat, false);

            // 粘着吸盤パッド模様（見た目用）
            for (int iz = -2; iz <= 2; iz++)
            {
                for (int ix = -1; ix <= 1; ix += 2)
                {
                    float offsetX = ix * 0.9f + ((iz % 2 == 0) ? 0.25f : -0.25f);
                    CreatePrimitiveChild(root.transform, $"SuctionNode_{iz}_{ix}", PrimitiveType.Cylinder,
                        new Vector3(offsetX, 0.025f, iz * 1.3f), Vector3.zero, new Vector3(0.65f, 0.008f, 0.65f), assets.trapMat, false);
                }
            }

            // 左右ガイド縁石
            CreatePrimitiveChild(root.transform, "CurbLeft", PrimitiveType.Cube,
                new Vector3(-2.1f, 0.15f, 0f), Vector3.zero, new Vector3(0.2f, 0.3f, 7.5f), assets.frameMat, true);
            CreatePrimitiveChild(root.transform, "CurbRight", PrimitiveType.Cube,
                new Vector3(2.1f, 0.15f, 0f), Vector3.zero, new Vector3(0.2f, 0.3f, 7.5f), assets.frameMat, true);

            BoxCollider trigger = root.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 0.6f, 0f);
            trigger.size = new Vector3(3.9f, 1.0f, 7.3f);

            root.AddComponent<StickyZone>();
            AttachGimmickAudio(root, assets, assets.sounds.trapLoop, assets.sounds.trapLoop, assets.sounds.trapEscape, null);

            return SaveAsPrefab(root, PrefabDir + "/StickyZone.prefab");
        }

        private static GameObject BuildSlipZonePrefab(GimmickAssets assets)
        {
            GameObject root = new GameObject("SlipZone");

            // 低摩擦PhysicsMaterial付きの氷面プレート（段差を抑えて滑らかに入れるように）
            GameObject iceSurface = CreatePrimitiveChild(root.transform, "IceSurface", PrimitiveType.Cube,
                new Vector3(0f, 0.01f, 0f), Vector3.zero, new Vector3(4.0f, 0.02f, 10.0f), assets.iceMat, true);
            iceSurface.GetComponent<Collider>().sharedMaterial = assets.icePhysMat;

            // サイド縁石
            CreatePrimitiveChild(root.transform, "CurbLeft", PrimitiveType.Cube,
                new Vector3(-2.1f, 0.15f, 0f), Vector3.zero, new Vector3(0.2f, 0.3f, 10.0f), assets.frameMat, true);
            CreatePrimitiveChild(root.transform, "CurbRight", PrimitiveType.Cube,
                new Vector3(2.1f, 0.15f, 0f), Vector3.zero, new Vector3(0.2f, 0.3f, 10.0f), assets.frameMat, true);

            BoxCollider trigger = root.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 0.6f, 0f);
            trigger.size = new Vector3(3.9f, 1.0f, 9.8f);

            root.AddComponent<SlipZone>();
            AttachGimmickAudio(root, assets, assets.sounds.iceShimmerLoop, assets.sounds.iceScrapeLoop, null, null);

            return SaveAsPrefab(root, PrefabDir + "/SlipZone.prefab");
        }

        private static GameObject BuildTrampolinePrefab(GimmickAssets assets)
        {
            GameObject root = new GameObject("Trampoline");

            // 土台
            CreatePrimitiveChild(root.transform, "Base", PrimitiveType.Cylinder,
                new Vector3(0f, 0.08f, 0f), Vector3.zero, new Vector3(3.0f, 0.08f, 3.0f), assets.frameMat, true);

            // バネ脚 x4
            Vector3[] legs =
            {
                new Vector3(-0.85f, 0.25f, -0.85f),
                new Vector3(0.85f, 0.25f, -0.85f),
                new Vector3(-0.85f, 0.25f, 0.85f),
                new Vector3(0.85f, 0.25f, 0.85f)
            };
            for (int i = 0; i < legs.Length; i++)
            {
                CreatePrimitiveChild(root.transform, "SpringLeg_" + i, PrimitiveType.Cylinder,
                    legs[i], Vector3.zero, new Vector3(0.22f, 0.15f, 0.22f), assets.frameMat, false);
            }

            // 弾性パッド（BouncyTrampoline PhysicsMaterial付き）
            GameObject pad = CreatePrimitiveChild(root.transform, "BouncePad", PrimitiveType.Cylinder,
                new Vector3(0f, 0.42f, 0f), Vector3.zero, new Vector3(2.6f, 0.1f, 2.6f), assets.trampolineMat, true);
            pad.GetComponent<Collider>().sharedMaterial = assets.trampolinePhysMat;

            // 上面トリガー（確実な跳躍検出用）
            SphereCollider trigger = root.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 0.55f, 0f);
            trigger.radius = 1.35f;

            Trampoline tramp = root.AddComponent<Trampoline>();
            tramp.padVisual = pad.transform;
            AttachGimmickAudio(root, assets, null, null, assets.sounds.trampolineBounce, null);

            return SaveAsPrefab(root, PrefabDir + "/Trampoline.prefab");
        }

        private static GameObject BuildSlidingDoorPrefab(GimmickAssets assets)
        {
            GameObject root = new GameObject("SlidingDoor");

            // 左右の門柱と上部まぐさ
            CreatePrimitiveChild(root.transform, "PillarLeft", PrimitiveType.Cube,
                new Vector3(-2.1f, 1.25f, 0f), Vector3.zero, new Vector3(0.6f, 2.5f, 0.8f), assets.frameMat, true);
            CreatePrimitiveChild(root.transform, "PillarRight", PrimitiveType.Cube,
                new Vector3(2.1f, 1.25f, 0f), Vector3.zero, new Vector3(0.6f, 2.5f, 0.8f), assets.frameMat, true);
            CreatePrimitiveChild(root.transform, "HeaderBeam", PrimitiveType.Cube,
                new Vector3(0f, 2.65f, 0f), Vector3.zero, new Vector3(4.8f, 0.4f, 0.8f), assets.frameMat, true);

            // スライドドアパネル左右
            GameObject leftDoor = CreatePrimitiveChild(root.transform, "DoorPanelLeft", PrimitiveType.Cube,
                new Vector3(-0.9f, 1.2f, 0f), Vector3.zero, new Vector3(1.8f, 2.3f, 0.35f), assets.doorMat, true);
            GameObject rightDoor = CreatePrimitiveChild(root.transform, "DoorPanelRight", PrimitiveType.Cube,
                new Vector3(0.9f, 1.2f, 0f), Vector3.zero, new Vector3(1.8f, 2.3f, 0.35f), assets.doorMat, true);

            // Proximityモード用の検知トリガー
            BoxCollider trigger = root.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 1.0f, 0f);
            trigger.size = new Vector3(3.6f, 2.0f, 5.0f);

            Rigidbody doorRb = root.AddComponent<Rigidbody>();
            doorRb.isKinematic = true;
            doorRb.useGravity = false;

            SlidingDoor door = root.AddComponent<SlidingDoor>();
            door.leftDoor = leftDoor.transform;
            door.rightDoor = rightDoor.transform;
            door.slideDistance = 1.6f;
            AttachGimmickAudio(root, assets, assets.sounds.doorMotorLoop, null, assets.sounds.doorLatch, assets.sounds.doorBump);

            return SaveAsPrefab(root, PrefabDir + "/SlidingDoor.prefab");
        }

        private static GameObject BuildSpinningSweeperPrefab(GimmickAssets assets)
        {
            GameObject root = new GameObject("SpinningSweeper");

            // 土台（物理回転とは分離した見た目用）
            CreatePrimitiveChild(root.transform, "CenterHub", PrimitiveType.Cylinder,
                new Vector3(0f, 0.6f, 0f), Vector3.zero, new Vector3(0.8f, 0.6f, 0.8f), assets.frameMat, true);

            // ハンマーバー
            GameObject bar = CreatePrimitiveChild(root.transform, "SweeperBar", PrimitiveType.Cube,
                new Vector3(0f, 0.65f, 0f), Vector3.zero, new Vector3(5.6f, 0.45f, 0.45f), assets.hazardMat, true);
            bar.GetComponent<Collider>().sharedMaterial = assets.bumperPhysMat;

            // 両端のバンパー球
            GameObject tipL = CreatePrimitiveChild(root.transform, "TipLeft", PrimitiveType.Sphere,
                new Vector3(-2.85f, 0.65f, 0f), Vector3.zero, new Vector3(0.75f, 0.75f, 0.75f), assets.hazardMat, true);
            tipL.GetComponent<Collider>().sharedMaterial = assets.bumperPhysMat;

            GameObject tipR = CreatePrimitiveChild(root.transform, "TipRight", PrimitiveType.Sphere,
                new Vector3(2.85f, 0.65f, 0f), Vector3.zero, new Vector3(0.75f, 0.75f, 0.75f), assets.hazardMat, true);
            tipR.GetComponent<Collider>().sharedMaterial = assets.bumperPhysMat;

            Rigidbody rb = root.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
            root.AddComponent<SpinningSweeper>();
            AttachGimmickAudio(root, assets, assets.sounds.sweeperWhooshLoop, null, assets.sounds.sweeperHit, null);

            return SaveAsPrefab(root, PrefabDir + "/SpinningSweeper.prefab");
        }

        private static GameObject BuildMovingPlatformPrefab(GimmickAssets assets)
        {
            GameObject root = new GameObject("MovingPlatform");

            CreatePrimitiveChild(root.transform, "Deck", PrimitiveType.Cube,
                new Vector3(0f, 0f, 0f), Vector3.zero, new Vector3(3.6f, 0.4f, 3.6f), assets.platformMat, true);
            CreatePrimitiveChild(root.transform, "TrimX", PrimitiveType.Cube,
                new Vector3(0f, -0.2f, 0f), Vector3.zero, new Vector3(3.8f, 0.15f, 1.2f), assets.frameMat, false);
            CreatePrimitiveChild(root.transform, "TrimZ", PrimitiveType.Cube,
                new Vector3(0f, -0.2f, 0f), Vector3.zero, new Vector3(1.2f, 0.15f, 3.8f), assets.frameMat, false);

            Rigidbody rb = root.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
            root.AddComponent<MovingPlatform>();
            AttachGimmickAudio(root, assets, assets.sounds.platformServoLoop, null, null, null);

            return SaveAsPrefab(root, PrefabDir + "/MovingPlatform.prefab");
        }

        private static GameObject BuildStickyMovingPlatformPrefab(GimmickAssets assets)
        {
            GameObject root = new GameObject("StickyMovingPlatform");

            // 低摩擦マテリアルを適用したデッキ（移動時の転がり誘発を抑え、物理吸着を安定化）
            GameObject deck = CreatePrimitiveChild(root.transform, "Deck", PrimitiveType.Cube,
                new Vector3(0f, 0f, 0f), Vector3.zero, new Vector3(3.6f, 0.4f, 3.6f), assets.doorMat, true);
            deck.GetComponent<Collider>().sharedMaterial = assets.icePhysMat;

            // 物理吸着マグネットの見た目装飾
            CreatePrimitiveChild(root.transform, "AdhesionCore", PrimitiveType.Cylinder,
                new Vector3(0f, 0.21f, 0f), Vector3.zero, new Vector3(2.2f, 0.02f, 2.2f), assets.trapMat, false);
            CreatePrimitiveChild(root.transform, "TrimX", PrimitiveType.Cube,
                new Vector3(0f, -0.2f, 0f), Vector3.zero, new Vector3(3.8f, 0.15f, 1.2f), assets.frameMat, false);
            CreatePrimitiveChild(root.transform, "TrimZ", PrimitiveType.Cube,
                new Vector3(0f, -0.2f, 0f), Vector3.zero, new Vector3(1.2f, 0.15f, 3.8f), assets.frameMat, false);

            // 接地・乗車検知用トリガー
            BoxCollider trigger = root.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 0.7f, 0f);
            trigger.size = new Vector3(3.4f, 1.1f, 3.4f);

            Rigidbody rb = root.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
            root.AddComponent<StickyMovingPlatform>();
            AttachGimmickAudio(root, assets, assets.sounds.platformServoLoop, assets.sounds.trapLoop, assets.sounds.stickyLock, assets.sounds.stickyUnlock);

            return SaveAsPrefab(root, PrefabDir + "/StickyMovingPlatform.prefab");
        }

        private static GameObject BuildConveyorBeltPrefab(GimmickAssets assets)
        {
            GameObject root = new GameObject("ConveyorBelt");

            // ベルト内側の走行土台（物理判定用）
            CreatePrimitiveChild(root.transform, "BeltCore", PrimitiveType.Cube,
                new Vector3(0f, 0.22f, 0f), Vector3.zero, new Vector3(2.85f, 0.34f, 6.6f), assets.beltDarkMat, true);

            // 左右フレームと黄色トリム
            CreatePrimitiveChild(root.transform, "RailLeft", PrimitiveType.Cube,
                new Vector3(-1.58f, 0.25f, 0f), Vector3.zero, new Vector3(0.22f, 0.45f, 7.2f), assets.frameMat, true);
            CreatePrimitiveChild(root.transform, "RailRight", PrimitiveType.Cube,
                new Vector3(1.58f, 0.25f, 0f), Vector3.zero, new Vector3(0.22f, 0.45f, 7.2f), assets.frameMat, true);
            CreatePrimitiveChild(root.transform, "RailTrimLeft", PrimitiveType.Cube,
                new Vector3(-1.58f, 0.49f, 0f), Vector3.zero, new Vector3(0.16f, 0.05f, 7.2f), assets.conveyorMat, false);
            CreatePrimitiveChild(root.transform, "RailTrimRight", PrimitiveType.Cube,
                new Vector3(1.58f, 0.49f, 0f), Vector3.zero, new Vector3(0.16f, 0.05f, 7.2f), assets.conveyorMat, false);

            // 前後端の固定ドラム（回転ブレードとして回らないよう rollers には登録しない）
            float[] drumZ = { -3.3f, 3.3f };
            for (int i = 0; i < drumZ.Length; i++)
            {
                CreatePrimitiveChild(root.transform, "DriveDrum_" + i, PrimitiveType.Cylinder,
                    new Vector3(0f, 0.22f, drumZ[i]), new Vector3(0f, 0f, 90f), new Vector3(0.42f, 1.38f, 0.42f), assets.frameMat, false);
            }

            // 周回するベルトスラット（キャタピラ風のフラットな板がドラムに沿って循環）
            const int slatCount = 24;
            List<Transform> slats = new List<Transform>(slatCount);
            for (int i = 0; i < slatCount; i++)
            {
                bool isStripe = (i % 3 == 0);
                Material slatMat = isStripe ? assets.conveyorMat : assets.beltDarkMat;
                GameObject slat = CreatePrimitiveChild(root.transform, "BeltSlat_" + i, PrimitiveType.Cube,
                    Vector3.zero, Vector3.zero, new Vector3(2.76f, 0.045f, 0.40f), slatMat, false);
                slats.Add(slat.transform);
            }

            BoxCollider trigger = root.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 0.65f, 0f);
            trigger.size = new Vector3(2.8f, 0.8f, 6.8f);

            ConveyorBelt belt = root.AddComponent<ConveyorBelt>();
            belt.rollers = new List<Transform>();
            belt.beltSlats = slats;
            belt.beltLength = 6.6f;
            belt.beltCenterY = 0.22f;
            belt.beltRadius = 0.23f;
            AttachGimmickAudio(root, assets, assets.sounds.conveyorBeltLoop, assets.sounds.conveyorGripLoop, null, null);

            return SaveAsPrefab(root, PrefabDir + "/ConveyorBelt.prefab");
        }

        private static GameObject BuildRollerConveyorPrefab(GimmickAssets assets)
        {
            GameObject root = new GameObject("RollerConveyor");

            // ローラー下部の搬送ベッド面
            CreatePrimitiveChild(root.transform, "BedSurface", PrimitiveType.Cube,
                new Vector3(0f, 0.15f, 0f), Vector3.zero, new Vector3(3.0f, 0.2f, 7.0f), assets.frameMat, true);

            // 左右フレーム
            CreatePrimitiveChild(root.transform, "RailLeft", PrimitiveType.Cube,
                new Vector3(-1.6f, 0.25f, 0f), Vector3.zero, new Vector3(0.2f, 0.4f, 7.2f), assets.conveyorMat, true);
            CreatePrimitiveChild(root.transform, "RailRight", PrimitiveType.Cube,
                new Vector3(1.6f, 0.25f, 0f), Vector3.zero, new Vector3(0.2f, 0.4f, 7.2f), assets.conveyorMat, true);

            // 回転ブレード／ローラー群（旧方式・回転速度半分）
            List<Transform> rollers = new List<Transform>();
            for (int i = -3; i <= 3; i++)
            {
                GameObject roller = CreatePrimitiveChild(root.transform, "Roller_" + (i + 3), PrimitiveType.Cylinder,
                    new Vector3(0f, 0.24f, i * 1.0f), new Vector3(0f, 0f, 90f), new Vector3(0.24f, 1.45f, 0.24f), assets.conveyorMat, false);
                rollers.Add(roller.transform);
            }

            BoxCollider trigger = root.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 0.55f, 0f);
            trigger.size = new Vector3(2.9f, 0.8f, 6.9f);

            ConveyorBelt belt = root.AddComponent<ConveyorBelt>();
            belt.rollers = rollers;
            belt.rollerRadius = 0.12f;
            belt.rollerSpinMultiplier = 0.5f;
            AttachGimmickAudio(root, assets, assets.sounds.conveyorRollerLoop, assets.sounds.conveyorGripLoop, null, null);

            return SaveAsPrefab(root, PrefabDir + "/RollerConveyor.prefab");
        }

        private static GameObject CreatePrimitiveChild(
            Transform parent, string name, PrimitiveType type,
            Vector3 localPos, Vector3 localEuler, Vector3 localScale,
            Material mat, bool keepCollider)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localEulerAngles = localEuler;
            go.transform.localScale = localScale;

            if (mat != null)
            {
                go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            }
            if (!keepCollider)
            {
                Object.DestroyImmediate(go.GetComponent<Collider>());
            }
            return go;
        }

        private static GameObject SaveAsPrefab(GameObject root, string path)
        {
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        // ------------------------------------------------------------------
        // Showcase Sample Scene Builder
        // ------------------------------------------------------------------

        private static void BuildShowcaseScene(
            GimmickAssets assets,
            GameObject speedBooster,
            GameObject stickyTrap,
            GameObject stickyZone,
            GameObject slipZone,
            GameObject trampoline,
            GameObject slidingDoor,
            GameObject spinningSweeper,
            GameObject movingPlatform,
            GameObject stickyMovingPlatform,
            GameObject conveyorBelt,
            GameObject rollerConveyor)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Directional Light
            GameObject lightGo = new GameObject("Directional Light");
            Light light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = Color.white;
            light.intensity = 1.2f;
            lightGo.transform.rotation = Quaternion.Euler(50f, -35f, 0f);

            // 広いテストフロア（すべてのギミックを配置できるメインアリーナ）
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "ShowcaseFloor";
            floor.transform.position = new Vector3(0f, -0.5f, 22f);
            floor.transform.localScale = new Vector3(40f, 1f, 70f);
            floor.GetComponent<MeshRenderer>().sharedMaterial = assets.floorMat;

            // 外周ガード壁（落下防止）
            CreateWall("Wall_South", new Vector3(0f, 0.75f, -13f), new Vector3(40f, 1.5f, 0.5f), assets.frameMat);
            CreateWall("Wall_North", new Vector3(0f, 0.75f, 57f), new Vector3(40f, 1.5f, 0.5f), assets.frameMat);
            CreateWall("Wall_West", new Vector3(-20f, 0.75f, 22f), new Vector3(0.5f, 1.5f, 70f), assets.frameMat);
            CreateWall("Wall_East", new Vector3(20f, 0.75f, 22f), new Vector3(0.5f, 1.5f, 70f), assets.frameMat);

            // リスポーン地点とPlayerSet配置
            GameObject respawnPoint = new GameObject("RespawnPoint");
            respawnPoint.transform.position = new Vector3(0f, 1.0f, -8f);

            GameObject playerSetPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/PlayerSet.prefab");
            if (playerSetPrefab != null)
            {
                GameObject playerSet = (GameObject)PrefabUtility.InstantiatePrefab(playerSetPrefab);
                playerSet.transform.position = new Vector3(0f, 0f, -8f);

                Transform playerT = playerSet.transform.Find("Player");
                if (playerT != null)
                {
                    FallRespawn fr = playerT.gameObject.AddComponent<FallRespawn>();
                    fr.respawnPoint = respawnPoint.transform;
                    fr.fallThresholdY = -6f;
                }
            }
            else
            {
                GameObject camGo = new GameObject("Main Camera");
                camGo.AddComponent<Camera>();
                camGo.tag = "MainCamera";
                camGo.transform.position = new Vector3(0f, 14f, -16f);
                camGo.transform.rotation = Quaternion.Euler(35f, 0f, 0f);
            }

            // --- スタート前方：物理マテリアル比較用ダイナミックキューブ群 ---
            CreateWorldLabel("Physics Cubes:\nNormal / HighFriction / Bouncy", new Vector3(0f, 0.06f, -3.5f));
            CreatePhysicsCube("Cube_Normal_Start", new Vector3(-2.5f, 0.5f, -1.5f), null, assets.cubeNormalMat, assets.sounds.doorBump);
            CreatePhysicsCube("Cube_HighFriction_Start", new Vector3(0f, 0.5f, -1.5f), assets.highFrictionPhysMat, assets.cubeHighFrictionMat, assets.sounds.doorBump);
            CreatePhysicsCube("Cube_Bouncy_Start", new Vector3(2.5f, 0.5f, -1.5f), assets.bumperPhysMat, assets.cubeBouncyMat, assets.sounds.sweeperHit);

            // --- 左レーン (X = -9): 物理・力場・コンベア系 ---
            PlaceGimmick(speedBooster, "SpeedBooster_Sample", new Vector3(-9f, 0f, 2f), Vector3.zero, "1. Speed Booster", new Vector3(-5.0f, 0.06f, 0f));

            // 2. スリップゾーン（高台にして奥端から比較用キューブが滑り落ちるようにする）
            CreateWall("SlipZone_Pedestal", new Vector3(-9f, 0.225f, 13f), new Vector3(4.4f, 0.45f, 10.0f), assets.frameMat);
            CreateRamp("Ramp_SlipZone", new Vector3(-9f, 0f, 5.8f), new Vector3(-9f, 0.45f, 8.0f), 3.6f, assets.rampMat);
            PlaceGimmick(slipZone, "SlipZone_Sample", new Vector3(-9f, 0.45f, 13f), Vector3.zero, "2. Slip Zone\n(PhysicsMat + Cubes)", new Vector3(-5.0f, -0.39f, 3.2f));
            // スリップゾーン上と横の通常床に同じ軽さ・姿勢固定のキューブを置いて摩擦差を比較（氷側にも低摩擦マテリアルを適用）
            CreatePhysicsCube("Cube_OnSlipZone", new Vector3(-9f, 1.0f, 10.0f), assets.icePhysMat, assets.iceMat, assets.sounds.doorBump, 0.35f, true);
            CreatePhysicsCube("Cube_OnNormalFloor_Compare", new Vector3(-14.2f, 0.5f, 10.0f), null, assets.cubeNormalMat, assets.sounds.doorBump, 0.35f, true);
            CreateWorldLabel("Normal Floor\nCompare Cube", new Vector3(-14.2f, 0.06f, 7.6f));

            PlaceGimmick(stickyTrap, "StickyTrap_Sample", new Vector3(-9f, 0f, 24f), Vector3.zero, "3. Sticky Trap\n(Escapable)", new Vector3(-5.0f, 0.06f, 0f));

            PlaceGimmick(conveyorBelt, "ConveyorBelt_Sample", new Vector3(-9f, 0f, 35f), Vector3.zero, "4. Conveyor Belt\n(Slat Belt)", new Vector3(-5.0f, 0.06f, 0f));
            CreateRamp("Ramp_ConveyorBelt", new Vector3(-9f, 0f, 29.2f), new Vector3(-9f, 0.45f, 31.6f), 2.8f, assets.rampMat);

            PlaceGimmick(rollerConveyor, "RollerConveyor_Sample", new Vector3(-9f, 0f, 46.5f), Vector3.zero, "5. Roller Conveyor\n(Classic Rollers)", new Vector3(-5.0f, 0.06f, 0f));
            CreateRamp("Ramp_RollerConveyor", new Vector3(-9f, 0f, 40.8f), new Vector3(-9f, 0.34f, 43.0f), 2.8f, assets.rampMat);

            // --- 中央レーン (X = 0): トランポリン & ドア & 吸着ゾーン ---
            PlaceGimmick(trampoline, "Trampoline_Sample", new Vector3(0f, 0f, 6f), Vector3.zero, "6. Trampoline\n(Bounce + Anim)", new Vector3(-4.5f, 0.06f, 0f));
            CreateRamp("Ramp_Trampoline", new Vector3(0f, 0f, 2.2f), new Vector3(0f, 0.48f, 4.7f), 2.4f, assets.rampMat);

            GameObject timerDoor = PlaceGimmick(slidingDoor, "SlidingDoor_Timer", new Vector3(0f, 0f, 17f), Vector3.zero, "7. Sliding Door\n(Auto Timer)", new Vector3(-4.5f, 0.06f, 0f));
            if (timerDoor != null)
            {
                timerDoor.GetComponent<SlidingDoor>().mode = SlidingDoor.DoorMode.TimerCycle;
            }

            GameObject proxDoor = PlaceGimmick(slidingDoor, "SlidingDoor_Proximity", new Vector3(0f, 0f, 28f), Vector3.zero, "8. Sliding Door\n(Proximity Trigger)", new Vector3(-4.5f, 0.06f, 0f));
            if (proxDoor != null)
            {
                proxDoor.GetComponent<SlidingDoor>().mode = SlidingDoor.DoorMode.TriggerProximity;
            }

            PlaceGimmick(stickyZone, "StickyZone_Sample", new Vector3(0f, 0f, 39f), Vector3.zero, "9. Sticky Zone\n(Escapable Mat)", new Vector3(-4.5f, 0.06f, 0f));

            // --- 右レーン (X = +9): 動的障害・昇降プラットフォーム ---
            PlaceGimmick(spinningSweeper, "SpinningSweeper_Sample", new Vector3(9f, 0f, 6f), Vector3.zero, "10. Spinning Sweeper", new Vector3(4.8f, 0.06f, 0f));

            GameObject elev = PlaceGimmick(movingPlatform, "MovingPlatform_Vertical", new Vector3(9f, 0.25f, 18f), Vector3.zero, "11. Moving Platform\n(Vertical)", new Vector3(4.8f, -0.19f, 0f));
            if (elev != null)
            {
                elev.GetComponent<MovingPlatform>().moveOffset = new Vector3(0f, 3.5f, 0f);
            }
            CreateRamp("Ramp_PlatformVertical", new Vector3(9f, 0f, 14.0f), new Vector3(9f, 0.43f, 16.2f), 3.2f, assets.rampMat);

            GameObject shuttle = PlaceGimmick(movingPlatform, "MovingPlatform_Horizontal", new Vector3(9f, 0.25f, 30f), Vector3.zero, "12. Moving Platform\n(Horizontal)", new Vector3(-4.5f, -0.19f, 0f));
            if (shuttle != null)
            {
                shuttle.GetComponent<MovingPlatform>().moveOffset = new Vector3(4.5f, 0f, 0f);
            }
            CreateRamp("Ramp_PlatformHorizontal", new Vector3(9f, 0f, 26.0f), new Vector3(9f, 0.43f, 28.2f), 3.2f, assets.rampMat);

            GameObject stickyPlat = PlaceGimmick(stickyMovingPlatform, "StickyMovingPlatform_Sample", new Vector3(9f, 0.25f, 42f), Vector3.zero, "13. Sticky Platform\n(Physical Grip)", new Vector3(-4.5f, -0.19f, 0f));
            if (stickyPlat != null)
            {
                stickyPlat.GetComponent<StickyMovingPlatform>().moveOffset = new Vector3(4.5f, 1.5f, 0f);
            }
            CreateRamp("Ramp_StickyPlatform", new Vector3(9f, 0f, 38.0f), new Vector3(9f, 0.43f, 40.2f), 3.2f, assets.rampMat);

            EditorSceneManager.SaveScene(scene, SampleScenePath);
        }

        private static GameObject CreateRamp(string name, Vector3 lowPoint, Vector3 highPoint, float width, Material mat)
        {
            Vector3 diff = highPoint - lowPoint;
            float length = diff.magnitude;
            if (length < 0.01f) return null;

            float thickness = 0.2f;
            GameObject ramp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ramp.name = name;
            ramp.transform.position = (lowPoint + highPoint) * 0.5f - Vector3.up * (thickness * 0.5f);
            ramp.transform.rotation = Quaternion.LookRotation(diff.normalized, Vector3.up);
            ramp.transform.localScale = new Vector3(width, thickness, length);
            if (mat != null) ramp.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return ramp;
        }

        private static GameObject CreatePhysicsCube(string name, Vector3 pos, PhysicsMaterial physMat, Material renderMat, AudioClip impactClip, float mass = 1.0f, bool lockTilt = false)
        {
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = name;
            cube.transform.position = pos;
            cube.transform.localScale = Vector3.one;

            if (renderMat != null) cube.GetComponent<MeshRenderer>().sharedMaterial = renderMat;
            if (physMat != null) cube.GetComponent<Collider>().sharedMaterial = physMat;

            Rigidbody rb = cube.AddComponent<Rigidbody>();
            rb.mass = mass;
            rb.linearDamping = 0f;
            if (lockTilt)
            {
                rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
            }

            if (impactClip != null)
            {
                DynamicImpactAudio impactAudio = cube.AddComponent<DynamicImpactAudio>();
                impactAudio.impactClip = impactClip;
            }
            return cube;
        }

        private static GameObject PlaceGimmick(GameObject prefab, string instanceName, Vector3 pos, Vector3 euler, string labelText, Vector3 labelOffset)
        {
            if (prefab == null) return null;
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instance.name = instanceName;
            instance.transform.position = pos;
            instance.transform.eulerAngles = euler;

            CreateWorldLabel(labelText, pos + labelOffset);
            return instance;
        }

        private static void CreateWall(string name, Vector3 pos, Vector3 scale, Material mat)
        {
            GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = name;
            wall.transform.position = pos;
            wall.transform.localScale = scale;
            wall.GetComponent<MeshRenderer>().sharedMaterial = mat;
        }

        private static void CreateWorldLabel(string text, Vector3 pos)
        {
            GameObject labelGo = new GameObject("Label_" + text.Replace("\n", " "));
            labelGo.transform.position = pos;
            labelGo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

            TextMeshPro tmp = labelGo.AddComponent<TextMeshPro>();
            tmp.text = text;
            tmp.fontSize = 4.2f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.rectTransform.sizeDelta = new Vector2(6.5f, 2.5f);
        }

        // ------------------------------------------------------------------
        // Manual Screenshot Capture & Scene Shortcut
        // ------------------------------------------------------------------

        [MenuItem("Tools/Marble Gimmicks/Open Showcase Scene")]
        public static void OpenShowcaseSceneMenu()
        {
            if (!File.Exists(SampleScenePath))
            {
                BuildAll();
            }
            EditorSceneManager.OpenScene(SampleScenePath, OpenSceneMode.Single);
        }

        [MenuItem("Tools/Marble Gimmicks/Capture Manual Screenshots")]
        public static void CaptureManualScreenshots()
        {
            BuildAll();
            EditorSceneManager.OpenScene(SampleScenePath, OpenSceneMode.Single);

            string outDir = Path.Combine(Directory.GetCurrentDirectory(), "docs", "images", "gimmicks");
            if (!Directory.Exists(outDir)) Directory.CreateDirectory(outDir);

            GameObject camGo = new GameObject("TempManualCaptureCamera");
            Camera cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.11f, 0.13f, 0.17f, 1f);
            cam.fieldOfView = 55f;
            var urpCamType = System.Type.GetType("UnityEngine.Rendering.Universal.UniversalAdditionalCameraData, Unity.RenderPipelines.Universal.Runtime");
            if (urpCamType != null) camGo.AddComponent(urpCamType);

            try
            {
                // 全体俯瞰
                RenderCameraToPng(cam, new Vector3(0f, 30f, -20f), Quaternion.Euler(43f, 0f, 0f),
                    Path.Combine(outDir, "gimmick_overview.png"), 1280, 720);

                // 物理マテリアル比較キューブ
                RenderCameraToPng(cam, new Vector3(0f, 3.8f, -6.5f), Quaternion.Euler(30f, 0f, 0f),
                    Path.Combine(outDir, "gimmick_12_physics_cubes.png"), 1280, 720);

                // 1. SpeedBooster
                RenderCameraToPng(cam, new Vector3(-6.2f, 4.2f, -3.2f), Quaternion.Euler(32f, -24f, 0f),
                    Path.Combine(outDir, "gimmick_01_speed_booster.png"), 1280, 720);

                // 2. SlipZone + Compare Cube
                RenderCameraToPng(cam, new Vector3(-11.4f, 5.5f, 2.5f), Quaternion.Euler(32f, 0f, 0f),
                    Path.Combine(outDir, "gimmick_02_slip_zone.png"), 1280, 720);

                // 3. StickyTrap
                RenderCameraToPng(cam, new Vector3(-6.2f, 4.2f, 19.0f), Quaternion.Euler(35f, -24f, 0f),
                    Path.Combine(outDir, "gimmick_03_sticky_trap.png"), 1280, 720);

                // 4. ConveyorBelt（スライス位置を更新してスラットを見やすく配置）
                GameObject beltGo = GameObject.Find("ConveyorBelt_Sample");
                if (beltGo != null)
                {
                    var belt = beltGo.GetComponent<ConveyorBelt>();
                    if (belt != null) belt.ApplySlatPose(0f);
                }
                RenderCameraToPng(cam, new Vector3(-5.0f, 4.5f, 28.5f), Quaternion.Euler(30f, -28f, 0f),
                    Path.Combine(outDir, "gimmick_04_conveyor_belt.png"), 1280, 720);

                // 5. RollerConveyor
                RenderCameraToPng(cam, new Vector3(-5.0f, 4.5f, 40.0f), Quaternion.Euler(30f, -28f, 0f),
                    Path.Combine(outDir, "gimmick_05_roller_conveyor.png"), 1280, 720);

                // 6. Trampoline
                RenderCameraToPng(cam, new Vector3(3.4f, 3.8f, 0.8f), Quaternion.Euler(28f, -32f, 0f),
                    Path.Combine(outDir, "gimmick_06_trampoline.png"), 1280, 720);

                // 7. SlidingDoor（半開きポーズで撮影し元に戻す）
                GameObject doorGo = GameObject.Find("SlidingDoor_Timer");
                Vector3 leftOrig = Vector3.zero, rightOrig = Vector3.zero;
                SlidingDoor doorComp = doorGo != null ? doorGo.GetComponent<SlidingDoor>() : null;
                if (doorComp != null && doorComp.leftDoor != null && doorComp.rightDoor != null)
                {
                    leftOrig = doorComp.leftDoor.localPosition;
                    rightOrig = doorComp.rightDoor.localPosition;
                    doorComp.leftDoor.localPosition = leftOrig + Vector3.left * 0.65f;
                    doorComp.rightDoor.localPosition = rightOrig + Vector3.right * 0.65f;
                }
                RenderCameraToPng(cam, new Vector3(3.2f, 3.8f, 11.0f), Quaternion.Euler(24f, -22f, 0f),
                    Path.Combine(outDir, "gimmick_07_sliding_door.png"), 1280, 720);
                if (doorComp != null && doorComp.leftDoor != null && doorComp.rightDoor != null)
                {
                    doorComp.leftDoor.localPosition = leftOrig;
                    doorComp.rightDoor.localPosition = rightOrig;
                }

                // 9. StickyZone
                RenderCameraToPng(cam, new Vector3(3.5f, 4.8f, 32.5f), Quaternion.Euler(34f, -22f, 0f),
                    Path.Combine(outDir, "gimmick_08_sticky_zone.png"), 1280, 720);

                // 10. SpinningSweeper（少し回転させて撮影し戻す）
                GameObject sweeperGo = GameObject.Find("SpinningSweeper_Sample");
                Quaternion sweeperRot = sweeperGo != null ? sweeperGo.transform.rotation : Quaternion.identity;
                if (sweeperGo != null) sweeperGo.transform.rotation = Quaternion.Euler(0f, 38f, 0f);
                RenderCameraToPng(cam, new Vector3(5.5f, 4.8f, 0.2f), Quaternion.Euler(32f, 28f, 0f),
                    Path.Combine(outDir, "gimmick_09_spinning_sweeper.png"), 1280, 720);
                if (sweeperGo != null) sweeperGo.transform.rotation = sweeperRot;

                // 11. MovingPlatform
                RenderCameraToPng(cam, new Vector3(4.5f, 5.2f, 12.0f), Quaternion.Euler(28f, 32f, 0f),
                    Path.Combine(outDir, "gimmick_10_moving_platform.png"), 1280, 720);

                // 13. StickyMovingPlatform
                RenderCameraToPng(cam, new Vector3(4.8f, 4.8f, 36.2f), Quaternion.Euler(30f, 30f, 0f),
                    Path.Combine(outDir, "gimmick_11_sticky_moving_platform.png"), 1280, 720);
            }
            finally
            {
                Object.DestroyImmediate(camGo);
            }

            Debug.Log("[MarbleGimmickBuilder] Captured all gimmick screenshots to: " + outDir);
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
