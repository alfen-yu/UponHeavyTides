using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;
using UponHeavyTides.Core;

namespace UponHeavyTides.Interaction
{
    public class ControlsHUD : MonoBehaviour
    {
        public static ControlsHUD Instance { get; private set; }

        [SerializeField] private float tempShowDuration = 3.0f;

        private GameObject panelObj;
        private Image panelBg;
        private Outline panelGlowOutline;
        private TextMeshProUGUI controlsText;
        private float hideTimer = -1f;
        private bool isTutorialVisible = false;
        private bool isCombatGlowActive = false;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            CreateHUD();
        }

        private void Start()
        {
            string sceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            if (sceneName == "Level0")
            {
                ShowPersistentTutorial();
            }
            else
            {
                SetVisible(false);
            }
        }

        private void Update()
        {
            if (UponHeavyTides.Core.GameInput.HudTogglePressed)
            {
                ShowTemporarily(tempShowDuration);
            }

            if (isCombatGlowActive && panelGlowOutline != null)
            {
                float pulse = 0.55f + 0.45f * Mathf.PingPong(Time.time * 3.0f, 1f);
                panelGlowOutline.effectColor = new Color(0.1f, 0.95f, 1f, pulse);
            }

            if (!isTutorialVisible && hideTimer > 0f)
            {
                hideTimer -= Time.deltaTime;
                if (hideTimer <= 0f)
                {
                    hideTimer = -1f;
                    isCombatGlowActive = false;
                    if (panelGlowOutline != null) panelGlowOutline.enabled = false;
                    if (panelBg != null) panelBg.color = new Color(0.02f, 0.08f, 0.12f, 0.82f);
                    SetVisible(false);
                }
            }
        }

        public void ShowPersistentTutorial()
        {
            isTutorialVisible = true;
            isCombatGlowActive = false;
            hideTimer = -1f;
            SetStandardText();
            SetVisible(true);
        }

        public void HideAfterTutorial()
        {
            isTutorialVisible = false;
            isCombatGlowActive = false;
            hideTimer = -1f;
            SetVisible(false);
        }

        public void ShowTemporarily(float duration = 3.0f)
        {
            isTutorialVisible = false;
            hideTimer = Mathf.Max(hideTimer, duration);
            SetVisible(true);
        }

        public void ShowCombatControls(bool powerStrikeUnlocked, float duration = 35f)
        {
            isTutorialVisible = false;
            isCombatGlowActive = true;
            hideTimer = Mathf.Max(30f, duration);

            if (panelBg != null) panelBg.color = new Color(0.04f, 0.18f, 0.24f, 0.92f);
            if (panelGlowOutline != null) panelGlowOutline.enabled = true;

            if (controlsText != null)
            {
                string powerKey = GameInput.WithPad("P", GameInput.Label(PadButton.North));
                string keyP = powerStrikeUnlocked
                    ? "<color=#00FF99>[" + powerKey + "] Power Strike (15 dmg, 50%)</color>\n"
                    : "<color=#778899>[" + powerKey + "] Power Strike (Locked)</color>\n";

                controlsText.text =
                    "<color=#00FFCC><b>COMBAT CONTROLS</b></color>\n" +
                    "<color=#FFD700>[" + GameInput.WithPad("Left Click", GameInput.Label(PadButton.RightShoulder)) + "]</color> Kick (10 dmg, 50%)\n" +
                    "<color=#FFD700>[" + GameInput.WithPad("Right Click", GameInput.Label(PadButton.RightTrigger)) + "]</color> Punch (5 dmg, 50%)\n" +
                    "<color=#FFD700>[" + GameInput.WithPad("Space", GameInput.Label(PadButton.South)) + " (Hold)]</color> Shield\n" +
                    "<color=#FFD700>[" + GameInput.WithPad("Scroll Wheel", GameInput.Label(PadButton.East)) + "]</color> Dodge & Roll\n" +
                    keyP +
                    "<color=#A0D8EF>[" + GameInput.WithPad("H", "D-pad Up") + "]</color> Toggle Controls";
            }

            SetVisible(true);
        }

        private void SetStandardText()
        {
            if (controlsText == null) return;
            controlsText.text =
                "<color=#00FFCC><b>CONTROLS</b></color>\n" +
                "<color=#FFD700>[" + GameInput.WithPad("WASD / Arrows", "L Stick") + "]</color> Move\n" +
                "<color=#FFD700>[" + GameInput.WithPad("Mouse", "R Stick") + "]</color> Look Around\n" +
                "<color=#FFD700>[" + GameInput.WithPad("Space", GameInput.Label(PadButton.South)) + "]</color> Jump\n" +
                "<color=#FFD700>[" + GameInput.WithPad("E", GameInput.Label(PadButton.West)) + "]</color> Talk / Continue\n" +
                "<color=#FFD700>[" + GameInput.WithPad("N", GameInput.Label(PadButton.Select)) + "]</color> Open/Close Notebook\n" +
                "<color=#A0D8EF>[" + GameInput.WithPad("H", "D-pad Up") + "]</color> Toggle Controls (3s)";
        }

        private void SetVisible(bool visible)
        {
            if (panelObj != null)
            {
                panelObj.SetActive(visible);
            }
        }

        private void CreateHUD()
        {
            GameObject canvasObj = new GameObject("ControlsHUD_Canvas");
            canvasObj.transform.SetParent(transform);
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 55;

            var scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            canvasObj.AddComponent<GraphicRaycaster>();

            panelObj = new GameObject("ControlsPanel");
            panelObj.transform.SetParent(canvasObj.transform, false);
            RectTransform rect = panelObj.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.02f, 0.60f);
            rect.anchorMax = new Vector2(0.24f, 0.87f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            panelBg = panelObj.AddComponent<Image>();
            panelBg.color = new Color(0.02f, 0.08f, 0.12f, 0.82f);

            panelGlowOutline = panelObj.AddComponent<Outline>();
            panelGlowOutline.effectColor = new Color(0.1f, 0.95f, 1f, 0.9f);
            panelGlowOutline.effectDistance = new Vector2(4f, 4f);
            panelGlowOutline.enabled = false;

            GameObject textObj = new GameObject("ControlsText");
            textObj.transform.SetParent(panelObj.transform, false);
            RectTransform tRect = textObj.AddComponent<RectTransform>();
            tRect.anchorMin = new Vector2(0.07f, 0.07f);
            tRect.anchorMax = new Vector2(0.93f, 0.93f);
            tRect.offsetMin = Vector2.zero;
            tRect.offsetMax = Vector2.zero;

            controlsText = textObj.AddComponent<TextMeshProUGUI>();
            controlsText.fontSize = 18;
            controlsText.color = Color.white;
            controlsText.alignment = TextAlignmentOptions.TopLeft;
            SetStandardText();
        }
    }
}
