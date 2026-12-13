using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UponHeavyTides.Core;

namespace UponHeavyTides.Level2
{
    public class PlayerCombat : MonoBehaviour
    {
        public static PlayerCombat Instance { get; private set; }

        [Header("Health")]
        [SerializeField] private float maxHp = 100f;
        [SerializeField] private float invulnDuration = 0.65f;

        [Header("Attacks")]
        [SerializeField] private float punchRange = 3.8f;
        [SerializeField] private float punchDamage = 20f;
        [SerializeField] private float kickDamage = 40f;
        [SerializeField] private float powerStrikeDamage = 45f;
        [SerializeField] private float attackCooldown = 0.55f;

        [Header("Dodge Roll")]
        [SerializeField] private float rollDistance = 6.0f;
        [SerializeField] private float rollDuration = 0.35f;
        [SerializeField] private float rollCooldown = 1.0f;

        [Header("Audio")]
        [SerializeField] private AudioClip punchSfx;
        [SerializeField] private AudioClip shieldBreakSfx;

        public float MaxHp => maxHp;
        public float CurrentHp { get; private set; }
        public bool IsShielding { get; private set; }
        public bool IsRolling { get; private set; }

        public event Action OnStatsChanged;
        public event Action OnPlayerDefeated;

        private float lastAttackTime = -10f;
        private float lastRollTime = -10f;
        private float lastDamageTime = -10f;
        private GameObject shieldVisual;
        private Animator animator;
        private CharacterController characterController;
        private Texture2D starTexture;

        private void Awake()
        {
            Instance = this;
            CurrentHp = maxHp;
            animator = GetComponentInChildren<Animator>();
            characterController = GetComponent<CharacterController>();
            CreateHandShieldVisual();
            starTexture = BuildStarTexture();
        }

        private void Update()
        {
            if (UponHeavyTides.Level0.DialogueManager.Instance != null &&
                UponHeavyTides.Level0.DialogueManager.Instance.IsDialogueActive)
            {
                SetShieldActive(false);
                return;
            }

            var kb = Keyboard.current;
            if (kb == null) return;

            bool wantShield = GameState.HasShellShield && !GameState.ShellShieldBroken &&
                              (kb.digit2Key.isPressed || kb.numpad2Key.isPressed);
            SetShieldActive(wantShield);

            if ((kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame) &&
                Time.time >= lastAttackTime + attackCooldown)
            {
                PerformAttack(punchDamage, "Punch", false);
            }

            if ((kb.digit5Key.wasPressedThisFrame || kb.numpad5Key.wasPressedThisFrame) &&
                Time.time >= lastAttackTime + attackCooldown)
            {
                PerformAttack(kickDamage, "Kick", false);
            }

            if ((kb.digit4Key.wasPressedThisFrame || kb.numpad4Key.wasPressedThisFrame) &&
                GameState.HasPowerStrike && Time.time >= lastAttackTime + attackCooldown)
            {
                PerformAttack(powerStrikeDamage, "PowerStrike", true);
            }

            if ((kb.digit3Key.wasPressedThisFrame || kb.numpad3Key.wasPressedThisFrame) &&
                !IsRolling && Time.time >= lastRollTime + rollCooldown)
            {
                StartCoroutine(DodgeRollRoutine());
            }
        }

        public void ResetHealth()
        {
            CurrentHp = maxHp;
            OnStatsChanged?.Invoke();
        }

        private void SetShieldActive(bool active)
        {
            IsShielding = active;
            if (shieldVisual != null && shieldVisual.activeSelf != active)
            {
                shieldVisual.SetActive(active);
            }
        }

