using System.Linq;
using Arathos.Cards;
using Arathos.Prototype;
using UnityEditor;
using UnityEngine;

namespace Arathos.Editor
{
    [CustomEditor(typeof(EnemyDefinition))]
    public sealed class EnemyDefinitionEditor : UnityEditor.Editor
    {
        [MenuItem("Assets/Create/Arathos/Playable Prototype Enemy", false, 2)]
        public static void CreatePrototypeEnemy()
        {
            const string parent = "Assets/Arathos/Resources";
            const string folder = parent + "/PrototypeEnemies";
            if (!AssetDatabase.IsValidFolder(parent))
            {
                EditorUtility.DisplayDialog("Resources folder missing", "Create Assets/Arathos/Resources first.", "OK");
                return;
            }
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder(parent, "PrototypeEnemies");
            var enemy = CreateInstance<EnemyDefinition>();
            AssetDatabase.CreateAsset(enemy, AssetDatabase.GenerateUniqueAssetPath(folder + "/New Enemy.asset"));
            AssetDatabase.SaveAssets();
            Selection.activeObject = enemy;
            EditorGUIUtility.PingObject(enemy);
        }

        public override void OnInspectorGUI()
        {
            EditorGUILayout.HelpBox("Set health, energy and cards drawn per turn. Add cards and copy counts to Card Pool, then optional move rules. Assign this enemy to an encounter's Enemies list.", MessageType.Info);
            DrawDefaultInspector();
            var enemy = (EnemyDefinition)target;
            if (enemy.CardPool.Count == 0 || enemy.CardPool.Any(entry => entry == null || entry.Card == null || entry.Copies < 1))
                EditorGUILayout.HelpBox("Add at least one valid card with a positive copy count.", MessageType.Warning);
            foreach (var rule in enemy.Moveset)
            {
                if (rule == null || rule.Card == null || !enemy.CardPool.Any(entry => entry != null && entry.Card == rule.Card))
                    EditorGUILayout.HelpBox("Every move rule must reference a card in this enemy's pool.", MessageType.Warning);
            }
            EditorGUILayout.HelpBox("Only drawn cards can be used. Matching rules select the highest priority; a card with rules cannot be used when none match. Health and player-attack conditions are checked when the next visible turn is planned.", MessageType.None);
        }
    }
}
