using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UponHeavyTides.Core;
using UponHeavyTides.Player;

namespace UponHeavyTides.Level2
{
    public class ColossalSquidBoss : MonoBehaviour
    {
        public enum SquidState
        {
            Dormant,
            Intro,
            Stalk,
            TentacleWindup,
            TentacleSlam,
            BlindedStunned,
            Defeated
        }

        [Header("Stats")]
        [SerializeField] private float maxHp = 260f;
        [SerializeField] private float moveSpeed = 3.8f;
        [SerializeField] private float attackRange = 8.5f;
        [SerializeField] private float tentacleDamage = 28f;
        [SerializeField] private float attackCooldown = 3.4f;
        [SerializeField] private float windupDuration = 1.0f;

        [Header("Allies")]
        [SerializeField] private Transform crabCompanion;
        [SerializeField] private Transform hermitCrabAlly;
        [SerializeField] private Transform schoolOfFishAlly;

        [Header("Audio")]
        [SerializeField] private AudioClip tentacleSlamSfx;
        [SerializeField] private AudioClip blindRoarSfx;
        [SerializeField] private AudioClip crabDeathSfx;

        public float MaxHp => maxHp;
        public float CurrentHp { get; private set; }
        public bool IsDefeated => state == SquidState.Defeated;
        public bool IsBlinded => state == SquidState.BlindedStunned;

        public event Action<float, float> OnHealthChanged;
        public event Action OnCrabSacrificed;
        public event Action OnSchoolDistraction;
        public event Action OnDefeated;

        private SquidState state = SquidState.Dormant;
        private Transform playerTransform;
        private float stateTimer = 0f;
        private float lastAttackTime = -10f;
        private bool crabSacrificed = false;
        private bool schoolDistracted = false;
        private float nextHermitAssistTime = 0f;
        private Vector3 baseScale;
        private readonly List<Transform> tentacleBones = new List<Transform>();
        private readonly List<Quaternion> tentacleBaseRotations = new List<Quaternion>();
        private Renderer[] bodyRenderers;

        private void Awake()
        {
            CurrentHp = maxHp;
            baseScale = transform.localScale;
            bodyRenderers = GetComponentsInChildren<Renderer>(true);
            CacheTentacleBones();
        }

        private void Start()
        {
            if (PlayerMovement.Instance != null)
            {
                playerTransform = PlayerMovement.Instance.transform;
            }
        }

        public void SetAllies(Transform crab, Transform hermit, Transform school)
        {
            crabCompanion = crab;
            hermitCrabAlly = hermit;
            schoolOfFishAlly = school;
        }

        public void BeginBossFight()
        {
            gameObject.SetActive(true);
            state = SquidState.Intro;
            stateTimer = 2.0f;
            ShatterArenaCoral(transform.position, 28f, 1.8f);
        }

        private void CacheTentacleBones()
        {
            tentacleBones.Clear();
            tentacleBaseRotations.Clear();
            foreach (var t in GetComponentsInChildren<Transform>(true))
            {
                if (t == transform) continue;
                string lower = t.name.ToLowerInvariant();
                if (lower.Contains("tentacle") || lower.Contains("arm") || lower.Contains("bone"))
                {
                    tentacleBones.Add(t);
                    tentacleBaseRotations.Add(t.localRotation);
                }
            }
        }

        private void Update()
        {
            if (state == SquidState.Dormant || state == SquidState.Defeated || playerTransform == null) return;

            AnimateTentacles();

            if (UponHeavyTides.Level0.DialogueManager.Instance != null &&
                UponHeavyTides.Level0.DialogueManager.Instance.IsDialogueActive)
            {
                return;
            }

            if (GameState.HasHelpedHermitCrab && hermitCrabAlly != null && Time.time >= nextHermitAssistTime)
            {
                nextHermitAssistTime = Time.time + 9f;
                TakeDamage(10f, hermitCrabAlly.position);
            }

            float distToPlayer = Vector3.Distance(transform.position, playerTransform.position);

            switch (state)
            {
                case SquidState.Intro:
                    stateTimer -= Time.deltaTime;
                    if (stateTimer <= 0f)
                    {
                        state = SquidState.Stalk;
                    }
                    break;

                case SquidState.Stalk:
                    FaceTarget(playerTransform.position);
                    if (distToPlayer > attackRange * 0.75f)
                    {
                        Vector3 dir = (playerTransform.position - transform.position);
                        dir.y = 0f;
                        transform.position += dir.normalized * (moveSpeed * Time.deltaTime);
                    }

                    if (distToPlayer <= attackRange && Time.time >= lastAttackTime + attackCooldown)
                    {
                        state = SquidState.TentacleWindup;
                        stateTimer = windupDuration;
                        SetEyeGlow(new Color(1f, 0.25f, 0.25f) * 1.8f);
                    }
                    break;

                case SquidState.TentacleWindup:
                    FaceTarget(playerTransform.position);
                    stateTimer -= Time.deltaTime;
                    if (stateTimer <= 0f)
                    {
                        ExecuteTentacleSlam();
                        state = SquidState.TentacleSlam;
                        stateTimer = 0.85f;
                    }
                    break;

                case SquidState.TentacleSlam:
                    stateTimer -= Time.deltaTime;
                    if (stateTimer <= 0f)
                    {
                        SetEyeGlow(Color.black);
                        state = SquidState.Stalk;
                    }
                    break;

                case SquidState.BlindedStunned:
                    stateTimer -= Time.deltaTime;
                    if (stateTimer <= 0f)
                    {
                        SetEyeGlow(Color.black);
                        state = SquidState.Stalk;
                    }
                    break;
            }
        }

