using UnityEngine;
using UnityEngine.UI;

namespace UponHeavyTides.Notebook
{
    public class NotebookIconView : MonoBehaviour
    {
        private enum NotebookState { Hidden, Writing, Read, Unread }

        [SerializeField] private NotebookView view;
        [SerializeField] private Image openBook;
        [SerializeField] private Image closeBook;
        [SerializeField] private Image pen;
        [SerializeField] private Image glow;
        [SerializeField] private float writeDuration = 1.5f;
        [SerializeField] private float pulseSpeed = 3f;

        // initialising the state for the notebook
        private NotebookState state = NotebookState.Hidden;
        private float stateTimer;
        private RectTransform rect;
        private Vector2 penStart;
        private Color glowcolor;

        private void Awake()
        {
            rect = (RectTransform)transform;
            penStart = pen.rectTransform.anchoredPosition;
            glowcolor = glow.color;
            SetState(NotebookState.Hidden);
        }

        private void Start()
        {
            if (ClueJournal.JournalInstance != null)
                ClueJournal.JournalInstance.ClueAdded += OnClueAdded;
            view.Opened += OnNotebookOpened;
        }

        private void OnDestroy()
        {
            if (ClueJournal.JournalInstance != null)
                ClueJournal.JournalInstance.ClueAdded -= OnClueAdded;
            if (view != null)
                view.Opened -= OnNotebookOpened;
        }

        private void OnClueAdded(Clue clue) { SetState(NotebookState.Writing); }

        private void OnNotebookOpened()
        {
            if (state != NotebookState.Hidden) SetState(NotebookState.Read);
        }

        private void SetState(NotebookState newState)
        {
            state = newState;
            stateTimer = 0f;

            openBook.enabled = newState == NotebookState.Read || newState == NotebookState.Writing;
            closeBook.enabled = newState == NotebookState.Unread;
            pen.enabled = newState == NotebookState.Writing;
            glow.enabled = newState == NotebookState.Unread;

            rect.localScale = Vector3.one;
            pen.rectTransform.anchoredPosition = penStart;
            pen.rectTransform.localRotation = Quaternion.identity;
        }

        private void Update()
        {
            stateTimer += Time.unscaledDeltaTime;

            if (state == NotebookState.Writing)
            {
                float wobble = Mathf.Sin(stateTimer * 18f);
                pen.rectTransform.localRotation = Quaternion.Euler(0f, 0f, wobble * 12f);
                pen.rectTransform.anchoredPosition =
                    penStart + new Vector2(Mathf.Sin(stateTimer * 9f) * 12f, Mathf.Abs(wobble) * 4f);

                if (stateTimer >= writeDuration) SetState(NotebookState.Unread);
            }
            else if (state == NotebookState.Unread)
            {
                float pulse = (Mathf.Sin(stateTimer * pulseSpeed) + 1f) * 0.5f;
                rect.localScale = Vector3.one * (1f + pulse * 0.12f);

                Color c = glowcolor;
                c.a = glowcolor.a * (0.4f + 0.6f * pulse);
                glow.color = c;
            }
        }
    }
}