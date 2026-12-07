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

        public override void OnInspectorGUI()
        {
            EditorGUILayout.HelpBox("Set starting copies and Lootable separately. Empty Biomes means every biome. Add Effects in the order they resolve.", MessageType.Info);
            DrawDefaultInspector();
            var card = (CardDefinition)target;
            if (string.IsNullOrWhiteSpace(card.DisplayName)) EditorGUILayout.HelpBox("Give this card a display name.", MessageType.Warning);
            if (card.Effects.Count == 0) EditorGUILayout.HelpBox("This card has no effects.", MessageType.Warning);
            foreach (var effect in card.Effects)
                if ((effect.Type == CardEffect.Draw || effect.Type == CardEffect.Energy) && effect.Target != EffectTarget.Automatic && effect.Target != EffectTarget.Self)
                    EditorGUILayout.HelpBox("Draw and Energy currently work only on Self.", MessageType.Warning);
            EditorGUILayout.HelpBox("Automatic targets: Damage and offensive debuffs target the selected enemy; other effects target the player. Select a target per effect. Descriptions are written manually.", MessageType.None);
        }
    }
}
