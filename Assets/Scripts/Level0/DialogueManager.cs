using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;

namespace UponHeavyTides.Level0
{
    [System.Serializable]
    public class DialogueLine
    {
        public string speakerName;
        public Color speakerColor = Color.white;
        [TextArea(2, 5)] public string text;
    }

    public class DialogueManager : MonoBehaviour
    {
        public static DialogueManager Instance { get; private set; }
        public static DialogueManager instance => Instance;

        public void StartDialogue(string dialogue, string speaker = "Guide", Action onComplete = null, bool lockControls = true)
        {
            var line = new DialogueLine
            {
                speakerName = speaker,
                text = dialogue,
                speakerColor = Color.cyan
            };
            StartDialogue(new List<DialogueLine> { line }, onComplete, lockControls);
        }

        [Header("UI References")]
        [SerializeField] private GameObject dialoguePanel;
        [SerializeField] private TextMeshProUGUI speakerText;
        [SerializeField] private TextMeshProUGUI dialogueText;
        [SerializeField] private TextMeshProUGUI promptText;

        [Header("Settings")]
        [SerializeField] private float typingSpeed = 0.015f;

        private Queue<DialogueLine> linesQueue = new Queue<DialogueLine>();
        private bool isTyping = false;
        private bool lockControlsCurrent = true;
        private string currentFullLine = "";
        private Action onDialogueCompleted;
        private Coroutine typingCoroutine;

        public bool IsDialogueActive => dialoguePanel != null && dialoguePanel.activeSelf;
        public bool IsCharacterDialogueActive => IsDialogueActive && lockControlsCurrent;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            if (dialoguePanel == null)
            {
                CreateRuntimeUI();
            }

            if (dialoguePanel != null)
            {
                dialoguePanel.SetActive(false);
            }
        }

        private void Update()
        {
            if (!IsDialogueActive) return;

            bool advancePressed = false;
            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                advancePressed = keyboard.eKey.wasPressedThisFrame;
            }

            if (keyboard != null && keyboard.tabKey.wasPressedThisFrame)
            {
                if (typingCoroutine != null) StopCoroutine(typingCoroutine);
                isTyping = false;
                linesQueue.Clear();
                EndDialogue();
                return;
            }

            if (advancePressed)
            {
                if (isTyping)
                {
                    StopCoroutine(typingCoroutine);
                    dialogueText.text = currentFullLine;
                    isTyping = false;
                }
                else
                {
                    DisplayNextLine();
                }
            }
        }

        public void StartDialogue(IEnumerable<DialogueLine> lines, Action onComplete = null, bool lockControls = true)
        {
            linesQueue.Clear();
            bool hasCharacterSpeaker = false;
            foreach (var line in lines)
            {
                linesQueue.Enqueue(line);
                if (IsCharacterSpeaker(line.speakerName))
                {
                    hasCharacterSpeaker = true;
                }
            }

            lockControlsCurrent = lockControls && hasCharacterSpeaker;
            onDialogueCompleted = onComplete;

            if (dialoguePanel != null)
            {
                dialoguePanel.SetActive(true);
            }

            DisplayNextLine();
        }

        public void DisplayNextLine()
        {
            if (linesQueue.Count == 0)
            {
                EndDialogue();
                return;
            }

            DialogueLine line = linesQueue.Dequeue();
            if (speakerText != null)
            {
                speakerText.text = line.speakerName;
                speakerText.color = line.speakerColor;
            }

            currentFullLine = line.text;

            if (typingCoroutine != null) StopCoroutine(typingCoroutine);
            typingCoroutine = StartCoroutine(TypeLineRoutine(line.text));
        }

        private IEnumerator TypeLineRoutine(string line)
        {
            isTyping = true;
            dialogueText.text = "";

            foreach (char c in line.ToCharArray())
            {
                dialogueText.text += c;
                yield return new WaitForSeconds(typingSpeed);
            }

            isTyping = false;
        }

        private static bool IsCharacterSpeaker(string speaker)
        {
            if (string.IsNullOrEmpty(speaker)) return false;
            string s = speaker.ToLowerInvariant();
            return s.Contains("crab") || s.Contains("turtle") || s.Contains("fish") ||
                   s.Contains("hermit") || s.Contains("squid") || s == "you";
        }

        private void EndDialogue()
        {
            if (dialoguePanel != null)
            {
                dialoguePanel.SetActive(false);
            }

            var callback = onDialogueCompleted;
            onDialogueCompleted = null;
            callback?.Invoke();
        }

        private void CreateRuntimeUI()
        {
            GameObject canvasObj = new GameObject("DialogueCanvas");
            canvasObj.transform.SetParent(transform);
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            canvasObj.AddComponent<GraphicRaycaster>();

            dialoguePanel = new GameObject("DialoguePanel");
            dialoguePanel.transform.SetParent(canvasObj.transform, false);
            RectTransform panelRect = dialoguePanel.AddComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.15f, 0.05f);
            panelRect.anchorMax = new Vector2(0.85f, 0.28f);
            panelRect.offsetMin = Vector2.zero;
            panelRect.offsetMax = Vector2.zero;

            Image panelImg = dialoguePanel.AddComponent<Image>();
            panelImg.color = new Color(0.04f, 0.12f, 0.18f, 0.88f);

            GameObject headerObj = new GameObject("SpeakerText");
            headerObj.transform.SetParent(dialoguePanel.transform, false);
            RectTransform headerRect = headerObj.AddComponent<RectTransform>();
            headerRect.anchorMin = new Vector2(0.04f, 0.72f);
            headerRect.anchorMax = new Vector2(0.96f, 0.95f);
            headerRect.offsetMin = Vector2.zero;
            headerRect.offsetMax = Vector2.zero;
            speakerText = headerObj.AddComponent<TextMeshProUGUI>();
            speakerText.fontSize = 28;
            speakerText.fontStyle = FontStyles.Bold;
            speakerText.color = new Color(1f, 0.65f, 0.3f);
            speakerText.text = "Character Name";

            GameObject bodyObj = new GameObject("DialogueText");
            bodyObj.transform.SetParent(dialoguePanel.transform, false);
            RectTransform bodyRect = bodyObj.AddComponent<RectTransform>();
            bodyRect.anchorMin = new Vector2(0.04f, 0.22f);
            bodyRect.anchorMax = new Vector2(0.96f, 0.70f);
            bodyRect.offsetMin = Vector2.zero;
            bodyRect.offsetMax = Vector2.zero;
            dialogueText = bodyObj.AddComponent<TextMeshProUGUI>();
            dialogueText.fontSize = 22;
            dialogueText.color = Color.white;
            dialogueText.text = "Dialogue content will appear here...";

            GameObject promptObj = new GameObject("PromptText");
            promptObj.transform.SetParent(dialoguePanel.transform, false);
            RectTransform promptRect = promptObj.AddComponent<RectTransform>();
            promptRect.anchorMin = new Vector2(0.5f, 0.04f);
            promptRect.anchorMax = new Vector2(0.96f, 0.22f);
            promptRect.offsetMin = Vector2.zero;
            promptRect.offsetMax = Vector2.zero;
            promptText = promptObj.AddComponent<TextMeshProUGUI>();
            promptText.fontSize = 16;
            promptText.alignment = TextAlignmentOptions.Right;
            promptText.color = new Color(0.8f, 0.9f, 1f, 0.6f);
            promptText.text = "Press [E] to continue  |  [Tab] Skip >";
        }
    }
}
