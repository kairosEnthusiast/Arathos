using UnityEngine;

namespace Arathos.Cards
{
    [CreateAssetMenu(fileName = "New Biome", menuName = "Arathos/Biome")]
    public sealed class BiomeDefinition : ScriptableObject
    {
        [SerializeField] private string displayName;
        public string DisplayName => displayName;
    }
}
