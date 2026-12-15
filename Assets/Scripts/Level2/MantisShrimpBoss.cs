using System;
using System.Collections;
using UnityEngine;
using UponHeavyTides.Core;
using UponHeavyTides.Player;

namespace UponHeavyTides.Level2
{
    public class MantisShrimpBoss : MonoBehaviour
    {
        public enum BossState
        {
            IdlePatrol,
            Emerging,
            Chase,
            Strafe,
            WindupPunch,
            LungePunch,
            Recover,
            Defeated
        }

        [Header("Stats")]
        [SerializeField] private float maxHp = 150f;
        [SerializeField] private float moveSpeed = 5.2f;
        [SerializeField] private float stopDistance = 3.6f;
        [SerializeField] private float punchRange = 4.4f;
        [SerializeField] private float punchDamage = 34f;
        [SerializeField] private float punchCooldown = 2.5f;
        [SerializeField] private float punchWindupTime = 0.7f;
        [SerializeField] private float emergeDuration = 2.2f;

        [Header("Audio")]
        [SerializeField] private AudioClip punchImpactSfx;
        [SerializeField] private AudioClip fishDeathSfx;

        public float MaxHp => maxHp;
        public float CurrentHp { get; private set; }
        public bool IsDefeated => state == BossState.Defeated;
        public BossState CurrentState => state;

        public event Action<float, float> OnHealthChanged;
        public event Action<bool> OnDefeated;

        private BossState state = BossState.IdlePatrol;
        private Transform playerTransform;
        private Transform schoolOfFishTransform;
        private bool schoolKilled = false;
        private BoxCollider boxCollider;
        private float lastPunchTime = -10f;
        private float stateTimer = 0f;
        private float strafeDirection = 1f;
        private bool isCombatActive = false;
        private Renderer[] bodyRenderers;
        private Color originalTint = Color.white;
        private Vector3 windupStartPos;
        private Vector3 lungeTargetPos;
        private Vector3 fullScale;
        private Vector3 emergeTargetPos;

        private void Awake()
        {
            CurrentHp = maxHp;
            fullScale = transform.localScale;
            boxCollider = GetComponent<BoxCollider>();
            if (boxCollider == null) boxCollider = gameObject.AddComponent<BoxCollider>();
            boxCollider.isTrigger = true;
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
            emergeTargetPos = new Vector3(transform.position.x, 0f, transform.position.z);
            transform.position = new Vector3(emergeTargetPos.x, -2.4f, emergeTargetPos.z);
            transform.localScale = fullScale * 0.25f;
            state = BossState.Emerging;
            stateTimer = emergeDuration;
        }

        public void SetSchoolReference(Transform school)
        {
            schoolOfFishTransform = school;
        }

        public void ResetHealth()
        {
            if (state == BossState.Defeated) return;
            CurrentHp = maxHp;
            OnHealthChanged?.Invoke(CurrentHp, maxHp);
        }

