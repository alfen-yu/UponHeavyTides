using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

namespace UponHeavyTides.Core
{
    public class PauseMenu : MonoBehaviour
    {
        public static PauseMenu Instance { get; private set; }

        private GameObject menuPanel;
        private GameObject startPanel;
        private static bool startMenuShownOnce = false;
        private bool isPaused = false;
        public bool IsPaused => isPaused || (startPanel != null && startPanel.activeSelf);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void EnsureInstance()
        {
            if (Instance != null) return;
            GameObject obj = new GameObject("PauseMenu");
            obj.AddComponent<PauseMenu>();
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
            SceneManager.sceneLoaded += OnSceneLoaded;
            EnsureEventSystem();
            BuildUI();
            BuildStartMenuUI();
            SetPaused(false);
            if (!startMenuShownOnce && SceneManager.GetActiveScene().name == "Level0")
            {
                ShowStartMenu();
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                SceneManager.sceneLoaded -= OnSceneLoaded;
            }
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            EnsureEventSystem();
            SetPaused(false);
        }

        private void EnsureEventSystem()
        {
            var es = FindFirstObjectByType<EventSystem>();
            if (es == null)
            {
                GameObject esObj = new GameObject("EventSystem");
                es = esObj.AddComponent<EventSystem>();
                var module = esObj.AddComponent<InputSystemUIInputModule>();
                if (module.actionsAsset == null) module.AssignDefaultActions();
            }
            else if (es.GetComponent<InputSystemUIInputModule>() == null)
            {
                var legacy = es.GetComponent<StandaloneInputModule>();
                if (legacy != null) Destroy(legacy);
                var module = es.gameObject.AddComponent<InputSystemUIInputModule>();
                if (module.actionsAsset == null) module.AssignDefaultActions();
            }
        }

        private void Update()
        {
            if (startPanel != null && startPanel.activeSelf && GameInput.PadStartPressed)
            {
                StartGameFromMenu();
                return;
            }

            if (GameInput.PausePressed)
            {
                SetPaused(!isPaused);
            }
        }

        private void FocusActiveMenu()
        {
            if (startPanel != null && startPanel.activeSelf) GameInput.FocusFirstButton(startPanel);
            else if (menuPanel != null && menuPanel.activeSelf) GameInput.FocusFirstButton(menuPanel);
        }

        public void SetPaused(bool paused)
        {
            isPaused = paused;
            if (paused) EnsureEventSystem();
            if (menuPanel != null) menuPanel.SetActive(paused);
            if (paused) FocusActiveMenu();
            Time.timeScale = paused ? 0f : 1f;
            Cursor.lockState = paused ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = paused;
        }

        public void ResumeGame()
        {
            SetPaused(false);
        }

