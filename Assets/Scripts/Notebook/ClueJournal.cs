using System;
using UnityEngine;
using UponHeavyTides.Core;
using System.Collections.Generic;

namespace UponHeavyTides.Notebook
{
    public class ClueJournal : MonoBehaviour
    {

        public static ClueJournal JournalInstance { get; private set; }

        [SerializeField] private Clue debugClue;

        [SerializeField] private Clue[] debugClues;

        public IReadOnlyList<Clue> Clues => clues;

        public event Action<Clue> ClueAdded;

        private readonly List<Clue> clues = new List<Clue>();
        private void Awake()
        {
            if (JournalInstance != null && JournalInstance != this)
            {
                Destroy(gameObject);
                return;
            }

            JournalInstance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void OnEnable()
        {
            GameEvents.ClueCollected += AddClue;
        }

        private void OnDisable()
        {
            GameEvents.ClueCollected -= AddClue;
        }

        private void AddClue(Clue clue)
        {
            if (clue == null || Contains(clue)) return;
            clues.Add(clue);
            ClueAdded?.Invoke(clue);
            Debug.Log($"Clue added: {clue.Title} (total {clues.Count})");
        }

        private readonly Dictionary<string, int> views = new Dictionary<string, int>();

        private bool Contains(Clue clue)
        {
            return clues.Exists(c => c.Id ==  clue.Id);
        }

        public bool Has(Clue clue)
        {
            return clue != null && Contains(clue);
        }

        public int GetViews(Clue clue)
        {
            return views.TryGetValue(clue.Id, out var v) ? v : 0;
        }

        public void RegisterView()
        {
            foreach (var clue in clues) views[clue.Id] = GetViews(clue) + 1;
        }

        [ContextMenu("Debug: Collect Clue")]
        private void DebugCollectClue()
        {
            GameEvents.RaiseClueCollected(debugClue);
        }

        [ContextMenu("Debug: Collect All Clues")]
        private void DebugCollectAll()
        {
            foreach (var c in debugClues) GameEvents.RaiseClueCollected(c);
        }

    }
}
