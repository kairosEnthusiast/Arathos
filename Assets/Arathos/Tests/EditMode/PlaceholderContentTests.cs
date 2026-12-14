using System.Linq;
using Arathos.Cards;
using Arathos.Prototype;
using NUnit.Framework;
using UnityEditor;

namespace Arathos.Tests
{
    public class PlaceholderContentTests
    {
        [Test]
        public void ReferenceStarterAssetsAreLabeledAndDoNotEnterTheLiveRunCatalog()
        {
            var cards = AssetDatabase.FindAssets("t:CardDefinition", new[] { "Assets/Arathos/Placeholders/Cards" })
                .Select(guid => AssetDatabase.LoadAssetAtPath<CardDefinition>(AssetDatabase.GUIDToAssetPath(guid))).ToArray();
            var items = AssetDatabase.FindAssets("t:ItemDefinition", new[] { "Assets/Arathos/Placeholders/Items" })
                .Select(guid => AssetDatabase.LoadAssetAtPath<ItemDefinition>(AssetDatabase.GUIDToAssetPath(guid))).ToArray();
            Assert.That(cards.Length, Is.EqualTo(24));
            Assert.That(items.Length, Is.EqualTo(12));
            Assert.That(cards.Select(c => c.Set).Distinct(), Is.EquivalentTo(new[] { CardSet.Mutant, CardSet.Agent, CardSet.General }));
            Assert.That(cards.All(c => c.Placeholder && !c.Lootable && c.StartingCopies == 0 && c.Effects.Count > 0), Is.True);
            Assert.That(items.All(i => i.Placeholder && i.StartingCopies == 0), Is.True);
            Assert.That(cards.Select(c => c.PersistentId).Distinct().Count(), Is.EqualTo(cards.Length));
            Assert.That(items.Select(i => i.PersistentId).Distinct().Count(), Is.EqualTo(items.Length));
            Assert.That(cards.All(c => AssetDatabase.GetLabels(c).Contains("Placeholder")), Is.True);
            Assert.That(items.All(i => AssetDatabase.GetLabels(i).Contains("Placeholder")), Is.True);
        }
    }
}
