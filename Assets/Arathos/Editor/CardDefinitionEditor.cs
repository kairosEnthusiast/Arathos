using Arathos.Cards;
using UnityEditor;
using UnityEngine;

namespace Arathos.Editor
{
    [CustomEditor(typeof(CardDefinition))]
    public sealed class CardDefinitionEditor : UnityEditor.Editor
    {
        [MenuItem("Assets/Create/Arathos/Playable Prototype Card", false, 1)]
        public static void CreatePrototypeCard()
        {
            const string folder = "Assets/Arathos/Resources/PrototypeCards";
            if (!AssetDatabase.IsValidFolder(folder))
            {
                EditorUtility.DisplayDialog("Prototype card folder missing", "Create Assets/Arathos/Resources/PrototypeCards first.", "OK");
                return;
            }
            var card = CreateInstance<CardDefinition>();
            string path = AssetDatabase.GenerateUniqueAssetPath(folder + "/New Card.asset");
            AssetDatabase.CreateAsset(card, path);
            AssetDatabase.SaveAssets();
            Selection.activeObject = card;
            EditorGUIUtility.PingObject(card);
        }

        [MenuItem("Assets/Create/Arathos/Enemy Card", false, 3)]
        public static void CreateEnemyCard()
        {
            const string parent = "Assets/Arathos/Resources";
            const string folder = parent + "/EnemyCards";
            if (!AssetDatabase.IsValidFolder(parent))
            {
                EditorUtility.DisplayDialog("Resources folder missing", "Create Assets/Arathos/Resources first.", "OK");
                return;
            }
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder(parent, "EnemyCards");
            var card = CreateInstance<CardDefinition>();
            var data = new SerializedObject(card);
            data.FindProperty("rewardEligible").boolValue = false;
            data.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(card, AssetDatabase.GenerateUniqueAssetPath(folder + "/New Enemy Card.asset"));
            AssetDatabase.SaveAssets();
            Selection.activeObject = card;
            EditorGUIUtility.PingObject(card);
        }

        public override void OnInspectorGUI()
        {
            EditorGUILayout.HelpBox("Set starting copies and Lootable separately. Empty Biomes means every biome. Add Effects in the order they resolve.", MessageType.Info);
            EditorGUILayout.HelpBox("Effects can have a condition and repeat count. Power cards register Triggered Effects after they are played. Trigger targets must be Self or All Enemies.", MessageType.Info);
            EditorGUILayout.HelpBox("Banish permanently removes the played copy after victory. Restarting an interrupted encounter restores the entry deck.", MessageType.Info);
            DrawDefaultInspector();
            var card = (CardDefinition)target;
            if (card.Placeholder) EditorGUILayout.HelpBox("Placeholder content: review and replace before release. Card Set is authoring metadata; class-specific rewards are not implemented yet.", MessageType.Warning);
            if (string.IsNullOrWhiteSpace(card.DisplayName)) EditorGUILayout.HelpBox("Give this card a display name.", MessageType.Warning);
            if (card.Effects.Count == 0) EditorGUILayout.HelpBox("This card has no effects.", MessageType.Warning);
            foreach (var effect in card.Effects)
                if ((effect.Type == CardEffect.Draw || effect.Type == CardEffect.Energy) && effect.Target != EffectTarget.Automatic && effect.Target != EffectTarget.Self)
                    EditorGUILayout.HelpBox("Draw and Energy currently work only on Self.", MessageType.Warning);
            EditorGUILayout.HelpBox("Automatic targets: Damage and offensive debuffs target opponents; other effects target the card's owner. Select a target per effect. Descriptions are written manually.", MessageType.None);
        }
    }
}