        public void RestartLevel()
        {
            SetPaused(false);
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        public void ReturnToMainMenuLevel0()
        {
            startMenuShownOnce = false;
            SetPaused(false);
            SceneManager.LoadScene("Level0");
        }

        public void QuitGame()
        {
            Time.timeScale = 1f;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void BuildUI()
        {
            GameObject canvasObj = new GameObject("PauseMenu_Canvas");
            canvasObj.transform.SetParent(transform, false);
            var canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            canvasObj.AddComponent<GraphicRaycaster>();

            menuPanel = new GameObject("PausePanel");
            menuPanel.transform.SetParent(canvasObj.transform, false);
            var bgRect = menuPanel.AddComponent<RectTransform>();
            bgRect.anchorMin = Vector2.zero;
            bgRect.anchorMax = Vector2.one;
            bgRect.offsetMin = Vector2.zero;
            bgRect.offsetMax = Vector2.zero;
            menuPanel.AddComponent<Image>().color = new Color(0.01f, 0.06f, 0.12f, 0.78f);

            GameObject card = new GameObject("MenuCard");
            card.transform.SetParent(menuPanel.transform, false);
            var cardRect = card.AddComponent<RectTransform>();
            cardRect.anchorMin = new Vector2(0.36f, 0.25f);
            cardRect.anchorMax = new Vector2(0.64f, 0.75f);
            cardRect.offsetMin = Vector2.zero;
            cardRect.offsetMax = Vector2.zero;
            card.AddComponent<Image>().color = new Color(0.04f, 0.14f, 0.22f, 0.96f);

            GameObject titleObj = new GameObject("Title");
            titleObj.transform.SetParent(card.transform, false);
            var tRect = titleObj.AddComponent<RectTransform>();
            tRect.anchorMin = new Vector2(0.05f, 0.76f);
            tRect.anchorMax = new Vector2(0.95f, 0.94f);
            tRect.offsetMin = Vector2.zero;
            tRect.offsetMax = Vector2.zero;
            var title = titleObj.AddComponent<TextMeshProUGUI>();
            title.text = "PAUSED";
            title.fontSize = 36;
            title.fontStyle = FontStyles.Bold;
            title.color = new Color(0.3f, 0.95f, 1f);
            title.alignment = TextAlignmentOptions.Center;

            CreateButton(card.transform, "Resume", 0.62f, 0.74f, ResumeGame);
            CreateButton(card.transform, "Restart Level", 0.47f, 0.59f, RestartLevel);
            CreateButton(card.transform, "Main Menu (Level 0)", 0.32f, 0.44f, ReturnToMainMenuLevel0);
            CreateButton(card.transform, "Credits & Licenses", 0.17f, 0.29f, OpenCreditsFromMenu);
            CreateButton(card.transform, "Quit Game", 0.03f, 0.14f, QuitGame);
        }

        private void ShowStartMenu()
        {
            startMenuShownOnce = true;
            if (startPanel != null) startPanel.SetActive(true);
            Time.timeScale = 0f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            FocusActiveMenu();
        }

        private void StartGameFromMenu()
        {
            if (startPanel != null) startPanel.SetActive(false);
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private void OpenCreditsFromMenu()
        {
            if (CreditsUI.Instance != null)
            {
                CreditsUI.Instance.ShowCredits(false, () =>
                {
                    if (isPaused || (startPanel != null && startPanel.activeSelf))
                    {
                        Time.timeScale = 0f;
                        Cursor.lockState = CursorLockMode.None;
                        Cursor.visible = true;
                        FocusActiveMenu();
                    }
                });
            }
        }

        private void BuildStartMenuUI()
        {
            GameObject canvasObj = new GameObject("StartMenu_Canvas");
            canvasObj.transform.SetParent(transform, false);
            var canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 105;
            var scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            canvasObj.AddComponent<GraphicRaycaster>();

            startPanel = new GameObject("StartPanel");
            startPanel.transform.SetParent(canvasObj.transform, false);
            var bgRect = startPanel.AddComponent<RectTransform>();
            bgRect.anchorMin = Vector2.zero;
            bgRect.anchorMax = Vector2.one;
            bgRect.offsetMin = Vector2.zero;
            bgRect.offsetMax = Vector2.zero;
            startPanel.AddComponent<Image>().color = new Color(0.01f, 0.05f, 0.11f, 0.86f);

            GameObject card = new GameObject("StartCard");
            card.transform.SetParent(startPanel.transform, false);
            var cardRect = card.AddComponent<RectTransform>();
            cardRect.anchorMin = new Vector2(0.32f, 0.22f);
            cardRect.anchorMax = new Vector2(0.68f, 0.78f);
            cardRect.offsetMin = Vector2.zero;
            cardRect.offsetMax = Vector2.zero;
            card.AddComponent<Image>().color = new Color(0.03f, 0.13f, 0.22f, 0.96f);
            var outline = card.AddComponent<Outline>();
            outline.effectColor = new Color(0.25f, 0.9f, 1f, 0.85f);
            outline.effectDistance = new Vector2(3f, 3f);

            GameObject titleObj = new GameObject("Title");
            titleObj.transform.SetParent(card.transform, false);
            var tRect = titleObj.AddComponent<RectTransform>();
            tRect.anchorMin = new Vector2(0.05f, 0.70f);
            tRect.anchorMax = new Vector2(0.95f, 0.92f);
            tRect.offsetMin = Vector2.zero;
            tRect.offsetMax = Vector2.zero;
            var title = titleObj.AddComponent<TextMeshProUGUI>();
            title.text = "UPON HEAVY TIDES";
            title.fontSize = 40;
            title.fontStyle = FontStyles.Bold;
            title.color = new Color(0.3f, 0.95f, 1f);
            title.alignment = TextAlignmentOptions.Center;

            CreateButton(card.transform, "Start Game", 0.46f, 0.62f, StartGameFromMenu);
            CreateButton(card.transform, "Credits & Licenses", 0.26f, 0.42f, OpenCreditsFromMenu);
            CreateButton(card.transform, "Quit Game", 0.06f, 0.22f, QuitGame);

            startPanel.SetActive(false);
        }

        private void CreateButton(Transform parent, string label, float yMin, float yMax, UnityEngine.Events.UnityAction onClick)
        {
            GameObject btnObj = new GameObject($"Btn_{label}");
            btnObj.transform.SetParent(parent, false);
            var r = btnObj.AddComponent<RectTransform>();
            r.anchorMin = new Vector2(0.12f, yMin);
            r.anchorMax = new Vector2(0.88f, yMax);
            r.offsetMin = Vector2.zero;
            r.offsetMax = Vector2.zero;

            var img = btnObj.AddComponent<Image>();
            img.color = new Color(0.08f, 0.28f, 0.42f, 1f);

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
            tmp.fontSize = 22;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = Color.white;
            tmp.alignment = TextAlignmentOptions.Center;
        }
    }
}
