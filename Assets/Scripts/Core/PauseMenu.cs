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
        private bool isPaused = false;
        public bool IsPaused => isPaused;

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
            SetPaused(false);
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
                esObj.AddComponent<InputSystemUIInputModule>();
            }
            else if (es.GetComponent<InputSystemUIInputModule>() == null)
            {
                var legacy = es.GetComponent<StandaloneInputModule>();
                if (legacy != null) Destroy(legacy);
                es.gameObject.AddComponent<InputSystemUIInputModule>();
            }
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame)
            {
                SetPaused(!isPaused);
            }
        }

        public void SetPaused(bool paused)
        {
            isPaused = paused;
            if (paused) EnsureEventSystem();
            if (menuPanel != null) menuPanel.SetActive(paused);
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

            CreateButton(card.transform, "Resume", 0.56f, 0.70f, ResumeGame);
            CreateButton(card.transform, "Restart Level", 0.38f, 0.52f, RestartLevel);
            CreateButton(card.transform, "Main Menu (Level 0)", 0.20f, 0.34f, ReturnToMainMenuLevel0);
            CreateButton(card.transform, "Quit Game", 0.04f, 0.16f, QuitGame);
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
