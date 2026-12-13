using System;
using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using UponHeavyTides.Core;
using UponHeavyTides.Player;

namespace UponHeavyTides.Level2
{
    public class MantisShrimpBoss : MonoBehaviour
    {
        public enum BossState
        {
            IdlePatrol,
            Chase,
            Strafe,
            WindupPunch,
            LungePunch,
            Recover,
            Defeated
        }

        [Header("Stats")]
        [SerializeField] private float maxHp = 120f;
        [SerializeField] private float moveSpeed = 5.4f;
        [SerializeField] private float engageRange = 24f;
        [SerializeField] private float stopDistance = 3.2f;
        [SerializeField] private float punchRange = 4.2f;
        [SerializeField] private float punchDamage = 34f;
        [SerializeField] private float punchCooldown = 2.6f;
        [SerializeField] private float punchWindupTime = 0.65f;
        [SerializeField] private float coralShatterRadius = 5.5f;

        [Header("Choice Tracking")]
        [SerializeField] private Transform schoolOfFishTransform;
        [SerializeField] private float schoolDangerRadius = 15f;

        [Header("Audio")]
        [SerializeField] private AudioClip punchImpactSfx;

        public float MaxHp => maxHp;
        public float CurrentHp { get; private set; }
        public bool IsDefeated => state == BossState.Defeated;
        public BossState CurrentState => state;

        public event Action<float, float> OnHealthChanged;
        public event Action<bool> OnDefeated;

        private BossState state = BossState.IdlePatrol;
        private Transform playerTransform;
        private NavMeshAgent agent;
        private float lastPunchTime = -10f;
        private float stateTimer = 0f;
        private float strafeDirection = 1f;
        private bool isCombatActive = false;
        private Renderer[] bodyRenderers;
        private Color originalTint = Color.white;
        private Vector3 windupStartPos;
        private Vector3 lungeTargetPos;

        private void Awake()
        {
            CurrentHp = maxHp;
            agent = GetComponent<NavMeshAgent>();
            if (agent != null) agent.stoppingDistance = stopDistance;
            bodyRenderers = GetComponentsInChildren<Renderer>(true);
        }

        private void Start()
        {
            if (PlayerMovement.Instance != null)
            {
                playerTransform = PlayerMovement.Instance.transform;
            }
            else
            {
                var p = GameObject.FindGameObjectWithTag("Player");
                if (p != null) playerTransform = p.transform;
            }
        }

        public void ActivateBoss()
        {
            isCombatActive = true;
            if (state == BossState.IdlePatrol)
            {
                state = BossState.Chase;
            }
        }

        public void SetSchoolReference(Transform school)
        {
            schoolOfFishTransform = school;
        }

