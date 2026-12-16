using UnityEngine;
using UnityEngine.InputSystem;
using UponHeavyTides.Core;
using System;

namespace UponHeavyTides.Notebook
{
    public class NotebookView : MonoBehaviour
    {
        public static NotebookView Instance { get; private set; }

        [SerializeField] private GameObject panel;
        [SerializeField] private ClueCatalog catalog;
        [SerializeField] private ClueRowView[] rows;
        [SerializeField] private SketchView sketch;
        [SerializeField] private InputAction toggleAction = new InputAction("ToggleNotebook", InputActionType.Button, "<Keyboard>/n");
        [SerializeField] private float firstAnimationDelay = 0.4f;
        [SerializeField] private float gapBetweenAnimations = 1.6f;
        [SerializeField] private float openPanelScale = 0.64f;
        private bool isOpen;

        public bool IsOpen => isOpen;
        public event Action Opened;
        public event Action Closed;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(transform.root.gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(transform.root.gameObject);
            if (panel != null)
            {
                panel.transform.localScale = Vector3.one * openPanelScale;
            }
            SetOpen(false);
        }

        private void OnEnable()
        {
            EnsureBinding("<Gamepad>/select");
            toggleAction.Enable();
            toggleAction.performed += OnTogglePressed;
        }

        // The keyboard binding is saved in the prefab; the controller binding is added here.
        private void EnsureBinding(string path)
        {
            foreach (var binding in toggleAction.bindings)
            {
                if (binding.path == path) return;
            }
            toggleAction.AddBinding(path);
        }

        private void OnDisable()
        {
            toggleAction.performed -= OnTogglePressed;
            toggleAction.Disable();
            if (isOpen) Time.timeScale = 1f;
        }

        private void OnTogglePressed(InputAction.CallbackContext ctx)
        {
            if (GameInput.BlockNotebook) return;
            if (PauseMenu.Instance != null && PauseMenu.Instance.IsPaused) return;
            if (UponHeavyTides.Level0.DialogueManager.Instance != null && UponHeavyTides.Level0.DialogueManager.Instance.IsCharacterDialogueActive) return;
            SetOpen(!isOpen);
        }

        private void SetOpen(bool open)
        {
            bool wasOpen = isOpen;
            isOpen = open;
            panel.SetActive(open);
            Time.timeScale = open ? 0f : 1f;
            if (open)
            {
                Refresh();
                Opened?.Invoke();
                if (ClueJournal.JournalInstance != null) ClueJournal.JournalInstance.RegisterView();
            }
            else if (wasOpen)
            {
                Closed?.Invoke();
            }
        }

        private void Refresh()
        {
            var journal = ClueJournal.JournalInstance;
            if (journal == null || catalog == null) return;

            int latestSketchIndex = -1;
            for (int i = 0; i < catalog.Clues.Count && i < rows.Length; i++)
            {
                var c = catalog.Clues[i];
                if (journal.Has(c) && c != null && c.SketchPiece != null)
                {
                    latestSketchIndex = i;
                }
            }

            float delay = firstAnimationDelay;
            for (int i = 0; i < catalog.Clues.Count && i < rows.Length; i++)
            {
                var clue = catalog.Clues[i];
                bool collected = journal.Has(clue);
                int views = collected ? journal.GetViews(clue) : 0;

                rows[i].Show(clue, collected, views, delay);
                if (sketch != null) sketch.ShowLayer(i, clue, collected && (i == latestSketchIndex), views, delay);

                if (collected && views <= 1) delay += gapBetweenAnimations;
            }
        }
    }
}
