using UnityEngine;

namespace RollaBallAfter.VFX
{
    /// <summary>
    /// Player のジャンプ噴射パーティクル（地面との物理衝突干渉付き）と
    /// 衝突速度に応じた着地リップル VFX を制御するコンポーネント。
    /// </summary>
    public class PlayerVFXController : MonoBehaviour
    {
        [Header("Jump Thruster Particle")]
        public ParticleSystem jumpThrusterParticles;
        public GameObject jumpThrusterPrefab;
        public LayerMask particleCollisionLayers = ~0;
        public int groundJumpParticleCount = 36;
        public int airJumpParticleCount = 48;
        public float thrusterSpawnOffsetY = -0.45f;
        public Color groundJumpColor = new Color(0.35f, 0.9f, 1.0f, 1.0f);
        public Color airJumpColor = new Color(1.0f, 0.72f, 0.25f, 1.0f);
        [Range(0f, 1f)]
        public float particleBounce = 0.45f;
        [Range(0f, 1f)]
        public float particleDampen = 0.25f;

        [Header("Landing Ripple VFX")]
        public GameObject landingRipplePrefab;
        public Material rippleFallbackMaterial;
        public float minRippleRadius = 1.6f;
        public float maxRippleRadius = 6.2f;
        public float minRippleDuration = 0.42f;
        public float maxRippleDuration = 0.88f;
        public float surfaceOffset = 0.03f;
        public Color lightLandColor = new Color(0.3f, 0.9f, 1.0f, 1.0f);
        public Color heavyLandColor = new Color(1.0f, 0.55f, 0.15f, 1.0f);

        private void Start()
        {
            EnsureThrusterInstance();
        }

        private void EnsureThrusterInstance()
        {
            if (jumpThrusterParticles != null)
            {
                ConfigureThrusterCollision(jumpThrusterParticles);
                return;
            }

            if (jumpThrusterPrefab != null)
            {
                GameObject instance = Instantiate(jumpThrusterPrefab, transform.position + Vector3.up * thrusterSpawnOffsetY, Quaternion.Euler(90f, 0f, 0f));
                instance.name = "JumpThrusterParticles";
                jumpThrusterParticles = instance.GetComponent<ParticleSystem>();
            }
            else
            {
                GameObject fallback = new GameObject("JumpThrusterParticles");
                fallback.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                jumpThrusterParticles = CreateDefaultThrusterSystem(fallback);
            }

            if (jumpThrusterParticles != null)
            {
                ConfigureThrusterCollision(jumpThrusterParticles);
            }
        }

        private void ConfigureThrusterCollision(ParticleSystem ps)
        {
            var main = ps.main;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var collision = ps.collision;
            collision.enabled = true;
            collision.type = ParticleSystemCollisionType.World;
            collision.mode = ParticleSystemCollisionMode.Collision3D;
            collision.bounce = particleBounce;
            collision.dampen = particleDampen;
            collision.lifetimeLoss = 0.1f;
            collision.radiusScale = 0.5f;
            collision.collidesWith = particleCollisionLayers;
            collision.quality = ParticleSystemCollisionQuality.High;
            collision.enableDynamicColliders = true;
        }

        private static ParticleSystem CreateDefaultThrusterSystem(GameObject target)
        {
            ParticleSystem ps = target.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.duration = 0.4f;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.65f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(6.0f, 11.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.28f);
            main.gravityModifier = 0.8f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = ps.emission;
            emission.enabled = false;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 26f;
            shape.radius = 0.18f;

            var renderer = target.GetComponent<ParticleSystemRenderer>();
            if (renderer != null)
            {
                renderer.renderMode = ParticleSystemRenderMode.Stretch;
                renderer.velocityScale = 0.08f;
                renderer.lengthScale = 1.6f;
                Shader shader = Shader.Find("RollaBall/JumpThrusterParticle");
                if (shader != null)
                {
                    renderer.sharedMaterial = new Material(shader);
                }
            }
            return ps;
        }

        public void PlayJumpThruster(Vector3 playerWorldPos, bool isAirJump)
        {
            EnsureThrusterInstance();
            if (jumpThrusterParticles == null) return;

            jumpThrusterParticles.transform.position = playerWorldPos + Vector3.up * thrusterSpawnOffsetY;
            jumpThrusterParticles.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

            var main = jumpThrusterParticles.main;
            Color baseCol = isAirJump ? airJumpColor : groundJumpColor;
            main.startColor = new ParticleSystem.MinMaxGradient(baseCol, Color.white);

            ConfigureThrusterCollision(jumpThrusterParticles);

            int count = isAirJump ? airJumpParticleCount : groundJumpParticleCount;
            jumpThrusterParticles.Emit(count);
        }

        public void PlayLandingRipple(Vector3 contactPoint, Vector3 surfaceNormal, float impactSpeed, float minVel, float heavyVel, float maxVel)
        {
            float norm = Mathf.Clamp01(Mathf.InverseLerp(minVel, maxVel, impactSpeed));
            bool isHeavy = impactSpeed >= heavyVel;

            float radius = Mathf.Lerp(minRippleRadius, maxRippleRadius, norm);
            float duration = Mathf.Lerp(minRippleDuration, maxRippleDuration, norm);
            float ringCount = isHeavy ? 3f : (norm > 0.35f ? 2f : 1f);
            Color color = Color.Lerp(
                lightLandColor,
                heavyLandColor,
                isHeavy ? Mathf.Lerp(0.65f, 1f, norm) : norm * 0.45f
            );
            float intensity = Mathf.Lerp(1.2f, 3.2f, norm);
            int sparks = Mathf.RoundToInt(Mathf.Lerp(8f, 32f, norm));

            Vector3 spawnPos = contactPoint + surfaceNormal * surfaceOffset;
            Quaternion spawnRot = Quaternion.FromToRotation(Vector3.up, surfaceNormal);

            LandingRippleEffect effect = SpawnRippleInstance(spawnPos, spawnRot);
            if (effect != null)
            {
                effect.Play(radius, duration, ringCount, color, intensity, sparks);
            }
        }

        private LandingRippleEffect SpawnRippleInstance(Vector3 pos, Quaternion rot)
        {
            if (landingRipplePrefab != null)
            {
                GameObject instance = Instantiate(landingRipplePrefab, pos, rot);
                LandingRippleEffect fx = instance.GetComponent<LandingRippleEffect>();
                if (fx == null) fx = instance.AddComponent<LandingRippleEffect>();
                return fx;
            }

            // Fallback runtime Quad creation if prefab isn't wired
            GameObject root = new GameObject("LandingRippleVFX_Instance");
            root.transform.SetPositionAndRotation(pos, rot);
            LandingRippleEffect effect = root.AddComponent<LandingRippleEffect>();

            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "RippleQuad";
            Destroy(quad.GetComponent<Collider>());
            quad.transform.SetParent(root.transform, false);
            quad.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            MeshRenderer mr = quad.GetComponent<MeshRenderer>();
            if (rippleFallbackMaterial != null)
            {
                mr.sharedMaterial = rippleFallbackMaterial;
            }
            else
            {
                Shader shader = Shader.Find("RollaBall/LandingRippleVFX");
                if (shader != null) mr.sharedMaterial = new Material(shader);
            }
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            effect.rippleQuadRenderer = mr;

            return effect;
        }

        private void OnDestroy()
        {
            if (jumpThrusterParticles != null && jumpThrusterParticles.transform.parent == null)
            {
                Destroy(jumpThrusterParticles.gameObject);
            }
        }
    }
}