        private void Update()
        {
            if (state == BossState.Defeated || !isCombatActive || playerTransform == null) return;

            if (UponHeavyTides.Level0.DialogueManager.Instance != null &&
                UponHeavyTides.Level0.DialogueManager.Instance.IsDialogueActive)
            {
                StopMoving();
                return;
            }

            float distToPlayer = Vector3.Distance(transform.position, playerTransform.position);

            switch (state)
            {
                case BossState.IdlePatrol:
                    if (distToPlayer <= engageRange) state = BossState.Chase;
                    break;

                case BossState.Chase:
                    FaceTarget(playerTransform.position, 0f);
                    if (distToPlayer > stopDistance)
                    {
                        MoveTowards(playerTransform.position, moveSpeed);
                    }
                    else
                    {
                        StopMoving();
                        if (Time.time >= lastPunchTime + punchCooldown)
                        {
                            StartWindup();
                        }
                        else
                        {
                            state = BossState.Strafe;
                            stateTimer = 1.1f;
                            strafeDirection = -strafeDirection;
                        }
                    }
                    break;

                case BossState.Strafe:
                    FaceTarget(playerTransform.position, 0f);
                    Vector3 sideDir = Vector3.Cross(Vector3.up, (playerTransform.position - transform.position).normalized) * strafeDirection;
                    float bobY = Mathf.Abs(Mathf.Sin(Time.time * 8f)) * 0.25f;
                    Vector3 nextPos = transform.position + sideDir * (moveSpeed * 0.7f * Time.deltaTime);
                    nextPos.y = bobY;
                    transform.position = nextPos;

                    stateTimer -= Time.deltaTime;
                    if (distToPlayer > stopDistance + 1.8f)
                    {
                        state = BossState.Chase;
                    }
                    else if (stateTimer <= 0f && Time.time >= lastPunchTime + punchCooldown)
                    {
                        StartWindup();
                    }
                    break;

                case BossState.WindupPunch:
                    FaceTarget(playerTransform.position, -18f);
                    stateTimer -= Time.deltaTime;
                    float coilT = 1f - Mathf.Clamp01(stateTimer / punchWindupTime);
                    Vector3 backOffset = -transform.forward * (0.8f * coilT);
                    transform.position = new Vector3(windupStartPos.x + backOffset.x, 0.25f * coilT, windupStartPos.z + backOffset.z);

                    if (stateTimer <= 0f)
                    {
                        state = BossState.LungePunch;
                        stateTimer = 0.18f;
                        Vector3 toPlayer = playerTransform.position - transform.position;
                        toPlayer.y = 0f;
                        lungeTargetPos = transform.position + toPlayer.normalized * Mathf.Min(2.4f, Mathf.Max(0.8f, distToPlayer - 1.6f));
                        lungeTargetPos.y = 0f;
                    }
                    break;

                case BossState.LungePunch:
                    FaceTarget(playerTransform.position, 14f);
                    transform.position = Vector3.MoveTowards(transform.position, lungeTargetPos, 18f * Time.deltaTime);
                    stateTimer -= Time.deltaTime;
                    if (stateTimer <= 0f)
                    {
                        ExecuteCavitationPunch();
                        state = BossState.Recover;
                        stateTimer = 0.85f;
                    }
                    break;

                case BossState.Recover:
                    FaceTarget(playerTransform.position, 0f);
                    stateTimer -= Time.deltaTime;
                    if (stateTimer <= 0f)
                    {
                        state = BossState.Chase;
                    }
                    break;
            }
        }

        private void StartWindup()
        {
            state = BossState.WindupPunch;
            stateTimer = punchWindupTime;
            windupStartPos = transform.position;
            StopMoving();
            SetTelegraphGlow(true);
        }

        private void MoveTowards(Vector3 targetPos, float speed)
        {
            if (agent != null && agent.isActiveAndEnabled && agent.isOnNavMesh)
            {
                agent.speed = speed;
                agent.SetDestination(targetPos);
            }
            else
            {
                Vector3 dir = targetPos - transform.position;
                dir.y = 0f;
                if (dir.sqrMagnitude > 0.01f)
                {
                    Vector3 step = dir.normalized * (speed * Time.deltaTime);
                    step.y = 0f;
                    transform.position += step;
                }
            }
        }

        private void StopMoving()
        {
            if (agent != null && agent.isActiveAndEnabled && agent.isOnNavMesh)
            {
                agent.ResetPath();
            }
        }

        private void FaceTarget(Vector3 targetPos, float pitchDegrees)
        {
            Vector3 dir = targetPos - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.01f)
            {
                Quaternion rot = Quaternion.LookRotation(dir.normalized) * Quaternion.Euler(pitchDegrees, 0f, 0f);
                transform.rotation = Quaternion.Slerp(transform.rotation, rot, 12f * Time.deltaTime);
            }
        }

        private void ExecuteCavitationPunch()
        {
            lastPunchTime = Time.time;
            SetTelegraphGlow(false);
            GameAudioManager.Instance?.PlaySFXClip(punchImpactSfx, 1f);

            Vector3 punchCenter = transform.position + transform.forward * 2.2f + Vector3.up * 0.8f;
            SpawnPunchShockwaveVFX(punchCenter);

            Collider[] hitCols = Physics.OverlapSphere(punchCenter, coralShatterRadius);
            foreach (var col in hitCols)
            {
                var coral = col.GetComponentInParent<DestructibleCoral>();
                if (coral != null && !coral.IsShattered)
                {
                    coral.Shatter(punchCenter, 1.35f);
                }
            }

            if (playerTransform != null)
            {
                float dist = Vector3.Distance(transform.position, playerTransform.position);
                if (dist <= punchRange + 0.8f)
                {
                    var combat = playerTransform.GetComponent<PlayerCombat>();
                    if (combat != null)
                    {
                        combat.TakeDamage(punchDamage, transform.position, false);
                    }
                }
            }
        }