        private void AnimateTentacles()
        {
            float freq = state == SquidState.BlindedStunned ? 7.5f : (state == SquidState.TentacleWindup ? 5.0f : 2.2f);
            float amp = state == SquidState.TentacleSlam ? 24f : (state == SquidState.BlindedStunned ? 18f : 10f);

            for (int i = 0; i < tentacleBones.Count; i++)
            {
                if (tentacleBones[i] == null) continue;
                float phase = i * 0.65f;
                float angleX = Mathf.Sin(Time.time * freq + phase) * amp;
                float angleZ = Mathf.Cos(Time.time * freq * 0.8f + phase) * (amp * 0.6f);
                tentacleBones[i].localRotation = tentacleBaseRotations[i] * Quaternion.Euler(angleX, 0f, angleZ);
            }
        }

        private void FaceTarget(Vector3 targetPos)
        {
            Vector3 dir = targetPos - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.01f)
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir.normalized), 5f * Time.deltaTime);
            }
        }

        private void ExecuteTentacleSlam()
        {
            lastAttackTime = Time.time;
            GameAudioManager.Instance?.PlaySFXClip(tentacleSlamSfx, 1f);

            Vector3 slamCenter = transform.position + transform.forward * (attackRange * 0.65f);
            ShatterArenaCoral(slamCenter, 7.5f, 1.5f);
            SpawnSlamShockwave(slamCenter);

            if (playerTransform != null && Vector3.Distance(slamCenter, playerTransform.position) <= 5.5f)
            {
                var combat = playerTransform.GetComponent<PlayerCombat>();
                if (combat != null)
                {
                    combat.TakeDamage(tentacleDamage, slamCenter, true);
                }
            }
        }

        public void ApplyLightBlind(float duration)
        {
            if (state == SquidState.Defeated || state == SquidState.Dormant) return;
            state = SquidState.BlindedStunned;
            stateTimer = duration;
            SetEyeGlow(new Color(0.5f, 0.95f, 1f) * 2.2f);
            GameAudioManager.Instance?.PlaySFXClip(blindRoarSfx, 0.9f);
        }

        public void TakeDamage(float amount, Vector3 hitOrigin)
        {
            if (state == SquidState.Defeated || state == SquidState.Dormant) return;

            float mult = state == SquidState.BlindedStunned ? 1.6f : 1f;
            CurrentHp = Mathf.Max(0f, CurrentHp - amount * mult);
            OnHealthChanged?.Invoke(CurrentHp, maxHp);

            if (!schoolDistracted && GameState.ProtectedSchoolOfFish && CurrentHp <= maxHp * 0.68f)
            {
                schoolDistracted = true;
                ApplyLightBlind(3.5f);
                OnSchoolDistraction?.Invoke();
            }

            if (!crabSacrificed && CurrentHp <= maxHp * 0.45f)
            {
                crabSacrificed = true;
                TriggerCrabSacrifice();
            }

            if (CurrentHp <= 0f)
            {
                DefeatSquid();
            }
        }

        private void TriggerCrabSacrifice()
        {
            if (crabCompanion != null)
            {
                var comp = crabCompanion.GetComponent<UponHeavyTides.AI.Companion>();
                if (comp != null) comp.enabled = false;
                var nav = crabCompanion.GetComponent<UnityEngine.AI.NavMeshAgent>();
                if (nav != null) nav.enabled = false;

                Vector3 deathPos = crabCompanion.position;
                GameAudioManager.Instance?.PlaySFXClip(crabDeathSfx, 1f);

                var col = crabCompanion.GetComponent<Collider>();
                if (col == null)
                {
                    var sc = crabCompanion.gameObject.AddComponent<SphereCollider>();
                    sc.radius = 0.45f;
                }
                var rb = crabCompanion.GetComponent<Rigidbody>();
                if (rb == null) rb = crabCompanion.gameObject.AddComponent<Rigidbody>();
                rb.isKinematic = false;
                rb.useGravity = true;
                rb.mass = 1.5f;
                rb.linearDamping = 1.0f;
                rb.AddForce((Vector3.up * 0.7f - transform.forward * 0.6f) * 6.5f, ForceMode.Impulse);
                rb.AddTorque(UnityEngine.Random.insideUnitSphere * 9f, ForceMode.Impulse);

                SpawnBloodSplatterVFX(deathPos + Vector3.up * 0.35f);
            }

            OnCrabSacrificed?.Invoke();
        }

        private void SpawnBloodSplatterVFX(Vector3 center)
        {
            GameObject psObj = new GameObject("CrabBloodSplatterVFX");
            psObj.transform.position = center;

            var ps = psObj.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.duration = 1.2f;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 2.0f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(3.0f, 8.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.34f);
            main.gravityModifier = 0.65f;
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.72f, 0.04f, 0.08f, 0.95f),
                new Color(0.45f, 0.02f, 0.12f, 0.95f)
            );
            main.maxParticles = 85;
            main.stopAction = ParticleSystemStopAction.Destroy;

            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[]
            {
                new ParticleSystem.Burst(0f, 55),
                new ParticleSystem.Burst(0.15f, 25)
            });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.35f;

            var collision = ps.collision;
            collision.enabled = true;
            collision.type = ParticleSystemCollisionType.World;
            collision.bounce = 0.15f;
            collision.dampen = 0.75f;

            var rend = psObj.GetComponent<ParticleSystemRenderer>();
            if (rend != null)
            {
                Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
                if (sh == null) sh = Shader.Find("Particles/Standard Unlit");
                if (sh != null)
                {
                    Material mat = new Material(sh);
                    mat.SetColor("_BaseColor", new Color(0.7f, 0.04f, 0.08f, 0.95f));
                    rend.sharedMaterial = mat;
                }
            }
            ps.Play();

            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit != null)
            {
                Material poolMat = new Material(urpLit);
                poolMat.SetColor("_BaseColor", new Color(0.48f, 0.03f, 0.06f, 0.9f));
                poolMat.SetFloat("_Smoothness", 0.75f);

                for (int i = 0; i < 6; i++)
                {
                    GameObject drop = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    drop.name = $"BloodSplatterPool_{i}";
                    Destroy(drop.GetComponent<Collider>());
                    Vector2 off = UnityEngine.Random.insideUnitCircle * (i == 0 ? 0.1f : 1.6f);
                    float r = i == 0 ? 1.5f : UnityEngine.Random.Range(0.35f, 0.85f);
                    drop.transform.position = new Vector3(center.x + off.x, 0.04f, center.z + off.y);
                    drop.transform.localScale = new Vector3(r, 0.02f, r * UnityEngine.Random.Range(0.8f, 1.25f));
                    drop.GetComponent<Renderer>().sharedMaterial = poolMat;
                }
            }
        }

        private void ShatterArenaCoral(Vector3 origin, float radius, float forceMultiplier)
        {
            Collider[] cols = Physics.OverlapSphere(origin, radius);
            foreach (var c in cols)
            {
                var coral = c.GetComponentInParent<DestructibleCoral>();
                if (coral != null && !coral.IsShattered)
                {
                    coral.Shatter(origin, forceMultiplier);
                }
            }
        }

        private void SpawnSlamShockwave(Vector3 center)
        {
            GameObject psObj = new GameObject("SquidSlamShockwave");
            psObj.transform.position = center;
            var ps = psObj.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.duration = 0.5f;
            main.loop = false;
            main.startLifetime = 0.55f;
            main.startSpeed = new ParticleSystem.MinMaxCurve(5f, 12f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.25f, 0.65f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.2f, 0.85f, 1f), new Color(0.7f, 0.25f, 1f));
            main.stopAction = ParticleSystemStopAction.Destroy;
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 40) });
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.8f;
            ps.Play();
        }

        private void SetEyeGlow(Color emit)
        {
            if (bodyRenderers == null) return;
            foreach (var r in bodyRenderers)
            {
                if (r == null || r.material == null) continue;
                if (r.material.HasProperty("_EmissionColor"))
                {
                    r.material.SetColor("_EmissionColor", emit);
                    if (emit != Color.black) r.material.EnableKeyword("_EMISSION");
                }
            }
        }

        private void DefeatSquid()
        {
            state = SquidState.Defeated;
            SetEyeGlow(Color.black);
            StartCoroutine(RetreatRoutine());
        }

        private IEnumerator RetreatRoutine()
        {
            float t = 0f;
            Vector3 startPos = transform.position;
            Vector3 endPos = startPos + new Vector3(0f, -8f, 22f);
            while (t < 2.2f)
            {
                t += Time.deltaTime;
                transform.position = Vector3.Lerp(startPos, endPos, t / 2.2f);
                transform.localScale = Vector3.Lerp(baseScale, baseScale * 0.4f, t / 2.2f);
                yield return null;
            }
            gameObject.SetActive(false);
            OnDefeated?.Invoke();
        }
    }
}
