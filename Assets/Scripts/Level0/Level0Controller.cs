using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UponHeavyTides.Interaction;

namespace UponHeavyTides.Level0
{
    public class Level0Controller : MonoBehaviour
    {
        public static Level0Controller Instance { get; private set; }

        [Header("State")]
        public int collectiblesCollected = 0;
        public int totalCollectibles = 6;
        public bool hasMetElderTurtle = false;
        public bool hasDiscoveredClue = false;

        [Header("Inspector Bound UI Elements (Pre-existing Scene Canvas)")]
        [SerializeField] private Canvas hudCanvas;
        [SerializeField] private TextMeshProUGUI objectiveText;
        [SerializeField] private GameObject collectiblesContainer;
        [SerializeField] private TextMeshProUGUI collectiblesCounterText;
        [SerializeField] private GameObject cluePopupPanel;
        [SerializeField] private TextMeshProUGUI clueTitleText;
        [SerializeField] private TextMeshProUGUI clueBodyText;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            if (GetComponent<Level0StoryFlow>() == null)
            {
                gameObject.AddComponent<Level0StoryFlow>();
            }

            collectiblesCollected = 0;
            hasMetElderTurtle = false;
            hasDiscoveredClue = false;
            Level0Save.Save(0, false, false);

            EnsureHUD();
        }

        private void Start()
        {
            UponHeavyTides.Core.GameAudioManager.Instance?.PlayCalmMusic();
            UpdateObjective("Awakening: Talk to the nervous crab sheltering behind the rock.");
            UpdateCollectiblesUI();
        }

        public void UpdateObjective(string text)
        {
            if (objectiveText != null)
            {
                objectiveText.text = $"<color=#FFD700>[OBJECTIVE]</color> {text}";
            }
        }

        public void AddCollectible(string name)
        {
            collectiblesCollected = Mathf.Min(collectiblesCollected + 1, totalCollectibles);
            UpdateCollectiblesUI();
            Level0Save.Save(collectiblesCollected, hasMetElderTurtle, hasDiscoveredClue);

            if (collectiblesCollected >= totalCollectibles)
            {
                if (collectiblesContainer != null)
                {
                    collectiblesContainer.SetActive(false);
                }

                UpdateObjective("All 6 Shallows Relics gathered! Seek the School of Fish near the trench gateway to learn how to open it.");

                if (Level0StoryFlow.Instance != null)
                {
                    Level0StoryFlow.Instance.OnAllCollectiblesGathered();
                }
            }
            else
            {
                if (DialogueManager.Instance != null && !DialogueManager.Instance.IsDialogueActive && collectiblesCollected == 1)
                {
                    DialogueManager.Instance.StartDialogue(new List<DialogueLine>
                    {
                        new DialogueLine
                        {
                            speakerName = "Crab Companion",
                            speakerColor = new Color(1f, 0.65f, 0.3f),
                            text = "Nice find! Gather all 6 sunlit pearls so we can show the School of Fish!"
                        }
                    });
                }
            }
        }

        private void UpdateCollectiblesUI()
        {
            if (collectiblesCounterText != null)
            {
                collectiblesCounterText.text = $"Shallows Relics: {collectiblesCollected}/{totalCollectibles}";
            }
        }

        public void OnElderTurtleMet()
        {
            hasMetElderTurtle = true;
            UpdateObjective("The Way of the Water: Gather all 6 glowing Shallows Relics scattered across the reefs.");
            Level0Save.Save(collectiblesCollected, hasMetElderTurtle, hasDiscoveredClue);
        }

        public void OnClueDiscovered(string title, string content)
        {
            hasDiscoveredClue = true;
            UponHeavyTides.Core.GameAudioManager.Instance?.PlayClueRevealSFX();
            UpdateObjective("<color=#00FFCC>Clue Recorded!</color> Monster sucker mark found! Press [Enter] to enter Level 1.");

            Level0Save.Save(collectiblesCollected, hasMetElderTurtle, hasDiscoveredClue);

            foreach (var dt in FindObjectsByType<DialogueTrigger>(FindObjectsSortMode.None))
            {
                dt.enabled = false;
            }

            if (DialogueManager.Instance != null)
            {
                DialogueManager.Instance.StartDialogue(new List<DialogueLine>
                {
                    new DialogueLine
                    {
                        speakerName = "Crab Companion",
                        speakerColor = new Color(1f, 0.65f, 0.3f),
                        text = "Look at that massive hooked sucker scar! Your notebook recorded the first monster clue."
                    },
                    new DialogueLine
                    {
                        speakerName = "Crab Companion",
                        speakerColor = new Color(1f, 0.65f, 0.3f),
                        text = "Press [Enter] whenever you're ready to head into the Kelp Forest!"
                    }
                });
            }
        }

