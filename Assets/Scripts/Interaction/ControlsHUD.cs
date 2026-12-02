using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

namespace UponHeavyTides.Interaction
{
    public class ControlsHUD : MonoBehaviour
    {
        public static ControlsHUD Instance { get; private set; }

        [SerializeField] private float tempShowDuration = 3.0f;

        private GameObject panelObj;
        private TextMeshProUGUI controlsText;
        private float hideTimer = -1f;
        private bool isTutorialVisible = false;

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
            var kb = Keyboard.current;
            if (kb != null && kb.hKey.wasPressedThisFrame)
            {
                ShowTemporarily(tempShowDuration);
            }

            if (!isTutorialVisible && hideTimer > 0f)
            {
                hideTimer -= Time.deltaTime;
                if (hideTimer <= 0f)
                {
                    hideTimer = -1f;
                    SetVisible(false);
                }
            }
        }

        public void ShowPersistentTutorial()
        {
            isTutorialVisible = true;
            hideTimer = -1f;
            SetVisible(true);
        }

        public void HideAfterTutorial()
        {
            isTutorialVisible = false;
            hideTimer = -1f;
            SetVisible(false);
        }

        public void ShowTemporarily(float duration = 3.0f)
        {
            isTutorialVisible = false;
            hideTimer = duration;
            SetVisible(true);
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

            var scaler = canvasObj.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            canvasObj.AddComponent<UnityEngine.UI.GraphicRaycaster>();

            panelObj = new GameObject("ControlsPanel");
            panelObj.transform.SetParent(canvasObj.transform, false);
            RectTransform rect = panelObj.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.02f, 0.62f);
            rect.anchorMax = new Vector2(0.22f, 0.87f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var bg = panelObj.AddComponent<UnityEngine.UI.Image>();
            bg.color = new Color(0.02f, 0.08f, 0.12f, 0.82f);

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
            controlsText.text =
                "<color=#00FFCC><b>CONTROLS</b></color>\n" +
                "<color=#FFD700>[WASD / Arrows]</color> Move\n" +
                "<color=#FFD700>[Mouse]</color> Look Around\n" +
                "<color=#FFD700>[Space]</color> Jump\n" +
                "<color=#FFD700>[E]</color> Talk / Continue\n" +
                "<color=#A0D8EF>[H]</color> Toggle Controls (3s)";
        }
    }
}
