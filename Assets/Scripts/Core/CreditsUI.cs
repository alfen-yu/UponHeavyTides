using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

namespace UponHeavyTides.Core
{
    public class CreditsUI : MonoBehaviour
    {
        public static CreditsUI Instance { get; private set; }

        private GameObject creditsPanel;
        private GameObject endingActionsRow;
        private System.Action onClosedCallback;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void EnsureInstance()
        {
            if (Instance != null) return;
            GameObject obj = new GameObject("CreditsUI");
            obj.AddComponent<CreditsUI>();
            DontDestroyOnLoad(obj);
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            BuildUI();
            if (creditsPanel != null) creditsPanel.SetActive(false);
        }

        public void ShowCredits(bool isGameEnding, System.Action onClosed = null)
        {
            onClosedCallback = onClosed;
            if (creditsPanel != null) creditsPanel.SetActive(true);
            if (endingActionsRow != null) endingActionsRow.SetActive(isGameEnding);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            Time.timeScale = 0f;
            GameInput.FocusFirstButton(creditsPanel);
        }

        public void HideCredits()
        {
            if (creditsPanel != null) creditsPanel.SetActive(false);
            if (PauseMenu.Instance == null || !PauseMenu.Instance.IsPaused)
            {
                Time.timeScale = 1f;
            }
            var cb = onClosedCallback;
            onClosedCallback = null;
            cb?.Invoke();
        }