        private void PerformAttack(float dmg, string animTrigger, bool spawnStars)
        {
            lastAttackTime = Time.time;
            TriggerAnimatorIfExists(animTrigger);
            GameAudioManager.Instance?.PlaySFXClip(punchSfx, spawnStars ? 1.0f : 0.8f);

            Vector3 origin = transform.position + Vector3.up * 1.0f;
            Vector3 hitCenter = origin + transform.forward * (punchRange * 0.55f);

            bool landedHit = false;
            Collider[] hits = Physics.OverlapSphere(hitCenter, punchRange * 0.72f);
            foreach (var col in hits)
            {
                if (col.transform.IsChildOf(transform) || col.gameObject == gameObject) continue;

                var mantis = col.GetComponentInParent<MantisShrimpBoss>();
                if (mantis != null && !mantis.IsDefeated)
                {
                    mantis.TakeDamage(dmg, transform.position);
                    landedHit = true;
                }

                var squid = col.GetComponentInParent<ColossalSquidBoss>();
                if (squid != null && !squid.IsDefeated)
                {
                    squid.TakeDamage(dmg, transform.position);
                    landedHit = true;
                }

                var coral = col.GetComponentInParent<DestructibleCoral>();
                if (coral != null && !coral.IsShattered && spawnStars)
                {
                    coral.Shatter(transform.position, 1.1f);
                    landedHit = true;
                }
            }

            if (spawnStars)
            {
                SpawnStarImpactVFX(landedHit ? hitCenter : origin + transform.forward * 1.4f, landedHit ? 1.3f : 0.85f);
            }
        }

        private IEnumerator DodgeRollRoutine()
        {
            IsRolling = true;
            lastRollTime = Time.time;
            lastDamageTime = Time.time;
            TriggerAnimatorIfExists("Roll");

            Vector3 dir = transform.forward;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f) dir = Vector3.forward;
            dir.Normalize();

            float speed = rollDistance / rollDuration;
            float elapsed = 0f;
            while (elapsed < rollDuration)
            {
                if (characterController != null && characterController.enabled)
                {
                    characterController.Move(dir * (speed * Time.deltaTime));
                }
                elapsed += Time.deltaTime;
                yield return null;
            }
            IsRolling = false;
        }

        private void TriggerAnimatorIfExists(string paramName)
        {
            if (animator == null) return;
            foreach (var p in animator.parameters)
            {
                if (p.name == paramName && p.type == AnimatorControllerParameterType.Trigger)
                {
                    animator.SetTrigger(paramName);
                    return;
                }
            }
        }

        public bool TryAbsorbTentacleHit(Vector3 hitOrigin)
        {
            if (GameState.HasShellShield && !GameState.ShellShieldBroken && IsShielding)
            {
                GameState.ShellShieldBroken = true;
                SetShieldActive(false);
                GameAudioManager.Instance?.PlaySFXClip(shieldBreakSfx, 1.0f);
                SpawnShellBreakVFX(transform.position + Vector3.up * 1.0f, hitOrigin);
                OnStatsChanged?.Invoke();
                return true;
            }
            return false;
        }

        public void TakeDamage(float amount, Vector3 hitOrigin, bool isTentacleAttack = false)
        {
            if (IsRolling || Time.time < lastDamageTime + invulnDuration) return;
            if (isTentacleAttack && TryAbsorbTentacleHit(hitOrigin))
            {
                lastDamageTime = Time.time;
                return;
            }

            lastDamageTime = Time.time;
            float finalDamage = IsShielding ? amount * 0.25f : amount;
            CurrentHp = Mathf.Max(0f, CurrentHp - finalDamage);
            OnStatsChanged?.Invoke();

            if (CurrentHp <= 0f)
            {
                OnPlayerDefeated?.Invoke();
            }
        }

