using UnityEngine;
using UnityEngine.InputSystem;
using UponHeavyTides.Core;
using System;

namespace UponHeavyTides.Notebook
{
    public class NotebookView : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private ClueCatalog catalog;
        [SerializeField] private ClueRowView[] rows;
        [SerializeField] private SketchView sketch;
        [SerializeField] private InputAction toggleAction = new InputAction("ToggleNotebook", InputActionType.Button, "<Keyboard>/n");
        [SerializeField] private float firstAnimationDelay = 0.4f;
        [SerializeField] private float gapBetweenAnimations = 1.6f;
        private bool isOpen;

        public event Action Opened;

        private void Awake() { SetOpen(false); }

        private void OnEnable()
        {
            toggleAction.Enable();
            toggleAction.performed += OnTogglePressed;
        }

        private void OnDisable()
        {
            toggleAction.performed -= OnTogglePressed;
            toggleAction.Disable();
            if (isOpen) Time.timeScale = 1f;
        }

        private void OnTogglePressed(InputAction.CallbackContext ctx)
        {
            if (PauseMenu.Instance != null && PauseMenu.Instance.IsPaused) return;
            SetOpen(!isOpen);
        }

        private void SetOpen(bool open)
        {
            isOpen = open;
            panel.SetActive(open);
            Time.timeScale = open ? 0f : 1f;
            if (open)
            {
                Refresh();
                Opened?.Invoke();
                if (ClueJournal.JournalInstance != null) ClueJournal.JournalInstance.RegisterView();
            }
        }

        private void Refresh()
        {
            var journal = ClueJournal.JournalInstance;
            if (journal == null || catalog == null) return;

            float delay = firstAnimationDelay;
            for (int i = 0; i < catalog.Clues.Count && i < rows.Length; i++)
            {
                var clue = catalog.Clues[i];
                bool collected = journal.Has(clue);
                int views = collected ? journal.GetViews(clue) : 0;

                rows[i].Show(clue, collected, views, delay);
                if (sketch != null) sketch.ShowLayer(i, clue, collected, views, delay);

                if (collected && views <= 1) delay += gapBetweenAnimations;
            }
        }
    }
}