        private void Update()
        {
            if (state == BossState.Defeated || !isCombatActive || playerTransform == null) return;

            if (state == BossState.Emerging)
            {
                stateTimer -= Time.deltaTime;
                float k = Mathf.SmoothStep(0f, 1f, 1f - Mathf.Clamp01(stateTimer / emergeDuration));
                transform.position = Vector3.Lerp(new Vector3(emergeTargetPos.x, -2.4f, emergeTargetPos.z), emergeTargetPos, k);
                transform.localScale = Vector3.Lerp(fullScale * 0.25f, fullScale, k);
                FaceTarget(playerTransform.position, 0f);
                if (stateTimer <= 0f)
                {
                    transform.position = emergeTargetPos;
                    transform.localScale = fullScale;
                    state = BossState.Chase;
                }
                return;
            }

            if (UponHeavyTides.Level0.DialogueManager.Instance != null &&
                UponHeavyTides.Level0.DialogueManager.Instance.IsDialogueActive)
            {
                return;
            }

            float distToPlayer = Vector3.Distance(
                new Vector3(transform.position.x, 0f, transform.position.z),
                new Vector3(playerTransform.position.x, 0f, playerTransform.position.z)
            );

            switch (state)
            {
                case BossState.Chase:
                    FaceTarget(playerTransform.position, 0f);
                    if (distToPlayer > stopDistance)
                    {
                        Vector3 toPlayer = playerTransform.position - transform.position;
                        toPlayer.y = 0f;
                        transform.position += toPlayer.normalized * (moveSpeed * Time.deltaTime);
                    }
                    else
                    {
                        if (Time.time >= lastPunchTime + punchCooldown)
                        {
                            StartWindup();
                        }
                        else
                        {
                            state = BossState.Strafe;
                            stateTimer = 1.0f;
                            strafeDirection = -strafeDirection;
                        }
                    }
                    break;

                case BossState.Strafe:
                    FaceTarget(playerTransform.position, 0f);
                    Vector3 toP = playerTransform.position - transform.position;
                    toP.y = 0f;
                    Vector3 sideDir = Vector3.Cross(Vector3.up, toP.normalized) * strafeDirection;
                    Vector3 nextPos = transform.position + sideDir * (moveSpeed * 0.75f * Time.deltaTime);
                    if (distToPlayer < 3.0f) nextPos -= toP.normalized * (2.5f * Time.deltaTime);
                    nextPos.y = Mathf.Abs(Mathf.Sin(Time.time * 7f)) * 0.22f;
                    transform.position = nextPos;

                    stateTimer -= Time.deltaTime;
                    if (distToPlayer > stopDistance + 1.5f)
                    {
                        state = BossState.Chase;
                    }
                    else if (stateTimer <= 0f && Time.time >= lastPunchTime + punchCooldown)
                    {
                        StartWindup();
                    }
                    break;

                case BossState.WindupPunch:
                    FaceTarget(playerTransform.position, -24f);
                    stateTimer -= Time.deltaTime;
                    float coilT = 1f - Mathf.Clamp01(stateTimer / punchWindupTime);
                    Vector3 backOffset = -transform.forward * (0.9f * coilT);
                    Vector3 shake = UnityEngine.Random.insideUnitSphere * 0.06f;
                    transform.position = new Vector3(windupStartPos.x + backOffset.x + shake.x, 0.35f * coilT, windupStartPos.z + backOffset.z + shake.z);

                    if (stateTimer <= 0f)
                    {
                        state = BossState.LungePunch;
                        stateTimer = 0.18f;
                        Vector3 dir = playerTransform.position - transform.position;
                        dir.y = 0f;
                        float lungeDist = Mathf.Max(0.5f, Mathf.Min(2.0f, distToPlayer - 2.1f));
                        lungeTargetPos = transform.position + dir.normalized * lungeDist;
                        lungeTargetPos.y = 0f;
                    }
                    break;

                case BossState.LungePunch:
                    FaceTarget(playerTransform.position, 16f);
                    transform.position = Vector3.MoveTowards(transform.position, lungeTargetPos, 16f * Time.deltaTime);
                    stateTimer -= Time.deltaTime;
                    if (stateTimer <= 0f)
                    {
                        ExecuteCavitationPunch();
                        state = BossState.Recover;
                        stateTimer = 0.75f;
                    }
                    break;

                case BossState.Recover:
                    FaceTarget(playerTransform.position, 0f);
                    transform.position = new Vector3(transform.position.x, 0f, transform.position.z);
                    stateTimer -= Time.deltaTime;
                    if (stateTimer <= 0f)
                    {
                        state = BossState.Strafe;
                        stateTimer = 0.8f;
                    }
                    break;
            }
        }

        private void StartWindup()
        {
            state = BossState.WindupPunch;
            stateTimer = punchWindupTime;
            windupStartPos = new Vector3(transform.position.x, 0f, transform.position.z);
            SetTelegraphGlow(true);
        }

        private void FaceTarget(Vector3 targetPos, float pitchDegrees)
        {
            Vector3 dir = targetPos - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.01f)
            {
                Quaternion rot = Quaternion.LookRotation(dir.normalized) * Quaternion.Euler(pitchDegrees, 0f, 0f);
                transform.rotation = Quaternion.Slerp(transform.rotation, rot, 14f * Time.deltaTime);
            }
        }

