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
            CutscenePaused,
            DyingErratic,
            Defeated
        }

        [Header("Stats")]
        [SerializeField] private float maxHp = 1000f;
        [SerializeField] private float moveSpeed = 4.2f;
        [SerializeField] private float attackRange = 8.5f;
        [SerializeField] private float tentacleDamage = 28f;
        [SerializeField] private float attackCooldown = 3.2f;
        [SerializeField] private float windupDuration = 0.9f;

        [Header("Audio")]
        [SerializeField] private AudioClip tentacleSlamSfx;
        [SerializeField] private AudioClip blindRoarSfx;
        [SerializeField] private AudioClip deathScreamSfx;

        public float MaxHp => maxHp;
        public float CurrentHp { get; private set; }
        public bool IsDefeated => state == SquidState.Defeated || state == SquidState.DyingErratic;
        public bool IsRageMode { get; private set; }

        public event Action<float, float> OnHealthChanged;
        public event Action OnRageCrabCutscene;
        public event Action OnSchoolDistraction;
        public event Action OnDeathBlindBurst;
        public event Action OnDefeated;

        private SquidState state = SquidState.Dormant;
        private Transform playerTransform;
        private float stateTimer = 0f;
        private float lastAttackTime = -10f;
        private bool rageTriggered = false;
        private bool schoolDistracted = false;
        private Vector3 baseScale;
        private readonly List<Transform> tentacleBones = new List<Transform>();
        private readonly List<Quaternion> tentacleBaseRotations = new List<Quaternion>();
        private Renderer[] bodyRenderers;

        private void Awake()
        {
            CurrentHp = maxHp;
            baseScale = transform.localScale;
            var anim = GetComponentInChildren<Animator>(true);
            if (anim != null) anim.enabled = false;
            foreach (var rb in GetComponentsInChildren<Rigidbody>(true))
            {
                rb.isKinematic = true;
                rb.useGravity = false;
            }
            foreach (var col in GetComponentsInChildren<Collider>(true))
            {
                col.isTrigger = true;
            }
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

        public void SetAllies(Transform crab, Transform hermit, Transform school) { }

        public void BeginDramaticEmergence(Vector3 centerPlantPos, float duration = 6.2f)
        {
            gameObject.SetActive(true);
            state = SquidState.Dormant;
            StartCoroutine(EmergeFromCliffRoutine(centerPlantPos, duration));
        }

        private IEnumerator EmergeFromCliffRoutine(Vector3 centerPlantPos, float duration)
        {
            Vector3 startPos = new Vector3(0f, 3.2f, 26f);
            Vector3 emergedPos = new Vector3(centerPlantPos.x, 3.2f, centerPlantPos.z + 3.0f);
            Quaternion horizontalRot = Quaternion.Euler(0f, 90f, 0f);
            Quaternion verticalRot = Quaternion.Euler(0f, 90f, -90f);

            transform.position = startPos;
            transform.localScale = baseScale;
            transform.rotation = horizontalRot;

            float slideDur = duration * 0.62f;
            float turnDur = duration * 0.38f;

            float elapsed = 0f;
            while (elapsed < slideDur)
            {
                elapsed += Time.deltaTime;
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / slideDur));
                transform.position = Vector3.Lerp(startPos, emergedPos, k);
                transform.rotation = horizontalRot;
                AnimateTentacles(0.9f, 4.5f);
                TrackGroundHeight(0.15f, 12f);
                yield return null;
            }

            elapsed = 0f;
            while (elapsed < turnDur)
            {
                elapsed += Time.deltaTime;
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / turnDur));
                transform.position = emergedPos;
                transform.rotation = Quaternion.Slerp(horizontalRot, verticalRot, k);
                AnimateTentacles(0.9f, 4.5f);
                TrackGroundHeight(0.0f, 12f);
                yield return null;
            }

            transform.rotation = verticalRot;
            TrackGroundHeight(0.0f, 100f);

            while (state == SquidState.Dormant)
            {
                transform.rotation = verticalRot;
                AnimateTentacles(0.9f, 4.5f);
                TrackGroundHeight(0.0f, 12f);
                yield return null;
            }
        }

        public void BeginBossFight()
        {
            gameObject.SetActive(true);
            StartCoroutine(DescendToGroundRoutine());
        }

        private IEnumerator DescendToGroundRoutine()
        {
            state = SquidState.Intro;
            Vector3 startPos = transform.position;
            Vector3 fightStartPos = new Vector3(startPos.x, 0.85f, startPos.z);
            Quaternion startRot = transform.rotation;
            Quaternion fightStartRot = Quaternion.Euler(0f, 180f, 12f);

            float t = 0f;
            float dur = 1.4f;
            while (t < dur)
            {
                t += Time.deltaTime;
                float k = Mathf.SmoothStep(0f, 1f, t / dur);
                transform.position = Vector3.Lerp(startPos, fightStartPos, k);
                transform.rotation = Quaternion.Slerp(startRot, fightStartRot, k);
                AnimateTentacles(0.9f, 4.5f);
                yield return null;
            }
            transform.position = fightStartPos;
            state = SquidState.Stalk;
        }

        public void SetCutscenePaused(bool paused)
        {
            if (paused)
            {
                if (state != SquidState.Defeated && state != SquidState.DyingErratic)
                {
                    state = SquidState.CutscenePaused;
                }
            }
            else if (state == SquidState.CutscenePaused)
            {
                state = SquidState.Stalk;
            }
        }

        private void CacheTentacleBones()
        {
            tentacleBones.Clear();
            tentacleBaseRotations.Clear();
            foreach (var t in GetComponentsInChildren<Transform>(true))
            {
                if (t == transform) continue;
                string lower = t.name.ToLowerInvariant();
                if (lower.Contains("squid|t.016") || lower.Contains("squid|t.017")) continue;
                if (lower.Contains("squid|") || lower.Contains("tentacle") || lower.Contains("arm"))
                {
                    tentacleBones.Add(t);
                    tentacleBaseRotations.Add(t.localRotation);
                }
            }
        }

        private void Update()
        {
            if (state == SquidState.Dormant || state == SquidState.Defeated || playerTransform == null) return;

            if (state == SquidState.DyingErratic)
            {
                AnimateTentacles(14.0f, 26.0f);
                return;
            }

            float freq = state == SquidState.TentacleWindup ? 2.4f : (IsRageMode ? 1.6f : 1.0f);
            float amp = state == SquidState.TentacleSlam ? 10.0f : (IsRageMode ? 6.5f : 4.5f);
            AnimateTentacles(freq, amp);
            if (state != SquidState.Intro && state != SquidState.CutscenePaused)
            {
                Vector3 p = transform.position;
                p.y = Mathf.Lerp(p.y, 0.85f, 4f * Time.deltaTime);
                if (p.y < 0.65f) p.y = 0.65f;
                transform.position = p;
            }

            if (state == SquidState.Intro || state == SquidState.CutscenePaused) return;

            if (UponHeavyTides.Level0.DialogueManager.Instance != null &&
                UponHeavyTides.Level0.DialogueManager.Instance.IsDialogueActive)
            {
                return;
            }

            Vector3 flatSquid = new Vector3(transform.position.x, 0f, transform.position.z);
            Vector3 flatPlayer = new Vector3(playerTransform.position.x, 0f, playerTransform.position.z);
            float distToPlayer = Vector3.Distance(flatSquid, flatPlayer);
            float speedMult = IsRageMode ? 1.45f : 1f;
            float cdMult = IsRageMode ? 0.65f : 1f;

            switch (state)
            {
                case SquidState.Stalk:
                    FaceTarget(playerTransform.position);
                    if (distToPlayer > attackRange * 0.72f)
                    {
                        Vector3 dir = (flatPlayer - flatSquid).normalized;
                        transform.position += dir * (moveSpeed * speedMult * Time.deltaTime);
                    }
                    else
                    {
                        Vector3 side = Vector3.Cross(Vector3.up, (flatPlayer - flatSquid).normalized);
                        transform.position += side * (moveSpeed * 0.45f * Time.deltaTime);
                    }

                    if (distToPlayer <= attackRange + 1.5f && Time.time >= lastAttackTime + attackCooldown * cdMult)
                    {
                        state = SquidState.TentacleWindup;
                        stateTimer = windupDuration * cdMult;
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
                        stateTimer = 0.8f;
                    }
                    break;

                case SquidState.TentacleSlam:
                    stateTimer -= Time.deltaTime;
                    if (stateTimer <= 0f)
                    {
                        SetEyeGlow(IsRageMode ? new Color(1f, 0.1f, 0.15f) * 1.5f : Color.black);
                        state = SquidState.Stalk;
                    }
                    break;

                case SquidState.BlindedStunned:
                    stateTimer -= Time.deltaTime;
                    if (stateTimer <= 0f)
                    {
                        SetEyeGlow(IsRageMode ? new Color(1f, 0.1f, 0.15f) * 1.5f : Color.black);
                        state = SquidState.Stalk;
                    }
                    break;
            }
        }

        private float GetMinRendererY()
        {
            if (bodyRenderers == null || bodyRenderers.Length == 0) return transform.position.y;
            bool hasBounds = false;
            float minY = transform.position.y;
            foreach (var r in bodyRenderers)
            {
                if (r == null || !r.enabled) continue;
                if (!hasBounds) { minY = r.bounds.min.y; hasBounds = true; }
                else if (r.bounds.min.y < minY) minY = r.bounds.min.y;
            }
            return minY;
        }

        private void TrackGroundHeight(float desiredMinY, float speed)
        {
            float minY = GetMinRendererY();
            float delta = desiredMinY - minY;
            if (delta > 0f)
            {
                transform.position += new Vector3(0f, delta, 0f);
            }
            else if (delta < -0.05f)
            {
                float step = Mathf.Max(delta, -speed * Time.deltaTime);
                transform.position += new Vector3(0f, step, 0f);
            }
        }

        private void AnimateTentacles(float freq, float amp)
        {
            for (int i = 0; i < tentacleBones.Count; i++)
            {
                if (tentacleBones[i] == null) continue;
                float phase = i * 0.35f;
                float angleX = Mathf.Sin(Time.time * freq + phase) * amp;
                float angleZ = Mathf.Cos(Time.time * freq * 0.85f + phase) * (amp * 0.65f);
                tentacleBones[i].localRotation = tentacleBaseRotations[i] * Quaternion.Euler(angleX, 0f, angleZ);
            }
        }

        private void FaceTarget(Vector3 targetPos)
        {
            Vector3 dir = targetPos - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.01f)
            {
                float yaw = Quaternion.LookRotation(dir.normalized).eulerAngles.y;
                float rollCycle = 18f + 16f * Mathf.Sin(Time.time * 0.55f);
                float pitchCycle = 12f * Mathf.Cos(Time.time * 0.42f);
                Quaternion targetRot = Quaternion.Euler(pitchCycle, yaw, rollCycle);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, 3.5f * Time.deltaTime);
            }
        }

        public Vector3 GetBodyCenterWorld()
        {
            if (bodyRenderers != null && bodyRenderers.Length > 0 && bodyRenderers[0] != null)
            {
                return bodyRenderers[0].bounds.center;
            }
            return transform.position;
        }

        private void ExecuteTentacleSlam()
        {
            lastAttackTime = Time.time;
            GameAudioManager.Instance?.PlaySFXClip(tentacleSlamSfx, 1f);

            Vector3 slamCenter = transform.position + transform.forward * (attackRange * 0.65f);
            SpawnSlamShockwave(slamCenter);

            if (playerTransform != null)
            {
                float dist = Vector3.Distance(
                    new Vector3(slamCenter.x, 0f, slamCenter.z),
                    new Vector3(playerTransform.position.x, 0f, playerTransform.position.z)
                );
                if (dist <= 5.8f)
                {
                    var combat = playerTransform.GetComponent<PlayerCombat>();
                    if (combat != null)
                    {
                        combat.TakeDamage(tentacleDamage, slamCenter, true);
                    }
                }
            }
        }

        public void ApplyLightBlind(float duration)
        {
            if (state == SquidState.Defeated || state == SquidState.DyingErratic || state == SquidState.Dormant) return;
            state = SquidState.BlindedStunned;
            stateTimer = duration;
            SetEyeGlow(new Color(0.5f, 0.95f, 1f) * 2.0f);
            GameAudioManager.Instance?.PlaySFXClip(blindRoarSfx, 0.9f);
        }

        public void TakeDamage(float amount, Vector3 hitOrigin)
        {
            if (state == SquidState.Defeated || state == SquidState.DyingErratic || state == SquidState.Dormant) return;

            float mult = state == SquidState.BlindedStunned ? 1.5f : 1f;
            CurrentHp = Mathf.Max(0f, CurrentHp - amount * mult);
            OnHealthChanged?.Invoke(CurrentHp, maxHp);

            if (!rageTriggered && CurrentHp > 0f && CurrentHp <= maxHp * 0.25f)
            {
                rageTriggered = true;
                IsRageMode = true;
                SetEyeGlow(new Color(1f, 0.1f, 0.15f) * 1.8f);
                OnRageCrabCutscene?.Invoke();
            }

            if (!schoolDistracted && CurrentHp > 0f && CurrentHp <= maxHp * 0.10f)
            {
                schoolDistracted = true;
                if (GameState.ProtectedSchoolOfFish)
                {
                    ApplyLightBlind(5.0f);
                    OnSchoolDistraction?.Invoke();
                }
            }

            if (CurrentHp <= 0f)
            {
                StartCoroutine(DeathSequenceRoutine());
            }
        }

        public void HealPercentOfRemaining(float percent)
        {
            if (state == SquidState.Defeated || state == SquidState.DyingErratic || CurrentHp <= 0f) return;
            CurrentHp = Mathf.Min(maxHp, CurrentHp + CurrentHp * Mathf.Clamp01(percent));
            OnHealthChanged?.Invoke(CurrentHp, maxHp);
        }

        private IEnumerator DeathSequenceRoutine()
        {
            state = SquidState.DyingErratic;
            SetEyeGlow(new Color(1f, 0.35f, 0.1f) * 2.2f);

            float t = 0f;
            Vector3 origin = transform.position;
            while (t < 3.0f)
            {
                t += Time.deltaTime;
                transform.position = origin + UnityEngine.Random.insideUnitSphere * 0.35f;
                yield return null;
            }

            GameAudioManager.Instance?.PlaySFXClip(deathScreamSfx, 1.6f);
            SpawnDeathParticleBursts(transform.position + Vector3.up * 2.0f);
            OnDeathBlindBurst?.Invoke();

            yield return new WaitForSeconds(0.15f);
            state = SquidState.Defeated;
            gameObject.SetActive(false);
            OnDefeated?.Invoke();
        }

        private void SpawnDeathParticleBursts(Vector3 center)
        {
            Color[] colors =
            {
                new Color(1f, 0.95f, 0.7f),
                new Color(0.35f, 0.95f, 1f),
                new Color(0.95f, 0.4f, 0.9f)
            };
            for (int i = 0; i < colors.Length; i++)
            {
                GameObject psObj = new GameObject($"SquidDeathBurst_{i}");
                psObj.transform.position = center + UnityEngine.Random.insideUnitSphere * 1.5f;
                var ps = psObj.AddComponent<ParticleSystem>();
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = ps.main;
                main.playOnAwake = false;
                main.duration = 1.6f;
                main.loop = false;
                main.startLifetime = new ParticleSystem.MinMaxCurve(1.0f, 2.2f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(6f, 18f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.4f, 1.4f);
                main.startColor = colors[i];
                main.maxParticles = 90;
                main.stopAction = ParticleSystemStopAction.Destroy;
                var emission = ps.emission;
                emission.rateOverTime = 0f;
                emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 80) });
                var shape = ps.shape;
                shape.shapeType = ParticleSystemShapeType.Sphere;
                shape.radius = 2.0f;
                ps.Play();
            }
        }

        private void SpawnSlamShockwave(Vector3 center)
        {
            GameObject psObj = new GameObject("SquidSlamShockwave");
            psObj.transform.position = center;
            var ps = psObj.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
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
    }
}