        private void CreateHandShieldVisual()
        {
            shieldVisual = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            shieldVisual.name = "ShieldPlaceholderVisual";
            Destroy(shieldVisual.GetComponent<Collider>());

            Transform handBone = animator != null && animator.isHuman
                ? animator.GetBoneTransform(HumanBodyBones.LeftHand)
                : null;

            if (handBone != null)
            {
                shieldVisual.transform.SetParent(handBone, false);
                shieldVisual.transform.localPosition = new Vector3(0.06f, 0.04f, 0.08f);
                shieldVisual.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                shieldVisual.transform.localScale = new Vector3(0.55f, 0.06f, 0.55f);
            }
            else
            {
                shieldVisual.transform.SetParent(transform, false);
                shieldVisual.transform.localPosition = new Vector3(-0.45f, 0.9f, 0.45f);
                shieldVisual.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                shieldVisual.transform.localScale = new Vector3(0.6f, 0.06f, 0.6f);
            }

            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit != null)
            {
                Material mat = new Material(urpLit);
                mat.SetColor("_BaseColor", new Color(1f, 0.8f, 0.25f, 0.78f));
                mat.SetColor("_EmissionColor", new Color(1f, 0.72f, 0.15f) * 1.2f);
                mat.EnableKeyword("_EMISSION");
                shieldVisual.GetComponent<Renderer>().sharedMaterial = mat;
            }
            shieldVisual.SetActive(false);
        }

        private void SpawnStarImpactVFX(Vector3 position, float scale)
        {
            GameObject vfxObj = new GameObject("PowerStrikeStarVFX");
            vfxObj.transform.position = position;

            var ps = vfxObj.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.duration = 0.45f;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.28f, 0.55f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2.5f * scale, 7.5f * scale);
            main.startSize = new ParticleSystem.MinMaxCurve(0.22f * scale, 0.55f * scale);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.92f, 0.35f), new Color(0.3f, 0.95f, 1f));
            main.maxParticles = 32;
            main.stopAction = ParticleSystemStopAction.Destroy;

            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 22) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.25f;

            var rend = vfxObj.GetComponent<ParticleSystemRenderer>();
            if (rend != null)
            {
                Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
                if (sh == null) sh = Shader.Find("Particles/Standard Unlit");
                if (sh != null)
                {
                    Material mat = new Material(sh);
                    if (starTexture != null) mat.SetTexture("_BaseMap", starTexture);
                    mat.SetColor("_BaseColor", new Color(1f, 0.92f, 0.4f, 1f));
                    mat.SetFloat("_Surface", 1f);
                    mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                    mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One);
                    mat.renderQueue = 3100;
                    rend.sharedMaterial = mat;
                }
            }
            ps.Play();
        }

        private void SpawnShellBreakVFX(Vector3 center, Vector3 hitOrigin)
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            Material shardMat = urpLit != null ? new Material(urpLit) : null;
            if (shardMat != null)
            {
                shardMat.SetColor("_BaseColor", new Color(1f, 0.78f, 0.2f));
                shardMat.SetColor("_EmissionColor", new Color(1f, 0.65f, 0.1f) * 0.9f);
                shardMat.EnableKeyword("_EMISSION");
            }

            for (int i = 0; i < 10; i++)
            {
                GameObject shard = GameObject.CreatePrimitive(PrimitiveType.Cube);
                shard.name = $"ShellShard_{i}";
                shard.transform.position = center + UnityEngine.Random.insideUnitSphere * 0.45f;
                shard.transform.rotation = UnityEngine.Random.rotation;
                shard.transform.localScale = new Vector3(0.24f, 0.08f, 0.28f);
                if (shardMat != null) shard.GetComponent<Renderer>().sharedMaterial = shardMat;

                var rb = shard.AddComponent<Rigidbody>();
                rb.mass = 0.4f;
                rb.linearDamping = 1.0f;
                rb.AddExplosionForce(9f, hitOrigin, 6f, 1.5f, ForceMode.Impulse);
                rb.AddTorque(UnityEngine.Random.insideUnitSphere * 10f, ForceMode.Impulse);
                Destroy(shard, 8f);
            }
        }

        private static Texture2D BuildStarTexture()
        {
            int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float angle = Mathf.Atan2(dy, dx);
                    float rays = Mathf.Pow(Mathf.Abs(Mathf.Cos(angle * 2.5f)), 4f);
                    float core = Mathf.Clamp01(1f - dist * 1.4f);
                    float star = Mathf.Clamp01((1f - dist) * rays + core * 0.85f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, star));
                }
            }
            tex.Apply();
            return tex;
        }
    }
}