        private void ExecuteCavitationPunch()
        {
            lastPunchTime = Time.time;
            SetTelegraphGlow(false);
            GameAudioManager.Instance?.PlaySFXClip(punchImpactSfx, 1f);

            Vector3 punchCenter = transform.position + transform.forward * 2.2f + Vector3.up * 0.8f;
            SpawnPunchShockwaveVFX(punchCenter);

            if (!schoolKilled && schoolOfFishTransform != null)
            {
                float distToFish = Vector3.Distance(
                    new Vector3(punchCenter.x, 0f, punchCenter.z),
                    new Vector3(schoolOfFishTransform.position.x, 0f, schoolOfFishTransform.position.z)
                );
                if (distToFish <= 7.5f)
                {
                    KillSchoolOfFish();
                }
            }

            if (playerTransform != null)
            {
                float dist = Vector3.Distance(
                    new Vector3(transform.position.x, 0f, transform.position.z),
                    new Vector3(playerTransform.position.x, 0f, playerTransform.position.z)
                );
                if (dist <= punchRange)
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
            if (state == BossState.Defeated || state == BossState.Emerging) return;

            CurrentHp = Mathf.Max(0f, CurrentHp - amount);
            OnHealthChanged?.Invoke(CurrentHp, maxHp);
            StartCoroutine(FlashHitRoutine());

            if (CurrentHp <= 0f)
            {
                DefeatBoss(hitOrigin);
            }
        }

        private void KillSchoolOfFish()
        {
            schoolKilled = true;
            GameState.ProtectedSchoolOfFish = false;
            GameAudioManager.Instance?.PlaySFXClip(fishDeathSfx, 1.0f);
            if (schoolOfFishTransform == null) return;

            var af = schoolOfFishTransform.GetComponent<AllyFollower>();
            if (af != null) af.enabled = false;
            var anim = schoolOfFishTransform.GetComponent<UponHeavyTides.Level0.FishSchoolAnimator>();
            if (anim != null) anim.enabled = false;

            foreach (Transform fish in schoolOfFishTransform)
            {
                fish.position = new Vector3(fish.position.x, 0.12f, fish.position.z);
                fish.rotation = Quaternion.Euler(0f, fish.eulerAngles.y, 90f);
            }
        }

        private void DefeatBoss(Vector3 hitOrigin)
        {
            state = BossState.Defeated;
            SetTelegraphGlow(false);
            EnableRagdollDefeat(hitOrigin);
            OnDefeated?.Invoke(!schoolKilled);
        }

        private void EnableRagdollDefeat(Vector3 hitOrigin)
        {
            StartCoroutine(FlipOntoBackRoutine());
        }

        private IEnumerator FlipOntoBackRoutine()
        {
            Vector3 startPos = new Vector3(transform.position.x, Mathf.Max(0f, transform.position.y), transform.position.z);
            Quaternion startRot = transform.rotation;
            Quaternion endRot = Quaternion.Euler(0f, startRot.eulerAngles.y, 180f);

            float duration = 0.55f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float k = Mathf.SmoothStep(0f, 1f, elapsed / duration);
                transform.rotation = Quaternion.Slerp(startRot, endRot, k);
                float arcY = Mathf.Sin(k * Mathf.PI) * 0.65f;
                transform.position = new Vector3(startPos.x, Mathf.Lerp(startPos.y, 0.25f, k) + arcY, startPos.z);
                yield return null;
            }

            transform.rotation = endRot;
            if (bodyRenderers != null && bodyRenderers.Length > 0)
            {
                Bounds total = bodyRenderers[0].bounds;
                for (int i = 1; i < bodyRenderers.Length; i++)
                {
                    if (bodyRenderers[i] != null) total.Encapsulate(bodyRenderers[i].bounds);
                }
                transform.position += new Vector3(0f, -total.min.y, 0f);
            }
            else
            {
                transform.position = new Vector3(startPos.x, 0f, startPos.z);
            }
        }

        private void SetTelegraphGlow(bool active)
        {
            if (bodyRenderers == null) return;
            Color emit = active ? new Color(1f, 0.35f, 0.05f) * 1.8f : Color.black;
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
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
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
