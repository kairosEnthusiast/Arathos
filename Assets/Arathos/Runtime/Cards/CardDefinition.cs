using UnityEngine;

namespace Arathos.Cards
{
    [CreateAssetMenu(fileName = "New Card", menuName = "Arathos/Card")]
    public sealed class CardDefinition : ScriptableObject
    {
        [SerializeField] private string displayName;
        [SerializeField, TextArea] private string description;
        [SerializeField] private Sprite artwork;
        [SerializeField, Min(0)] private int cost;

        public string DisplayName => displayName;
        public string Description => description;
        public Sprite Artwork => artwork;
        public int Cost => cost;
    }
}
