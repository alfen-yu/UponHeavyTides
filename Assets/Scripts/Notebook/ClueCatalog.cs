using System.Collections.Generic;
using UnityEngine;

namespace UponHeavyTides.Notebook
{
    [CreateAssetMenu(fileName = "ClueCatalog", menuName = "Clue Catalog")]
    public class ClueCatalog : ScriptableObject
    {
        [SerializeField] private Clue[] clues;

        public IReadOnlyList<Clue> Clues => clues;
    }
}