        private void BuildUI()
        {
            GameObject canvasObj = new GameObject("Credits_Canvas");
            canvasObj.transform.SetParent(transform, false);
            var canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 120;
            var scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            canvasObj.AddComponent<GraphicRaycaster>();

            creditsPanel = new GameObject("CreditsPanel");
            creditsPanel.transform.SetParent(canvasObj.transform, false);
            var bgRect = creditsPanel.AddComponent<RectTransform>();
            bgRect.anchorMin = Vector2.zero;
            bgRect.anchorMax = Vector2.one;
            bgRect.offsetMin = Vector2.zero;
            bgRect.offsetMax = Vector2.zero;
            creditsPanel.AddComponent<Image>().color = new Color(0.01f, 0.05f, 0.10f, 0.92f);

            GameObject card = new GameObject("CreditsCard");
            card.transform.SetParent(creditsPanel.transform, false);
            var cr = card.AddComponent<RectTransform>();
            cr.anchorMin = new Vector2(0.18f, 0.10f);
            cr.anchorMax = new Vector2(0.82f, 0.90f);
            cr.offsetMin = Vector2.zero;
            cr.offsetMax = Vector2.zero;
            card.AddComponent<Image>().color = new Color(0.03f, 0.12f, 0.20f, 0.98f);
            var outline = card.AddComponent<Outline>();
            outline.effectColor = new Color(0.25f, 0.88f, 1f, 0.85f);
            outline.effectDistance = new Vector2(3f, 3f);

            GameObject titleObj = new GameObject("Title");
            titleObj.transform.SetParent(card.transform, false);
            var tr = titleObj.AddComponent<RectTransform>();
            tr.anchorMin = new Vector2(0.05f, 0.86f);
            tr.anchorMax = new Vector2(0.95f, 0.96f);
            tr.offsetMin = Vector2.zero;
            tr.offsetMax = Vector2.zero;
            var title = titleObj.AddComponent<TextMeshProUGUI>();
            title.text = "UPON HEAVY TIDES — CREDITS & ASSET LICENSES";
            title.fontSize = 30;
            title.fontStyle = FontStyles.Bold;
            title.color = new Color(0.35f, 0.95f, 1f);
            title.alignment = TextAlignmentOptions.Center;

            GameObject bodyObj = new GameObject("CreditsBody");
            bodyObj.transform.SetParent(card.transform, false);
            var br = bodyObj.AddComponent<RectTransform>();
            br.anchorMin = new Vector2(0.06f, 0.18f);
            br.anchorMax = new Vector2(0.94f, 0.84f);
            br.offsetMin = Vector2.zero;
            br.offsetMax = Vector2.zero;
            var body = bodyObj.AddComponent<TextMeshProUGUI>();
            body.fontSize = 18;
            body.color = new Color(0.92f, 0.96f, 1f);
            body.alignment = TextAlignmentOptions.TopLeft;
            body.text =
                "<color=#FFD700><b>DEVELOPMENT TEAM (CS 319 — Habib University)</b></color>\n" +
                "• Muhammad Ayub Ansari  |  Mahad Khoso  |  Yousuf\n\n" +
                "<color=#FFD700><b>3D MODELS, CHARACTERS & ENVIRONMENT ASSETS</b></color>\n" +
                "• Alstra Infinite — Fish PolyPack (Unity Asset Store Standard EULA)\n" +
                "• Rocks and Boulders 2 (Unity Asset Store Standard EULA)\n" +
                "• LowlyPoly — Free Stylized Rocks (Unity Asset Store Standard EULA)\n" +
                "• StylRocksMagic (Unity Asset Store Standard EULA)\n" +
                "• Splash of Color — Unique Photogrammetry Plants (Unity Asset Store Standard EULA)\n" +
                "• The Higalina Vault — Shields Vol. 1 & 2 (Unity Asset Store Standard EULA)\n" +
                "• Giant Squid & Mantis Shrimp 3D Models (CC / Standard Asset License)\n\n" +
                "<color=#FFD700><b>ANIMATIONS</b></color>\n" +
                "• Kevin Iglesias — Human Basic Motions Free (Unity Asset Store Standard EULA)\n" +
                "• Universal Animation Library [Standard] (CC0 / Standard License)\n\n" +
                "<color=#FFD700><b>AUDIO & MUSIC</b></color>\n" +
                "• Aila Scott — Free Music Pack (aquamarine_interlude, cobalt_suspense_LP)\n" +
                "• Casual Game Sounds U6 & Karugamo Sound Effects (Unity Asset Store Standard EULA)\n\n" +
                "<color=#FFD700><b>FONTS & UI</b></color>\n" +
                "• IM Fell English & UnifrakturCook (SIL Open Font License 1.1)\n" +
                "• Unity TextMesh Pro (Unity Companion License)";

            endingActionsRow = new GameObject("EndingActions");
            endingActionsRow.transform.SetParent(card.transform, false);
            var er = endingActionsRow.AddComponent<RectTransform>();
            er.anchorMin = new Vector2(0.06f, 0.04f);
            er.anchorMax = new Vector2(0.94f, 0.14f);
            er.offsetMin = Vector2.zero;
            er.offsetMax = Vector2.zero;

            CreateButton(endingActionsRow.transform, "Play Again (Level 0)", 0.02f, 0.48f, () =>
            {
                HideCredits();
                SceneManager.LoadScene("Level0");
            });
            CreateButton(endingActionsRow.transform, "Quit Game", 0.52f, 0.98f, () =>
            {
                Time.timeScale = 1f;
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
            });

            CreateButton(card.transform, "Close", 0.78f, 0.94f, HideCredits, 0.04f, 0.14f);
        }

        private void CreateButton(Transform parent, string label, float xMin, float xMax, UnityEngine.Events.UnityAction onClick, float yMin = 0f, float yMax = 1f)
        {
            GameObject btnObj = new GameObject($"Btn_{label}");
            btnObj.transform.SetParent(parent, false);
            var r = btnObj.AddComponent<RectTransform>();
            r.anchorMin = new Vector2(xMin, yMin);
            r.anchorMax = new Vector2(xMax, yMax);
            r.offsetMin = Vector2.zero;
            r.offsetMax = Vector2.zero;
            btnObj.AddComponent<Image>().color = new Color(0.08f, 0.30f, 0.45f, 1f);
            var btn = btnObj.AddComponent<Button>();
            btn.onClick.AddListener(onClick);

            GameObject txtObj = new GameObject("Label");
            txtObj.transform.SetParent(btnObj.transform, false);
            var tr = txtObj.AddComponent<RectTransform>();
            tr.anchorMin = Vector2.zero;
            tr.anchorMax = Vector2.one;
            tr.offsetMin = Vector2.zero;
            tr.offsetMax = Vector2.zero;
            var tmp = txtObj.AddComponent<TextMeshProUGUI>();
            tmp.text = label;
            tmp.fontSize = 20;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = Color.white;
            tmp.alignment = TextAlignmentOptions.Center;
        }
    }
}
