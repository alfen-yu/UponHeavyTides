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
        [SerializeField] private float punchDamage = 5f;
        [SerializeField] private float kickDamage = 10f;
        [SerializeField] private float powerStrikeDamage = 15f;
        [SerializeField] private float basicHitChance = 0.5f;
        [SerializeField] private float attackCooldown = 0.55f;

        [Header("Dodge Roll")]
        [SerializeField] private float rollDistance = 6.0f;
        [SerializeField] private float rollDuration = 0.35f;
        [SerializeField] private float rollCooldown = 1.0f;

        [Header("Shield Visual")]
        [SerializeField] private Texture2D shieldTexture;

        [Header("Audio")]
        [SerializeField] private AudioClip rollSfx;
        [SerializeField] private AudioClip powerPunchSfx;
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
            if (PauseMenu.Instance != null && PauseMenu.Instance.IsPaused)
            {
                SetShieldActive(false);
                return;
            }
            if (UponHeavyTides.Notebook.NotebookView.Instance != null && UponHeavyTides.Notebook.NotebookView.Instance.IsOpen)
            {
                SetShieldActive(false);
                return;
            }
            if (UponHeavyTides.Level0.DialogueManager.Instance != null &&
                UponHeavyTides.Level0.DialogueManager.Instance.IsCharacterDialogueActive)
            {
                SetShieldActive(false);
                return;
            }

            var kb = Keyboard.current;
            var mouse = Mouse.current;

            bool wantShield = GameState.HasShellShield && !GameState.ShellShieldBroken &&
                              GameInput.ShieldHeld;
            SetShieldActive(wantShield);

            if (((mouse != null && mouse.rightButton.wasPressedThisFrame) || GameInput.PunchPressed) &&
                Time.time >= lastAttackTime + attackCooldown)
            {
                PerformAttack(punchDamage, "Punch", false, basicHitChance);
            }

            if (((mouse != null && mouse.leftButton.wasPressedThisFrame) || GameInput.KickPressed) &&
                Time.time >= lastAttackTime + attackCooldown)
            {
                PerformAttack(kickDamage, "Kick", false, basicHitChance);
            }

            if (GameInput.PowerStrikePressed &&
                GameState.HasPowerStrike && Time.time >= lastAttackTime + attackCooldown)
            {
                PerformAttack(powerStrikeDamage, "PowerStrike", true, basicHitChance);
            }

            bool scrollRolled = (mouse != null && Mathf.Abs(mouse.scroll.ReadValue().y) > 0.01f) || GameInput.RollPressed;
            if (scrollRolled && !IsRolling && Time.time >= lastRollTime + rollCooldown)
            {
                StartCoroutine(DodgeRollRoutine());
            }
        }

        public void ResetHealth()
        {
            CurrentHp = maxHp;
            OnStatsChanged?.Invoke();
        }

        public void Heal(float amount)
        {
            CurrentHp = Mathf.Min(maxHp, CurrentHp + amount);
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

        private void PerformAttack(float dmg, string animTrigger, bool isPowerPunch, float hitChance)
        {
            lastAttackTime = Time.time;
            TriggerAnimatorIfExists(animTrigger);

            if (isPowerPunch)
            {
                GameAudioManager.Instance?.PlaySFXClip(powerPunchSfx, 1.0f);
            }
            else
            {
                GameAudioManager.Instance?.PlayJumpSFX();
            }

            if (hitChance < 1f && UnityEngine.Random.value > hitChance)
            {
                return;
            }

            Vector3 origin = transform.position + Vector3.up * 1.0f;
            Vector3 hitCenter = origin + transform.forward * (punchRange * 0.55f);

            bool landedHit = false;
            Vector3 vfxPoint = hitCenter;
            Collider[] hits = Physics.OverlapSphere(hitCenter, punchRange * 0.72f);
            foreach (var col in hits)
            {
                if (col.transform.IsChildOf(transform) || col.gameObject == gameObject) continue;

                var mantis = col.GetComponentInParent<MantisShrimpBoss>();
                if (mantis != null && !mantis.IsDefeated)
                {
                    mantis.TakeDamage(dmg, transform.position);
                    landedHit = true;
                    vfxPoint = mantis.transform.position + Vector3.up * 1.1f;
                }

                var squid = col.GetComponentInParent<ColossalSquidBoss>();
                if (squid != null && !squid.IsDefeated)
                {
                    squid.TakeDamage(dmg, transform.position);
                    landedHit = true;
                    vfxPoint = squid.GetBodyCenterWorld();
                }

                var coral = col.GetComponentInParent<DestructibleCoral>();
                if (coral != null && !coral.IsShattered && isPowerPunch)
                {
                    coral.Shatter(transform.position, 1.1f);
                    landedHit = true;
                }
            }

            if (!landedHit)
            {
                var squid = FindFirstObjectByType<ColossalSquidBoss>();
                if (squid != null && !squid.IsDefeated)
                {
                    Vector3 sqCenter = squid.GetBodyCenterWorld();
                    float flatDist = Vector2.Distance(
                        new Vector2(transform.position.x, transform.position.z),
                        new Vector2(sqCenter.x, sqCenter.z)
                    );
                    float rootDist = Vector2.Distance(
                        new Vector2(transform.position.x, transform.position.z),
                        new Vector2(squid.transform.position.x, squid.transform.position.z)
                    );
                    if (Mathf.Min(flatDist, rootDist) <= 6.5f)
                    {
                        squid.TakeDamage(dmg, transform.position);
                        landedHit = true;
                        vfxPoint = sqCenter;
                    }
                }
            }

            if (landedHit)
            {
                SpawnStarImpactVFX(vfxPoint, isPowerPunch ? 1.35f : 0.95f);
            }
        }

        private IEnumerator DodgeRollRoutine()
        {
            IsRolling = true;
            lastRollTime = Time.time;
            lastDamageTime = Time.time;
            TriggerAnimatorIfExists("Roll");
            GameAudioManager.Instance?.PlaySFXClip(rollSfx, 0.9f);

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
            shieldVisual = GameObject.CreatePrimitive(PrimitiveType.Quad);
            shieldVisual.name = "Shield_v2_38_Hand";
            Destroy(shieldVisual.GetComponent<Collider>());

            Transform handBone = animator != null && animator.isHuman
                ? (animator.GetBoneTransform(HumanBodyBones.LeftLowerArm) ?? animator.GetBoneTransform(HumanBodyBones.LeftHand))
                : null;

            if (handBone != null)
            {
                shieldVisual.transform.SetParent(handBone, false);
                float parentScale = Mathf.Max(0.01f, handBone.lossyScale.x);
                float worldSize = 0.9f;
                shieldVisual.transform.localPosition = new Vector3(0.06f / parentScale, 0.14f / parentScale, 0.10f / parentScale);
                shieldVisual.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
                shieldVisual.transform.localScale = Vector3.one * (worldSize / parentScale);
            }
            else
            {
                shieldVisual.transform.SetParent(transform, false);
                shieldVisual.transform.localPosition = new Vector3(-0.45f, 0.9f, 0.45f);
                shieldVisual.transform.localRotation = Quaternion.identity;
                shieldVisual.transform.localScale = new Vector3(0.9f, 0.9f, 0.9f);
            }

            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit != null)
            {
                Material mat = new Material(urpLit);
                if (shieldTexture != null)
                {
                    mat.SetTexture("_BaseMap", shieldTexture);
                    mat.SetTexture("_EmissionMap", shieldTexture);
                    mat.SetFloat("_AlphaClip", 1f);
                    mat.SetFloat("_Cutoff", 0.3f);
                    mat.EnableKeyword("_ALPHATEST_ON");
                    mat.SetInt("_Cull", (int)UnityEngine.Rendering.CullMode.Off);
                    mat.SetColor("_BaseColor", Color.white);
                    mat.SetColor("_EmissionColor", new Color(0.55f, 0.85f, 1f) * 0.8f);
                    mat.EnableKeyword("_EMISSION");
                }
                else
                {
                    mat.SetColor("_BaseColor", new Color(1f, 0.8f, 0.25f, 0.85f));
                }
                shieldVisual.GetComponent<Renderer>().sharedMaterial = mat;
            }

            GameObject shieldLightObj = new GameObject("ShieldGlowLight");
            shieldLightObj.transform.SetParent(shieldVisual.transform, false);
            shieldLightObj.transform.localPosition = Vector3.zero;
            var shieldLight = shieldLightObj.AddComponent<Light>();
            shieldLight.type = LightType.Point;
            shieldLight.color = new Color(0.45f, 0.92f, 1f);
            shieldLight.intensity = 4.0f;
            shieldLight.range = 4.5f;
            shieldLight.shadows = LightShadows.None;

            shieldVisual.SetActive(false);
        }

        private void SpawnStarImpactVFX(Vector3 position, float scale)
        {
            GameObject vfxObj = new GameObject("PowerStrikeStarVFX");
            vfxObj.transform.position = position;

            var ps = vfxObj.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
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
