using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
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
            MantisDefeated
        }

        [Header("Scene References")]
        [SerializeField] private Transform centerPlant;
        [SerializeField] private MantisShrimpBoss mantisShrimp;
        [SerializeField] private Vector3 playerRespawnPoint = new Vector3(0f, 1.05f, -19f);

        [Header("Audio Clips")]
        [SerializeField] private AudioClip coralReefMusic;
        [SerializeField] private AudioClip bossBattleMusic;

        private Level2Stage currentStage = Level2Stage.EnterReef;
        private TextMeshProUGUI objectiveText;
        private TextMeshProUGUI playerStatsText;
        private TextMeshProUGUI bossNameText;
        private GameObject bossBarRoot;
        private Image bossFillImage;
        private bool flowerDialogueTriggered = false;
        private bool mantisTriggered = false;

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
            GameAudioManager.Instance?.PlayMusicClip(coralReefMusic);

            if (mantisShrimp != null)
            {
                mantisShrimp.gameObject.SetActive(false);
            }

            if (centerPlant != null)
            {
                ObjectiveMarker.Attach(centerPlant.gameObject, new Vector3(0f, 4.2f, 0f), new Color(0.3f, 0.95f, 1f));
            }

            UpdateObjective("Coral Reef: Walk into the glowing flowers and explore toward the center plant.");
            RefreshPlayerStatsHUD();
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
            if (mantisShrimp == null)
            {
                mantisShrimp = FindFirstObjectByType<MantisShrimpBoss>(FindObjectsInactive.Include);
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

            UpdateObjective("Explore toward the main plant at the center of the reef.");
        }

        private void TriggerMantisShrimpAppearance()
        {
            mantisTriggered = true;
            currentStage = Level2Stage.MantisShrimpFight;

            if (centerPlant != null) ObjectiveMarker.Remove(centerPlant.gameObject);
            GameAudioManager.Instance?.PlayMusicClip(bossBattleMusic);

            if (mantisShrimp != null)
            {
                mantisShrimp.gameObject.SetActive(true);
                mantisShrimp.ActivateBoss();
                ObjectiveMarker.Attach(mantisShrimp.gameObject, new Vector3(0f, 3.0f, 0f), new Color(1f, 0.35f, 0.15f));
                UpdateBossBar("MANTIS SHRIMP", mantisShrimp.CurrentHp, mantisShrimp.MaxHp);
            }

            ControlsHUD.Instance?.ShowCombatControls(false, 35f);
            UpdateObjective("Mantis Shrimp Fight! [1] Punch | [2] Shield | [3] Dodge & Roll");
            RefreshPlayerStatsHUD();

            if (DialogueManager.Instance != null)
            {
                DialogueManager.Instance.StartDialogue(new List<DialogueLine>
                {
                    new DialogueLine
                    {
                        speakerName = "Hermit Crab",
                        speakerColor = new Color(1f, 0.55f, 0.3f),
                        text = "Look out! It's the Mantis Shrimp! Use [1] Punch, [2] Shield, and [3] Dodge & Roll!"
                    }
                });
            }
        }

        private void HandleMantisDefeated(bool protectedSchool)
        {
            currentStage = Level2Stage.MantisDefeated;
            if (mantisShrimp != null) ObjectiveMarker.Remove(mantisShrimp.gameObject);
            if (bossBarRoot != null) bossBarRoot.SetActive(false);

            GameState.HasPowerStrike = true;
            GameAudioManager.Instance?.PlayMusicClip(coralReefMusic);
            ControlsHUD.Instance?.ShowCombatControls(true, 35f);
            RefreshPlayerStatsHUD();

            UpdateObjective("<color=#00FFCC>Mantis Shrimp Defeated!</color> Power Strike unlocked on key [4]!");

            if (DialogueManager.Instance != null)
            {
                DialogueManager.Instance.StartDialogue(new List<DialogueLine>
                {
                    new DialogueLine
                    {
                        speakerName = "Crab Companion",
                        speakerColor = new Color(1f, 0.75f, 0.3f),
                        text = "You defeated the Mantis Shrimp! Power Strike is now unlocked on key [4]!"
                    }
                });
            }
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
                ? "<color=#00FF99>[4] Power Strike</color>"
                : "<color=#778899>[4] Locked</color>";
            string shieldStr = GameState.ShellShieldBroken
                ? "<color=#888888>[2] Shield (Broken)</color>"
                : "<color=#66FFCC>[2] Shield</color>";
            playerStatsText.text =
                $"HP: {Mathf.CeilToInt(PlayerCombat.Instance.CurrentHp)}/{Mathf.CeilToInt(PlayerCombat.Instance.MaxHp)}  |  " +
                $"<color=#FFD700>[1] Punch</color>  |  {shieldStr}  |  <color=#77EEFF>[3] Dodge/Roll</color>  |  <color=#FF9966>[5] Kick</color>  |  {powerStr}";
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
        }
    }
}