        public void TakeDamage(float amount, Vector3 hitOrigin)
        {
            if (state == BossState.Defeated) return;

            CurrentHp = Mathf.Max(0f, CurrentHp - amount);
            OnHealthChanged?.Invoke(CurrentHp, maxHp);
            StartCoroutine(FlashHitRoutine());

            if (CurrentHp <= 0f)
            {
                DefeatBoss(hitOrigin);
            }
        }

        private void DefeatBoss(Vector3 hitOrigin)
        {
            state = BossState.Defeated;
            SetTelegraphGlow(false);
            StopMoving();
            if (agent != null) agent.enabled = false;

            bool protectedSchool = true;
            if (schoolOfFishTransform != null)
            {
                float distToSchool = Vector3.Distance(transform.position, schoolOfFishTransform.position);
                protectedSchool = distToSchool > schoolDangerRadius;
            }
            GameState.ProtectedSchoolOfFish = protectedSchool;

            EnableRagdollDefeat(hitOrigin);
            OnDefeated?.Invoke(protectedSchool);
        }

        private void EnableRagdollDefeat(Vector3 hitOrigin)
        {
            var mainCol = GetComponent<Collider>();
            if (mainCol == null)
            {
                var box = gameObject.AddComponent<BoxCollider>();
                box.size = new Vector3(1.8f, 1.0f, 2.6f);
                box.center = new Vector3(0f, 0.5f, 0f);
            }

            var rb = GetComponent<Rigidbody>();
            if (rb == null) rb = gameObject.AddComponent<Rigidbody>();
            rb.isKinematic = false;
            rb.useGravity = true;
            rb.mass = 6f;
            rb.linearDamping = 0.85f;
            rb.angularDamping = 0.65f;
            rb.constraints = RigidbodyConstraints.None;

            Vector3 knockDir = (transform.position - hitOrigin);
            knockDir.y = 0f;
            if (knockDir.sqrMagnitude < 0.01f) knockDir = -transform.forward;
            knockDir.Normalize();

            rb.AddForce((knockDir * 5.5f + Vector3.up * 6.5f), ForceMode.Impulse);
            rb.AddTorque(new Vector3(6f, 2f, 9f), ForceMode.Impulse);
        }

        private void SetTelegraphGlow(bool active)
        {
            if (bodyRenderers == null) return;
            Color emit = active ? new Color(1f, 0.35f, 0.05f) * 1.6f : Color.black;
            foreach (var r in bodyRenderers)
            {
                if (r == null || r.material == null) continue;
                if (r.material.HasProperty("_EmissionColor"))
                {
                    r.material.SetColor("_EmissionColor", emit);
                    if (active) r.material.EnableKeyword("_EMISSION");
                }
            }
        }

        private IEnumerator FlashHitRoutine()
        {
            if (bodyRenderers == null) yield break;
            foreach (var r in bodyRenderers)
            {
                if (r != null && r.material != null && r.material.HasProperty("_BaseColor"))
                {
                    originalTint = r.material.GetColor("_BaseColor");
                    r.material.SetColor("_BaseColor", new Color(1f, 0.45f, 0.45f));
                }
            }
            yield return new WaitForSeconds(0.12f);
            foreach (var r in bodyRenderers)
            {
                if (r != null && r.material != null && r.material.HasProperty("_BaseColor"))
                {
                    r.material.SetColor("_BaseColor", originalTint);
                }
            }
        }

        private void SpawnPunchShockwaveVFX(Vector3 center)
        {
            GameObject vfxObj = new GameObject("MantisPunchShockwave");
            vfxObj.transform.position = center;
            var ps = vfxObj.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.duration = 0.4f;
            main.loop = false;
            main.startLifetime = 0.45f;
            main.startSpeed = new ParticleSystem.MinMaxCurve(6f, 14f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.2f, 0.55f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.55f, 0.1f), new Color(1f, 0.9f, 0.35f));
            main.stopAction = ParticleSystemStopAction.Destroy;

            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 38) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.4f;
            ps.Play();
        }
    }
}
