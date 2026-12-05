using UnityEngine;

namespace Arathos.Cards
{
    public enum CardSuit { Hearts, Spades, Diamonds, Clubs }

    [CreateAssetMenu(fileName = "New Card", menuName = "Arathos/Card")]
    public sealed class CardDefinition : ScriptableObject
    {
        [SerializeField] private string displayName;
        [SerializeField, TextArea] private string description;
        [SerializeField] private Sprite artwork;
        [SerializeField] private CardSuit suit;
        [SerializeField, Min(1)] private int value = 1;

        public string DisplayName => displayName;
        public string Description => description;
        public Sprite Artwork => artwork;
        public CardSuit Suit => suit;
        public int Value => value;
    }
}
