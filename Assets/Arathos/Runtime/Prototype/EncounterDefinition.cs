using System.Collections.Generic;
using Arathos.Cards;
using UnityEngine;
using System;

namespace Arathos.Prototype
{
    [Serializable]
    public sealed class EnemySpawn
    {
        [SerializeField] private string name = "Kaiju";
        [SerializeField, Min(1)] private int health = 55;
        [SerializeField] private EnemyDefinition enemy;
        public EnemyDefinition Enemy => enemy;
        public string Name => enemy != null ? enemy.DisplayName : name;
        public int Health => enemy != null ? enemy.MaxHealth : health;
    }

    [CreateAssetMenu(fileName = "New Encounter", menuName = "Arathos/Encounter")]
    public sealed class EncounterDefinition : ScriptableObject
    {
        [SerializeField] private string enemyName = "Kaiju";
        [SerializeField, HideInInspector] private string persistentId;
        [SerializeField, Min(1)] private int enemyHealth = 55;
        [SerializeField] private bool boss;
        [SerializeField, Tooltip("Empty means available in every biome.")] private List<BiomeDefinition> biomes = new List<BiomeDefinition>();
        [SerializeField, Tooltip("Optional: leave empty to use the single enemy above.")] private List<EnemySpawn> enemies = new List<EnemySpawn>();
        public string EnemyName => enemyName;
        public string PersistentId => persistentId;
        public int EnemyHealth => enemyHealth;
        public bool Boss => boss;
        public IReadOnlyList<EnemySpawn> Enemies => enemies.AsReadOnly();
        public bool AvailableIn(BiomeDefinition biome)
        {
            if (biomes.Count > 0 && (biome == null || !biomes.Contains(biome))) return false;
            foreach (var spawn in enemies)
                if (spawn == null || (spawn.Enemy != null && (!spawn.Enemy.AvailableIn(biome) || !spawn.Enemy.ReadyForCombat()))) return false;
            return true;
        }
#if UNITY_EDITOR
        private void OnValidate()
        {
            if (string.IsNullOrEmpty(persistentId)) persistentId = Guid.NewGuid().ToString("N");
        }
#endif
    }
}
