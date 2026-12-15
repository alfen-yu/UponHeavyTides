using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.AI;
using TMPro;
using UponHeavyTides.Core;
using UponHeavyTides.Interaction;
using UponHeavyTides.Level0;
using UponHeavyTides.Player;

namespace UponHeavyTides.Level2
{
    public class Level2Controller : MonoBehaviour
    {
        public static Level2Controller Instance { get; private set; }

        public enum Level2Stage
        {
            EnterReef,
            ExploreToCenter,
            MantisShrimpFight,
            MantisDefeated,
            SquidEntrance,
            ColossalSquidFight,
            VictoryEnding
        }

        [Header("Scene References")]
        [SerializeField] private Transform centerPlant;
        [SerializeField] private Transform schoolOfFish;
        [SerializeField] private Transform crabCompanion;
        [SerializeField] private Transform hermitCrabAlly;
        [SerializeField] private MantisShrimpBoss mantisShrimp;
        [SerializeField] private ColossalSquidBoss colossalSquid;
        [SerializeField] private Light mainDirectionalLight;
        [SerializeField] private Vector3 playerRespawnPoint = new Vector3(0f, 1.05f, -19f);

        [Header("Notebook")]
        [SerializeField] private UponHeavyTides.Notebook.Clue bodyClue;
        [SerializeField] private UponHeavyTides.Notebook.Clue heartsClue;

        [Header("Audio Clips")]
        [SerializeField] private AudioClip coralReefMusic;
        [SerializeField] private AudioClip bossBattleMusic;
        [SerializeField] private AudioClip endingMusic;
        [SerializeField] private AudioClip squidRumbleSfx;
        [SerializeField] private AudioClip crabDeathSfx;

        private Level2Stage currentStage = Level2Stage.EnterReef;
        private TextMeshProUGUI objectiveText;
        private TextMeshProUGUI playerStatsText;
        private TextMeshProUGUI bossNameText;
        private GameObject bossBarRoot;
        private Image bossFillImage;
        private Image bloodSplatterOverlay;
        private Image blindScreenOverlay;
        private GameObject endingOverlay;

        private bool flowerDialogueTriggered = false;
        private bool mantisTriggered = false;
        private bool crabDead = false;
        private bool alliesFightingSquid = false;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            GameState.ResetLevel2CombatState();
            BuildRuntimeHUD();
        }

        private void Start()
        {
            FindMissingReferences();
            HookEvents();
            ApplyAfterSunsetLighting();
            GameAudioManager.Instance?.PlayCalmMusic();

            if (mantisShrimp != null)
            {
                mantisShrimp.SetSchoolReference(schoolOfFish);
                mantisShrimp.gameObject.SetActive(false);
            }
            if (colossalSquid != null)
            {
                colossalSquid.gameObject.SetActive(false);
            }

            if (centerPlant != null)
            {
                ObjectiveMarker.Attach(centerPlant.gameObject, new Vector3(0f, 4.2f, 0f), new Color(0.3f, 0.95f, 1f));
            }

            foreach (var comp in FindObjectsByType<UponHeavyTides.AI.Companion>(FindObjectsSortMode.None))
            {
                comp.FollowPlayer();
            }

            if (!GameState.BringCrabToLevel2 && crabCompanion != null)
            {
                crabCompanion.gameObject.SetActive(false);
                crabDead = true;
            }

            UpdateObjective("Coral Reef: Speak with the School of Fish and explore toward the center plant.");
            RefreshPlayerStatsHUD();
            StartCoroutine(TriggerSchoolEntryClueRoutine());
        }

        private IEnumerator TriggerSchoolEntryClueRoutine()
        {
            if (PlayerMovement.Instance != null)
            {
                Vector3 startPos = PlayerMovement.Instance.transform.position;
                while (PlayerMovement.Instance != null &&
                       Vector3.Distance(startPos, PlayerMovement.Instance.transform.position) < 2.5f)
                {
                    yield return null;
                }
            }
            yield return new WaitForSeconds(0.25f);
            GameEvents.RaiseClueCollected(bodyClue);
            if (DialogueManager.Instance != null)
            {
                DialogueManager.Instance.StartDialogue(new List<DialogueLine>
                {
                    new DialogueLine
                    {
                        speakerName = "School of Fish",
                        speakerColor = new Color(0.4f, 0.85f, 1f),
                        text = "Remember what you've learned — the monster has strong, hooked tentacles and a powerful body. Check your notebook!"
                    }
                });
            }
        }

