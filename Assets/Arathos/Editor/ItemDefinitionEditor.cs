using Arathos.Cards;
using Arathos.Prototype;
using UnityEditor;
using UnityEngine;

namespace Arathos.Editor
{
    [CustomEditor(typeof(ItemDefinition))]
    public sealed class ItemDefinitionEditor : UnityEditor.Editor
    {
        [MenuItem("Assets/Create/Arathos/Playable Prototype Item", false, 4)]
        public static void CreatePrototypeItem()
        {
            const string parent = "Assets/Arathos/Resources";
            const string folder = parent + "/PrototypeItems";
            if (!AssetDatabase.IsValidFolder(parent)) { EditorUtility.DisplayDialog("Resources folder missing", "Create " + parent + " first.", "OK"); return; }
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder(parent, "PrototypeItems");
            var item = CreateInstance<ItemDefinition>();
            AssetDatabase.CreateAsset(item, AssetDatabase.GenerateUniqueAssetPath(folder + "/New Item.asset"));
            AssetDatabase.SaveAssets();
            Selection.activeObject = item;
            EditorGUIUtility.PingObject(item);
        }
        public override void OnInspectorGUI()
        {
            EditorGUILayout.HelpBox("Choose Equipment or Consumable. Starting Copies adds items to a new run's bag. Equipment uses Max Health Bonus and Combat Start Effects; consumables use Use Effects from an active slot during combat.", MessageType.Info);
            EditorGUILayout.HelpBox("Equipment Triggered Effects support turn, card, damage, block and enemy-defeat events; select Self or All Enemies.", MessageType.Info);
            EditorGUILayout.HelpBox("Granted Cards are shuffled into the combat deck while this equipment is worn; they do not permanently enter the run deck.", MessageType.Info);
            EditorGUILayout.HelpBox("Equipment Set references a set asset. Its qualifying piece-count bonuses apply once per combat.", MessageType.Info);
            DrawDefaultInspector();
            var item = (ItemDefinition)target;
            if (item.Placeholder) EditorGUILayout.HelpBox("Placeholder content: review and replace before release.", MessageType.Warning);
            if (string.IsNullOrWhiteSpace(item.DisplayName)) EditorGUILayout.HelpBox("Give this item a display name.", MessageType.Warning);
            foreach (var effect in item.CombatStartEffects)
            {
                if (effect.Target == ItemEffectTarget.AllEnemies && (effect.Type == CardEffect.Draw || effect.Type == CardEffect.Energy))
                    EditorGUILayout.HelpBox("Draw and Energy only affect the player.", MessageType.Warning);
                if (effect.Target == ItemEffectTarget.SelectedEnemy) EditorGUILayout.HelpBox("Combat-start effects cannot target a selected enemy.", MessageType.Warning);
            }
            foreach (var effect in item.UseEffects)
                if (effect.Target != ItemEffectTarget.Player && (effect.Type == CardEffect.Draw || effect.Type == CardEffect.Energy))
                    EditorGUILayout.HelpBox("Consumable Draw and Energy only affect the player.", MessageType.Warning);
            if (item.Kind == ItemKind.Consumable && item.UseEffects.Count == 0) EditorGUILayout.HelpBox("A consumable needs at least one Use Effect.", MessageType.Warning);
        }
    }
}