        private void EnsureHUD()
        {
            if (objectiveText != null && collectiblesCounterText != null) return;

            Canvas existingCanvas = FindFirstObjectByType<Canvas>();
            if (existingCanvas != null)
            {
                hudCanvas = existingCanvas;
                var tmpTexts = existingCanvas.GetComponentsInChildren<TextMeshProUGUI>(true);
                foreach (var t in tmpTexts)
                {
                    if (t.name.Contains("Objective") && objectiveText == null) objectiveText = t;
                    if (t.name.Contains("Collectible") && collectiblesCounterText == null)
                    {
                        collectiblesCounterText = t;
                        collectiblesContainer = t.transform.parent.gameObject;
                    }
                }
            }

            if (objectiveText != null && collectiblesCounterText != null) return;

            GameObject hudCanvasObj = new GameObject("Level0_HUD_Canvas");
            hudCanvasObj.transform.SetParent(transform);
            hudCanvas = hudCanvasObj.AddComponent<Canvas>();
            hudCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            hudCanvas.sortingOrder = 50;

            var scaler = hudCanvasObj.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            hudCanvasObj.AddComponent<UnityEngine.UI.GraphicRaycaster>();

            GameObject objContainer = new GameObject("ObjectiveContainer");
            objContainer.transform.SetParent(hudCanvasObj.transform, false);
            RectTransform objRect = objContainer.AddComponent<RectTransform>();
            objRect.anchorMin = new Vector2(0.02f, 0.90f);
            objRect.anchorMax = new Vector2(0.60f, 0.98f);
            objRect.offsetMin = Vector2.zero;
            objRect.offsetMax = Vector2.zero;
            var objBg = objContainer.AddComponent<UnityEngine.UI.Image>();
            objBg.color = new Color(0.02f, 0.08f, 0.12f, 0.75f);

            GameObject objTextObj = new GameObject("ObjectiveText");
            objTextObj.transform.SetParent(objContainer.transform, false);
            RectTransform tRect = objTextObj.AddComponent<RectTransform>();
            tRect.anchorMin = new Vector2(0.03f, 0.1f);
            tRect.anchorMax = new Vector2(0.97f, 0.9f);
            tRect.offsetMin = Vector2.zero;
            tRect.offsetMax = Vector2.zero;
            objectiveText = objTextObj.AddComponent<TextMeshProUGUI>();
            objectiveText.fontSize = 20;
            objectiveText.color = Color.white;
            objectiveText.text = "Loading Objective...";

            collectiblesContainer = new GameObject("CollectiblesContainer");
            collectiblesContainer.transform.SetParent(hudCanvasObj.transform, false);
            RectTransform colRect = collectiblesContainer.AddComponent<RectTransform>();
            colRect.anchorMin = new Vector2(0.78f, 0.90f);
            colRect.anchorMax = new Vector2(0.98f, 0.98f);
            colRect.offsetMin = Vector2.zero;
            colRect.offsetMax = Vector2.zero;
            var colBg = collectiblesContainer.AddComponent<UnityEngine.UI.Image>();
            colBg.color = new Color(0.02f, 0.08f, 0.12f, 0.75f);

            GameObject colTextObj = new GameObject("CollectiblesText");
            colTextObj.transform.SetParent(collectiblesContainer.transform, false);
            RectTransform ctRect = colTextObj.AddComponent<RectTransform>();
            ctRect.anchorMin = new Vector2(0.05f, 0.1f);
            ctRect.anchorMax = new Vector2(0.95f, 0.9f);
            ctRect.offsetMin = Vector2.zero;
            ctRect.offsetMax = Vector2.zero;
            collectiblesCounterText = colTextObj.AddComponent<TextMeshProUGUI>();
            collectiblesCounterText.fontSize = 20;
            collectiblesCounterText.color = new Color(1f, 0.85f, 0.3f);
            collectiblesCounterText.alignment = TextAlignmentOptions.Center;
            collectiblesCounterText.text = $"Shallows Relics: {collectiblesCollected}/{totalCollectibles}";
        }

        private void Update()
        {
            if (hasDiscoveredClue)
            {
                if (DialogueManager.Instance != null && DialogueManager.Instance.IsDialogueActive)
                {
                    return;
                }

                var kb = UnityEngine.InputSystem.Keyboard.current;
                bool enterPressed = kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame);
                if (enterPressed)
                {
                    UnityEngine.SceneManagement.SceneManager.LoadScene("Level1");
                }
            }
        }
    }
}