        private void ApplyAfterSunsetLighting()
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.03f, 0.08f, 0.18f, 1f);
            RenderSettings.fogDensity = 0.016f;
            RenderSettings.ambientLight = new Color(0.06f, 0.14f, 0.26f, 1f);
            if (mainDirectionalLight != null)
            {
                mainDirectionalLight.color = new Color(0.38f, 0.48f, 0.78f);
                mainDirectionalLight.intensity = 0.85f;
            }
        }

        private void Update()
        {
            if (PlayerMovement.Instance == null) return;
            Vector3 playerPos = PlayerMovement.Instance.transform.position;

            if (currentStage == Level2Stage.EnterReef && !flowerDialogueTriggered && playerPos.z > -15.5f)
            {
                TriggerFlowerWarningDialogue();
            }
            else if (currentStage == Level2Stage.ExploreToCenter && !mantisTriggered)
            {
                bool nearCenter = centerPlant != null
                    ? Vector3.Distance(playerPos, centerPlant.position) <= 7.5f
                    : playerPos.z > 0.5f;
                if (nearCenter)
                {
                    TriggerMantisShrimpAppearance();
                }
            }
        }

        private void FindMissingReferences()
        {
            if (centerPlant == null)
            {
                var obj = GameObject.Find("BrownZone_Centerpiece");
                if (obj != null) centerPlant = obj.transform;
            }
            if (schoolOfFish == null)
            {
                var obj = GameObject.Find("SchoolOfFish_Reef");
                if (obj != null) schoolOfFish = obj.transform;
            }
            if (crabCompanion == null)
            {
                var obj = GameObject.Find("CrabCompanion");
                if (obj != null) crabCompanion = obj.transform;
            }
            if (hermitCrabAlly == null)
            {
                var obj = GameObject.Find("HermitCrabAlly");
                if (obj != null) hermitCrabAlly = obj.transform;
            }
            if (mantisShrimp == null)
            {
                mantisShrimp = FindFirstObjectByType<MantisShrimpBoss>(FindObjectsInactive.Include);
            }
            if (colossalSquid == null)
            {
                colossalSquid = FindFirstObjectByType<ColossalSquidBoss>(FindObjectsInactive.Include);
            }
            if (mainDirectionalLight == null)
            {
                mainDirectionalLight = FindFirstObjectByType<Light>();
            }
        }

        private void HookEvents()
        {
            if (PlayerCombat.Instance != null)
            {
                PlayerCombat.Instance.OnStatsChanged += RefreshPlayerStatsHUD;
                PlayerCombat.Instance.OnPlayerDefeated += HandlePlayerDefeated;
            }
            if (mantisShrimp != null)
            {
                mantisShrimp.OnHealthChanged += (hp, max) => UpdateBossBar("MANTIS SHRIMP", hp, max);
                mantisShrimp.OnDefeated += HandleMantisDefeated;
            }
            if (colossalSquid != null)
            {
                colossalSquid.OnHealthChanged += (hp, max) => UpdateBossBar("COLOSSAL SQUID", hp, max);
                colossalSquid.OnRageCrabCutscene += () => StartCoroutine(CrabRageCutsceneRoutine());
                colossalSquid.OnSchoolDistraction += HandleSchoolDistraction;
                colossalSquid.OnDeathBlindBurst += () => StartCoroutine(SquidDeathSunriseRoutine());
            }
        }

        private void TriggerFlowerWarningDialogue()
        {
            flowerDialogueTriggered = true;
            currentStage = Level2Stage.ExploreToCenter;

            if (DialogueManager.Instance != null)
            {
                DialogueManager.Instance.StartDialogue(new List<DialogueLine>
                {
                    new DialogueLine
                    {
                        speakerName = "Crab Companion",
                        speakerColor = new Color(1f, 0.75f, 0.3f),
                        text = "Do not be fooled by the bright lights! This is the place of the infamous Mantis Shrimp that kills on sight — the right-hand man of the entity that haunts us."
                    }
                });
            }

            UpdateObjective("Explore toward the main plant at the center! Keep the fight away from the School of Fish!");
        }

        private void TriggerMantisShrimpAppearance()
        {
            mantisTriggered = true;
            currentStage = Level2Stage.MantisShrimpFight;

            if (centerPlant != null) ObjectiveMarker.Remove(centerPlant.gameObject);
            GameAudioManager.Instance?.PlaySuspenseMusic();

            if (mantisShrimp != null)
            {
                mantisShrimp.gameObject.SetActive(true);
                mantisShrimp.ActivateBoss();
                ObjectiveMarker.Attach(mantisShrimp.gameObject, new Vector3(0f, 3.0f, 0f), new Color(1f, 0.35f, 0.15f));
                UpdateBossBar("MANTIS SHRIMP", mantisShrimp.CurrentHp, mantisShrimp.MaxHp);
            }

            ControlsHUD.Instance?.ShowCombatControls(false, 35f);
            UpdateObjective("Mantis Shrimp Fight! Protect the School of Fish! [LMB] Kick | [RMB] Punch | [Space] Shield | [Scroll] Roll");
            RefreshPlayerStatsHUD();

            if (DialogueManager.Instance != null)
            {
                DialogueManager.Instance.StartDialogue(new List<DialogueLine>
                {
                    new DialogueLine
                    {
                        speakerName = "Hermit Crab",
                        speakerColor = new Color(1f, 0.55f, 0.3f),
                        text = "Look out! It's the Mantis Shrimp! Don't let its strikes hit the School of Fish!"
                    }
                });
            }
        }

        private void HandleMantisDefeated(bool protectedSchool)
        {
            currentStage = Level2Stage.MantisDefeated;
            GameEvents.RaiseClueCollected(heartsClue);
            if (mantisShrimp != null) ObjectiveMarker.Remove(mantisShrimp.gameObject);
            if (bossBarRoot != null) bossBarRoot.SetActive(false);

            GameState.HasPowerStrike = true;
            PlayerCombat.Instance?.ResetHealth();
            GameAudioManager.Instance?.PlayCalmMusic();
            ControlsHUD.Instance?.ShowCombatControls(true, 35f);
            RefreshPlayerStatsHUD();

            string schoolNote = protectedSchool
                ? "The School of Fish survived and will help us later!"
                : "The School of Fish was wiped out in the fight...";

            UpdateObjective($"<color=#00FFCC>Mantis Shrimp Defeated!</color> Power Strike unlocked on [P]! {schoolNote}");

            if (DialogueManager.Instance != null)
            {
                DialogueManager.Instance.StartDialogue(new List<DialogueLine>
                {
                    new DialogueLine
                    {
                        speakerName = "Crab Companion",
                        speakerColor = new Color(1f, 0.75f, 0.3f),
                        text = $"You defeated the Mantis Shrimp! {schoolNote} Check your notebook for the final clue!"
                    }
                }, () => StartCoroutine(WaitForNotebookClosedThenSquidRoutine()));
            }
            else
            {
                StartCoroutine(WaitForNotebookClosedThenSquidRoutine());
            }
        }

        private IEnumerator WaitForNotebookClosedThenSquidRoutine()
        {
            var nb = UponHeavyTides.Notebook.NotebookView.Instance;
            if (nb != null)
            {
                UpdateObjective("<color=#00FFCC>Final Clue Recorded!</color> Open and close your Notebook [N] to face the Colossal Squid.");
                bool openedOnce = nb.IsOpen;
                while (!openedOnce)
                {
                    if (nb.IsOpen) openedOnce = true;
                    yield return null;
                }
                while (nb.IsOpen)
                {
                    yield return null;
                }
            }
            BeginColossalSquidEntrance();
        }

        private void BeginColossalSquidEntrance()
        {
            if (colossalSquid == null) return;
            currentStage = Level2Stage.SquidEntrance;
            StartCoroutine(SquidEntranceCinematicRoutine());
        }

        private IEnumerator SquidEntranceCinematicRoutine()
        {
            GameAudioManager.Instance?.PlaySFXClip(squidRumbleSfx, 1f);
            GameAudioManager.Instance?.PlaySuspenseMusic();
            UpdateObjective("Something massive is rising from behind the reef cliffs...");

            Camera mainCam = Camera.main;
            CameraTracker camTracker = mainCam != null ? mainCam.GetComponent<CameraTracker>() : null;
            Vector3 savedCamPos = mainCam != null ? mainCam.transform.position : Vector3.zero;
            Quaternion savedCamRot = mainCam != null ? mainCam.transform.rotation : Quaternion.identity;

            if (camTracker != null) camTracker.enabled = false;

            Vector3 centerPos = centerPlant != null ? centerPlant.position : new Vector3(0f, 0f, 6f);
            colossalSquid.BeginDramaticEmergence(centerPos, 2.8f);

            Vector3 camTargetPos = new Vector3(0f, 6.5f, -11.5f);
            float dartTime = 0.85f;
            float elapsed = 0f;
            while (elapsed < dartTime && mainCam != null)
            {
                elapsed += Time.deltaTime;
                float k = Mathf.SmoothStep(0f, 1f, elapsed / dartTime);
                mainCam.transform.position = Vector3.Lerp(savedCamPos, camTargetPos, k);
                Vector3 lookPt = colossalSquid.transform.position + Vector3.up * 2.5f;
                mainCam.transform.rotation = Quaternion.Slerp(savedCamRot, Quaternion.LookRotation(lookPt - mainCam.transform.position), k);
                yield return null;
            }

            float watchRemaining = 2.0f;
            while (watchRemaining > 0f && mainCam != null)
            {
                watchRemaining -= Time.deltaTime;
                Vector3 lookPt = colossalSquid.transform.position + Vector3.up * 2.5f;
                mainCam.transform.rotation = Quaternion.Slerp(mainCam.transform.rotation, Quaternion.LookRotation(lookPt - mainCam.transform.position), 8f * Time.deltaTime);
                yield return null;
            }

            bool dialogueDone = false;
            if (DialogueManager.Instance != null)
            {
                DialogueManager.Instance.StartDialogue(new List<DialogueLine>
                {
                    new DialogueLine
                    {
                        speakerName = "Colossal Squid",
                        speakerColor = new Color(0.95f, 0.25f, 0.4f),
                        text = "You shouldn't have come here, little trespasser. You struck down my guardian, yet you dare step into my abyss?"
                    },
                    new DialogueLine
                    {
                        speakerName = "Crab Companion",
                        speakerColor = new Color(1f, 0.75f, 0.3f),
                        text = "We aren't backing down! We know your weaknesses, and we're taking this reef back!"
                    },
                    new DialogueLine
                    {
                        speakerName = "Hermit Crab",
                        speakerColor = new Color(1f, 0.55f, 0.3f),
                        text = "You've terrorized the shallows long enough! Stay sharp, friend — we'll fight beside you!"
                    },
                    new DialogueLine
                    {
                        speakerName = "Colossal Squid",
                        speakerColor = new Color(0.95f, 0.25f, 0.4f),
                        text = "Fools... Time to die."
                    }
                }, () => dialogueDone = true);

                while (!dialogueDone)
                {
                    if (mainCam != null)
                    {
                        Vector3 lookPt = colossalSquid.transform.position + Vector3.up * 2.5f;
                        mainCam.transform.rotation = Quaternion.Slerp(mainCam.transform.rotation, Quaternion.LookRotation(lookPt - mainCam.transform.position), 6f * Time.deltaTime);
                    }
                    yield return null;
                }
            }

            if (camTracker != null) camTracker.enabled = true;

            currentStage = Level2Stage.ColossalSquidFight;
            colossalSquid.BeginBossFight();
            ObjectiveMarker.Attach(colossalSquid.gameObject, new Vector3(0f, 10f, 0f), new Color(0.95f, 0.2f, 0.35f));
            UpdateBossBar("COLOSSAL SQUID", colossalSquid.CurrentHp, colossalSquid.MaxHp);
            UpdateObjective("Final Battle: Defeat the Colossal Squid! [LMB] Kick | [RMB] Punch | [P] Power Strike | [Space] Shield | [Scroll] Roll");

            StartIndependentAllyCombat();
        }

        private void StartIndependentAllyCombat()
        {
            if (alliesFightingSquid) return;
            alliesFightingSquid = true;

            DisableCompanionFollow(crabCompanion);
            DisableCompanionFollow(hermitCrabAlly);

            StartCoroutine(AlliesFightSquidRoutine());
        }

        private void DisableCompanionFollow(Transform ally)
        {
            if (ally == null) return;
            var comp = ally.GetComponent<UponHeavyTides.AI.Companion>();
            if (comp != null) comp.enabled = false;
            var agent = ally.GetComponent<NavMeshAgent>();
            if (agent != null) agent.enabled = false;
        }

        private IEnumerator AlliesFightSquidRoutine()
        {
            float allyAttackTimer = 0f;
            float hermitHealTimer = 0f;
            float angle = 0f;

            while (currentStage == Level2Stage.ColossalSquidFight && colossalSquid != null && !colossalSquid.IsDefeated)
            {
                angle += Time.deltaTime * 0.9f;
                Vector3 sqPos = colossalSquid.transform.position;

                if (hermitCrabAlly != null)
                {
                    Vector3 targetH = new Vector3(sqPos.x + Mathf.Cos(angle) * 5.2f, 0.25f, sqPos.z + Mathf.Sin(angle) * 5.2f);
                    hermitCrabAlly.position = Vector3.Lerp(hermitCrabAlly.position, targetH, 3.2f * Time.deltaTime);
                    hermitCrabAlly.LookAt(new Vector3(sqPos.x, hermitCrabAlly.position.y, sqPos.z));
                }

                if (!crabDead && crabCompanion != null)
                {
                    Vector3 targetC = new Vector3(sqPos.x + Mathf.Cos(angle + 2.4f) * 4.5f, 0.25f, sqPos.z + Mathf.Sin(angle + 2.4f) * 4.5f);
                    crabCompanion.position = Vector3.Lerp(crabCompanion.position, targetC, 3.8f * Time.deltaTime);
                    crabCompanion.LookAt(new Vector3(sqPos.x, crabCompanion.position.y, sqPos.z));
                }

                if (!colossalSquid.IsRageMode || !crabDead)
                {
                    allyAttackTimer += Time.deltaTime;
                    if (allyAttackTimer >= 5.0f)
                    {
                        allyAttackTimer = 0f;
                        if (hermitCrabAlly != null) colossalSquid.TakeDamage(1f, hermitCrabAlly.position);
                        if (!crabDead && crabCompanion != null) colossalSquid.TakeDamage(2f, crabCompanion.position);
                    }
                }

                hermitHealTimer += Time.deltaTime;
                if (hermitHealTimer >= 30.0f)
                {
                    hermitHealTimer = 0f;
                    PlayerCombat.Instance?.Heal(10f);
                    UpdateObjective("Hermit Crab boosted your health (+10 HP)! Keep fighting!");
                }

                yield return null;
            }
        }

        private IEnumerator CrabRageCutsceneRoutine()
        {
            if (crabDead || !GameState.BringCrabToLevel2 || crabCompanion == null || !crabCompanion.gameObject.activeInHierarchy) yield break;
            crabDead = true;

            colossalSquid.SetCutscenePaused(true);
            UpdateObjective("RAGE MODE! The Colossal Squid is targeting the Crab Companion!");

            Camera mainCam = Camera.main;
            CameraTracker camTracker = mainCam != null ? mainCam.GetComponent<CameraTracker>() : null;
            if (camTracker != null) camTracker.enabled = false;

            Vector3 crabStart = crabCompanion != null ? crabCompanion.position : new Vector3(3f, 0.25f, 4f);
            Vector3 squidPos = colossalSquid.transform.position;
            Vector3 midPt = (crabStart + squidPos) * 0.5f;

            if (mainCam != null)
            {
                mainCam.transform.position = midPt + new Vector3(0f, 5.5f, -12f);
                mainCam.transform.LookAt(crabStart + Vector3.up * 1.0f);
            }

            Vector3 dirToCrab = (crabStart - squidPos);
            dirToCrab.y = 0f;
            if (dirToCrab.sqrMagnitude > 0.01f)
            {
                colossalSquid.transform.rotation = Quaternion.LookRotation(dirToCrab.normalized);
            }

            float windup = 0.6f;
            while (windup > 0f)
            {
                windup -= Time.deltaTime;
                colossalSquid.transform.Rotate(Vector3.up, -120f * Time.deltaTime);
                yield return null;
            }

            float swipe = 0.25f;
            while (swipe > 0f)
            {
                swipe -= Time.deltaTime;
                colossalSquid.transform.Rotate(Vector3.up, 360f * Time.deltaTime);
                yield return null;
            }

            if (crabCompanion != null)
            {
                float cliffX = crabStart.x >= 0f ? 19.5f : -19.5f;
                Vector3 cliffHitPos = new Vector3(cliffX, 3.2f, crabStart.z);
                float flyTime = 0.55f;
                float t = 0f;
                while (t < flyTime)
                {
                    t += Time.deltaTime;
                    float k = t / flyTime;
                    Vector3 pos = Vector3.Lerp(crabStart, cliffHitPos, k);
                    pos.y += Mathf.Sin(k * Mathf.PI) * 3.0f;
                    crabCompanion.position = pos;
                    crabCompanion.Rotate(new Vector3(420f, 300f, 540f) * Time.deltaTime);
                    if (mainCam != null)
                    {
                        mainCam.transform.LookAt(crabCompanion.position);
                    }
                    yield return null;
                }

                GameAudioManager.Instance?.PlaySFXClip(crabDeathSfx, 1.15f);
                SpawnCrabBloodParticles(cliffHitPos);
                StartCoroutine(FlashScreenOverlay(bloodSplatterOverlay, new Color(0.75f, 0.02f, 0.06f, 0.72f), 1.6f));

                Vector3 fallPos = new Vector3(cliffX, 0.25f, cliffHitPos.z);
                float fallT = 0f;
                while (fallT < 0.4f)
                {
                    fallT += Time.deltaTime;
                    crabCompanion.position = Vector3.Lerp(cliffHitPos, fallPos, fallT / 0.4f);
                    yield return null;
                }
                crabCompanion.rotation = Quaternion.Euler(0f, crabCompanion.eulerAngles.y, 180f);
            }

            yield return new WaitForSeconds(0.9f);
            if (camTracker != null) camTracker.enabled = true;
            colossalSquid.SetCutscenePaused(false);
            UpdateObjective("The Crab Companion fell in battle! Avenge them — defeat the Colossal Squid!");
        }

        private void HandleSchoolDistraction()
        {
            if (schoolOfFish != null)
            {
                var af = schoolOfFish.GetComponent<AllyFollower>();
                if (af != null) af.enabled = false;
                StartCoroutine(SwarmSquidRoutine());
            }
            UpdateObjective("The School of Fish is distracting the Squid for 5 seconds! Attack now!");
        }

        private IEnumerator SwarmSquidRoutine()
        {
            float t = 0f;
            while (t < 5.0f && schoolOfFish != null && colossalSquid != null)
            {
                t += Time.deltaTime;
                Vector3 target = colossalSquid.transform.position + Vector3.up * 2.8f + new Vector3(Mathf.Cos(t * 4f) * 2.2f, Mathf.Sin(t * 5f) * 0.8f, Mathf.Sin(t * 4f) * 2.2f);
                schoolOfFish.position = Vector3.Lerp(schoolOfFish.position, target, 6f * Time.deltaTime);
                yield return null;
            }
        }

        private IEnumerator SquidDeathSunriseRoutine()
        {
            currentStage = Level2Stage.VictoryEnding;
            if (bossBarRoot != null) bossBarRoot.SetActive(false);
            if (colossalSquid != null) ObjectiveMarker.Remove(colossalSquid.gameObject);

            if (blindScreenOverlay != null)
            {
                blindScreenOverlay.gameObject.SetActive(true);
                blindScreenOverlay.color = new Color(0.95f, 0.98f, 1f, 1f);
            }

            yield return new WaitForSeconds(2.0f);

            GameAudioManager.Instance?.PlayCalmMusic();

            Color startFog = RenderSettings.fogColor;
            Color sunriseFog = new Color(0.18f, 0.42f, 0.55f, 1f);
            float startDensity = RenderSettings.fogDensity;
            Color startAmbient = RenderSettings.ambientLight;
            Color sunriseAmbient = new Color(0.28f, 0.38f, 0.48f, 1f);
            Color startSunCol = mainDirectionalLight != null ? mainDirectionalLight.color : Color.white;
            Color sunriseSunCol = new Color(1.0f, 0.78f, 0.55f);
            float startSunInt = mainDirectionalLight != null ? mainDirectionalLight.intensity : 0.85f;

            float fadeDur = 3.5f;
            float t = 0f;
            while (t < fadeDur)
            {
                t += Time.deltaTime;
                float k = Mathf.SmoothStep(0f, 1f, t / fadeDur);
                if (blindScreenOverlay != null)
                {
                    blindScreenOverlay.color = new Color(0.95f, 0.98f, 1f, Mathf.Clamp01(1f - k * 1.3f));
                }
                RenderSettings.fogColor = Color.Lerp(startFog, sunriseFog, k);
                RenderSettings.fogDensity = Mathf.Lerp(startDensity, 0.009f, k);
                RenderSettings.ambientLight = Color.Lerp(startAmbient, sunriseAmbient, k);
                if (mainDirectionalLight != null)
                {
                    mainDirectionalLight.color = Color.Lerp(startSunCol, sunriseSunCol, k);
                    mainDirectionalLight.intensity = Mathf.Lerp(startSunInt, 2.1f, k);
                }
                yield return null;
            }

            if (blindScreenOverlay != null) blindScreenOverlay.gameObject.SetActive(false);
            UpdateObjective("<color=#FFD700>Victory!</color> Early sunrise breaks over the Coral Reef.");

            if (DialogueManager.Instance != null)
            {
                DialogueManager.Instance.StartDialogue(new List<DialogueLine>
                {
                    new DialogueLine
                    {
                        speakerName = "Hermit Crab",
                        speakerColor = new Color(1f, 0.65f, 0.25f),
                        text = "It's over... Look at the early sunrise breaking through the water. You saved the reef!"
                    }
                }, () =>
                {
                    UponHeavyTides.Core.CreditsUI.Instance?.ShowCredits(true);
                });
            }
            else
            {
                UponHeavyTides.Core.CreditsUI.Instance?.ShowCredits(true);
            }
        }

        private IEnumerator FlashScreenOverlay(Image img, Color startColor, float duration)
        {
            if (img == null) yield break;
            img.gameObject.SetActive(true);
            img.color = startColor;
            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                Color c = startColor;
                c.a = Mathf.Lerp(startColor.a, 0f, t / duration);
                img.color = c;
                yield return null;
            }
            img.gameObject.SetActive(false);
        }

        private void SpawnCrabBloodParticles(Vector3 center)
        {
            GameObject psObj = new GameObject("CrabBloodSplatterVFX");
            psObj.transform.position = center;
            var ps = psObj.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.duration = 1.2f;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(3f, 9f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.15f, 0.4f);
            main.gravityModifier = 0.6f;
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.75f, 0.04f, 0.08f), new Color(0.45f, 0.02f, 0.1f));
            main.stopAction = ParticleSystemStopAction.Destroy;
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 65) });
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.4f;
            ps.Play();
        }

        private void HandlePlayerDefeated()
        {
            if (PlayerMovement.Instance != null)
            {
                var cc = PlayerMovement.Instance.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
                PlayerMovement.Instance.transform.position = playerRespawnPoint;
                if (cc != null) cc.enabled = true;
            }
            if (PlayerCombat.Instance != null)
            {
                PlayerCombat.Instance.ResetHealth();
            }
            if (mantisShrimp != null && !mantisShrimp.IsDefeated)
            {
                mantisShrimp.ResetHealth();
            }
            if (colossalSquid != null && currentStage == Level2Stage.ColossalSquidFight && !colossalSquid.IsDefeated)
            {
                colossalSquid.HealPercentOfRemaining(0.10f);
            }
            UpdateObjective("Caught in the tide! Back on your feet — keep fighting!");
        }

        private void UpdateObjective(string text)
        {
            if (objectiveText != null) objectiveText.text = text;
        }

        private void UpdateBossBar(string bossName, float hp, float max)
        {
            if (bossBarRoot == null) return;
            bossBarRoot.SetActive(true);
            if (bossNameText != null) bossNameText.text = bossName;
            if (bossFillImage != null) bossFillImage.fillAmount = Mathf.Clamp01(hp / Mathf.Max(1f, max));
        }

        private void RefreshPlayerStatsHUD()
        {
            if (playerStatsText == null || PlayerCombat.Instance == null) return;
            string powerStr = GameState.HasPowerStrike
                ? "<color=#00FF99>[P] Power Strike</color>"
                : "<color=#778899>[P] Locked</color>";
            string shieldStr = GameState.ShellShieldBroken
                ? "<color=#888888>[Space] Shield (Broken)</color>"
                : "<color=#66FFCC>[Space] Shield</color>";
            playerStatsText.text =
                $"HP: {Mathf.CeilToInt(PlayerCombat.Instance.CurrentHp)}/{Mathf.CeilToInt(PlayerCombat.Instance.MaxHp)}  |  " +
                $"<color=#FFD700>[RMB] Punch</color>  |  {shieldStr}  |  <color=#77EEFF>[Scroll] Dodge/Roll</color>  |  <color=#FF9966>[LMB] Kick</color>  |  {powerStr}";
        }

        private Image CreateFullScreenOverlay(Transform parent, string name)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            var r = obj.AddComponent<RectTransform>();
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = Vector2.zero;
            r.offsetMax = Vector2.zero;
            var img = obj.AddComponent<Image>();
            img.raycastTarget = false;
            obj.SetActive(false);
            return img;
        }

        private void BuildRuntimeHUD()
        {
            GameObject canvasObj = new GameObject("Level2_HUD_Canvas");
            canvasObj.transform.SetParent(transform);
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 55;
            var scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            canvasObj.AddComponent<GraphicRaycaster>();

            bloodSplatterOverlay = CreateFullScreenOverlay(canvasObj.transform, "BloodSplatterScreenOverlay");
            blindScreenOverlay = CreateFullScreenOverlay(canvasObj.transform, "BlindScreenOverlay");

            GameObject banner = new GameObject("ObjectiveBanner");
            banner.transform.SetParent(canvasObj.transform, false);
            var bRect = banner.AddComponent<RectTransform>();
            bRect.anchorMin = new Vector2(0.14f, 0.90f);
            bRect.anchorMax = new Vector2(0.86f, 0.97f);
            bRect.offsetMin = Vector2.zero;
            bRect.offsetMax = Vector2.zero;
            banner.AddComponent<Image>().color = new Color(0.03f, 0.12f, 0.22f, 0.88f);

            GameObject objTxt = new GameObject("ObjectiveText");
            objTxt.transform.SetParent(banner.transform, false);
            var tRect = objTxt.AddComponent<RectTransform>();
            tRect.anchorMin = new Vector2(0.02f, 0f);
            tRect.anchorMax = new Vector2(0.98f, 1f);
            tRect.offsetMin = Vector2.zero;
            tRect.offsetMax = Vector2.zero;
            objectiveText = objTxt.AddComponent<TextMeshProUGUI>();
            objectiveText.fontSize = 20;
            objectiveText.fontStyle = FontStyles.Bold;
            objectiveText.color = Color.white;
            objectiveText.alignment = TextAlignmentOptions.Center;

            bossBarRoot = new GameObject("BossHealthBar");
            bossBarRoot.transform.SetParent(canvasObj.transform, false);
            var bossRect = bossBarRoot.AddComponent<RectTransform>();
            bossRect.anchorMin = new Vector2(0.28f, 0.82f);
            bossRect.anchorMax = new Vector2(0.72f, 0.875f);
            bossRect.offsetMin = Vector2.zero;
            bossRect.offsetMax = Vector2.zero;
            bossBarRoot.AddComponent<Image>().color = new Color(0.05f, 0.05f, 0.1f, 0.85f);

            GameObject fillObj = new GameObject("BossFill");
            fillObj.transform.SetParent(bossBarRoot.transform, false);
            var fRect = fillObj.AddComponent<RectTransform>();
            fRect.anchorMin = new Vector2(0.01f, 0.12f);
            fRect.anchorMax = new Vector2(0.99f, 0.55f);
            fRect.offsetMin = Vector2.zero;
            fRect.offsetMax = Vector2.zero;
            bossFillImage = fillObj.AddComponent<Image>();
            bossFillImage.sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0.5f));
            bossFillImage.color = new Color(0.92f, 0.22f, 0.35f, 1f);
            bossFillImage.type = Image.Type.Filled;
            bossFillImage.fillMethod = Image.FillMethod.Horizontal;

            GameObject bNameObj = new GameObject("BossName");
            bNameObj.transform.SetParent(bossBarRoot.transform, false);
            var bnRect = bNameObj.AddComponent<RectTransform>();
            bnRect.anchorMin = new Vector2(0.02f, 0.55f);
            bnRect.anchorMax = new Vector2(0.98f, 0.98f);
            bnRect.offsetMin = Vector2.zero;
            bnRect.offsetMax = Vector2.zero;
            bossNameText = bNameObj.AddComponent<TextMeshProUGUI>();
            bossNameText.fontSize = 18;
            bossNameText.fontStyle = FontStyles.Bold;
            bossNameText.color = Color.white;
            bossNameText.alignment = TextAlignmentOptions.Center;
            bossBarRoot.SetActive(false);

            GameObject statsObj = new GameObject("PlayerStatsPanel");
            statsObj.transform.SetParent(canvasObj.transform, false);
            var sRect = statsObj.AddComponent<RectTransform>();
            sRect.anchorMin = new Vector2(0.12f, 0.02f);
            sRect.anchorMax = new Vector2(0.88f, 0.07f);
            sRect.offsetMin = Vector2.zero;
            sRect.offsetMax = Vector2.zero;
            statsObj.AddComponent<Image>().color = new Color(0.03f, 0.10f, 0.18f, 0.82f);

            GameObject stTxt = new GameObject("StatsText");
            stTxt.transform.SetParent(statsObj.transform, false);
            var stRect = stTxt.AddComponent<RectTransform>();
            stRect.anchorMin = new Vector2(0.02f, 0f);
            stRect.anchorMax = new Vector2(0.98f, 1f);
            stRect.offsetMin = Vector2.zero;
            stRect.offsetMax = Vector2.zero;
            playerStatsText = stTxt.AddComponent<TextMeshProUGUI>();
            playerStatsText.fontSize = 18;
            playerStatsText.color = Color.white;
            playerStatsText.alignment = TextAlignmentOptions.Center;

            endingOverlay = new GameObject("EndingOverlay");
            endingOverlay.transform.SetParent(canvasObj.transform, false);
            var eRect = endingOverlay.AddComponent<RectTransform>();
            eRect.anchorMin = Vector2.zero;
            eRect.anchorMax = Vector2.one;
            eRect.offsetMin = Vector2.zero;
            eRect.offsetMax = Vector2.zero;
            endingOverlay.AddComponent<Image>().color = new Color(0.02f, 0.08f, 0.14f, 0.92f);

            GameObject endTxtObj = new GameObject("EndingTitle");
            endTxtObj.transform.SetParent(endingOverlay.transform, false);
            var etRect = endTxtObj.AddComponent<RectTransform>();
            etRect.anchorMin = new Vector2(0.1f, 0.25f);
            etRect.anchorMax = new Vector2(0.9f, 0.75f);
            etRect.offsetMin = Vector2.zero;
            etRect.offsetMax = Vector2.zero;
            var endTmp = endTxtObj.AddComponent<TextMeshProUGUI>();
            endTmp.text = "UPON HEAVY TIDES\n\n<size=28>Thank you for playing!\nInspired by the reef, a new marine biologist's journey begins.</size>";
            endTmp.fontSize = 52;
            endTmp.fontStyle = FontStyles.Bold;
            endTmp.color = new Color(0.75f, 0.95f, 1f);
            endTmp.alignment = TextAlignmentOptions.Center;
            endingOverlay.SetActive(false);
        }
    }
}
