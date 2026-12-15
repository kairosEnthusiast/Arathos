using UnityEngine;
using Arathos.Cards;
using System.Linq;
using System.Collections.Generic;
using System;
using System.IO;

namespace Arathos.Prototype
{
    public sealed class EncounterView : MonoBehaviour
    {
        [Header("Encounter artwork (optional)")]
        [SerializeField] private Texture2D background;
        [SerializeField] private Sprite[] enemyIdleFrames;
        [SerializeField, Min(0.1f)] private float enemyFramesPerSecond = 4f;
        private Encounter encounter;
        private PrototypeRun run;
        private string openPile;
        private float rewardStarted;
        private Vector2 pileScroll;
        private Vector2 inventoryScroll;
        private int choosingCard = -1;
        private CardEffect choosingEffect;
        private readonly HashSet<int> chosenCardIndices = new HashSet<int>();
        private int selectedUpgrade = -1;
        private int selectedConsumableSlot;
        private bool showRunMenu = true;
        private string saveError;
        private bool preserveBackupOnNextSave;
        private int selectedEnemy;
        private readonly HashSet<int> selectedEnemies = new HashSet<int>();
        private sealed class HandVisual
        {
            public CardDefinition Card;
            public Vector2 Position;
            public float StartTime;
        }
        private readonly List<HandVisual> handVisuals = new List<HandVisual>();
        private int dragIndex = -1;
        private Vector2 dragOrigin;
        private Vector2 dragOffset;
        private bool didDrag;
        private Texture2D white;

        private void Awake()
        {
            white = Texture2D.whiteTexture;
        }

        private void Restart()
        {
            run = new PrototypeRun(unchecked((int)System.DateTime.UtcNow.Ticks), Resources.LoadAll<CardDefinition>("PrototypeCards").OrderBy(card => card.name),
                new[] { Resources.Load<BiomeDefinition>("PrototypeBiomes/West"), Resources.Load<BiomeDefinition>("PrototypeBiomes/East") },
                Resources.LoadAll<EncounterDefinition>("PrototypeEncounters"), itemDefinitions: Resources.LoadAll<ItemDefinition>("PrototypeItems").OrderBy(item => item.name));
            encounter = run.Encounter;
            openPile = null;
            choosingCard = -1;
            selectedEnemy = 0;
            selectedEnemies.Clear(); selectedEnemies.Add(0);
            ResetHandVisuals();
            showRunMenu = false;
            SaveCheckpoint();
        }

        private void SaveCheckpoint()
        {
            if (run == null) return;
            try { RunSaveStore.Write(RunSaveStore.DefaultPath, run.CaptureSave(), preserveBackupOnNextSave); preserveBackupOnNextSave = false; saveError = null; }
            catch (Exception ex) { saveError = "Save failed: " + ex.Message; Debug.LogError(saveError); }
        }

        private void LoadCheckpoint(string path)
        {
            try
            {
                var cards = Resources.LoadAll<CardDefinition>("PrototypeCards").OrderBy(card => card.name);
                var biomes = new[] { Resources.Load<BiomeDefinition>("PrototypeBiomes/West"), Resources.Load<BiomeDefinition>("PrototypeBiomes/East") };
                run = PrototypeRun.Restore(RunSaveStore.Read(path), cards, biomes, Resources.LoadAll<EncounterDefinition>("PrototypeEncounters"));
                encounter = run.Encounter;
                openPile = null; choosingCard = -1; selectedEnemy = 0;
                selectedEnemies.Clear(); selectedEnemies.Add(0);
                ResetHandVisuals();
                rewardStarted = Time.unscaledTime - 1f;
                preserveBackupOnNextSave = path == RunSaveStore.DefaultPath + ".bak";
                showRunMenu = false; saveError = null;
            }
            catch (Exception ex) { saveError = "Could not load save: " + ex.Message; Debug.LogError(saveError); }
        }

        private void RestartFight()
        {
            try
            {
                var cards = Resources.LoadAll<CardDefinition>("PrototypeCards").OrderBy(card => card.name);
                var biomes = new[] { Resources.Load<BiomeDefinition>("PrototypeBiomes/West"), Resources.Load<BiomeDefinition>("PrototypeBiomes/East") };
                run = PrototypeRun.Restore(run.CaptureSave(), cards, biomes, Resources.LoadAll<EncounterDefinition>("PrototypeEncounters"));
                encounter = run.Encounter; choosingCard = -1; selectedEnemy = 0;
                selectedEnemies.Clear(); selectedEnemies.Add(0);
                ResetHandVisuals();
            }
            catch (Exception ex) { saveError = "Could not restart fight: " + ex.Message; Debug.LogError(saveError); }
        }

        private void Update()
        {
            if (run == null || run.Screen != RunScreen.Combat || encounter == null) return;
            if (encounter.Result == EncounterResult.Victory) { AfterCombatAction(); return; }
            run.RefreshCombatRewards();
            SyncHandVisuals();
            float step = Mathf.Min(168f, 830f / Mathf.Max(1, handVisuals.Count));
            float blend = 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime);
            for (int i = 0; i < handVisuals.Count; i++)
            {
                if (i == dragIndex || Time.unscaledTime < handVisuals[i].StartTime) continue;
                handVisuals[i].Position = Vector2.Lerp(handVisuals[i].Position, new Vector2(185 + i * step, 490), blend);
            }
        }

        private void ResetHandVisuals()
        {
            handVisuals.Clear();
            dragIndex = -1;
        }

        private void SyncHandVisuals()
        {
            var old = new List<HandVisual>(handVisuals);
            handVisuals.Clear();
            int drawn = 0;
            foreach (var card in encounter.Hand)
            {
                int match = old.FindIndex(visual => visual.Card == card);
                if (match >= 0) { handVisuals.Add(old[match]); old.RemoveAt(match); }
                else handVisuals.Add(new HandVisual { Card = card, Position = new Vector2(1000, 85), StartTime = Time.unscaledTime + drawn++ * 0.06f });
            }
        }

        private void OnGUI()
        {
            float scale = Mathf.Min(Screen.width / 1200f, Screen.height / 700f);
            float x = (Screen.width - 1200 * scale) / 2;
            float y = (Screen.height - 700 * scale) / 2;
            GUI.matrix = Matrix4x4.TRS(new Vector3(x, y, 0), Quaternion.identity, Vector3.one * scale);
            Box(new Rect(0, 0, 1200, 700), new Color(0.06f, 0.08f, 0.13f));
            if (showRunMenu || run == null) { DrawRunMenu(); return; }
            if (run.Screen == RunScreen.Reward) { DrawReward(); return; }
            if (run.Screen == RunScreen.Map || run.Screen == RunScreen.Complete) { DrawMap(); return; }
            var battlefield = new Rect(0, 0, 1200, 470);
            if (background != null) GUI.DrawTexture(battlefield, background, ScaleMode.ScaleAndCrop);
            else Box(battlefield, new Color(0.12f, 0.17f, 0.22f));

            Box(new Rect(0, 0, 1200, 36), new Color(0.04f, 0.07f, 0.11f, 0.9f));
            Label(new Rect(20, 6, 800, 24), "ARTIFACTS     -   -   -", 15, Color.white);
            Box(new Rect(24, 55, 205, 205), new Color(0.04f, 0.07f, 0.11f, 0.88f));
            Label(new Rect(42, 68, 165, 28), "ENERGY", 18, Color.white);
            Label(new Rect(42, 96, 165, 40), $"{encounter.Energy} / 3", 30, new Color(0.94f, 0.77f, 0.39f));
            Label(new Rect(42, 148, 165, 26), "HEALTH", 18, Color.white);
            Bar(new Rect(42, 178, 165, 17), encounter.PlayerHealth, encounter.Player.MaxHealth, new Color(0.25f, 0.78f, 0.55f));
            Label(new Rect(42, 198, 170, 24), $"{encounter.PlayerHealth}/{encounter.Player.MaxHealth}   Block {encounter.PlayerBlock}", 15, Color.white);
            Label(new Rect(42, 226, 178, 30), Statuses(encounter.Player), 12, Color.white);

            DrawEnemies();

            GUI.enabled = openPile == null && choosingCard < 0 && !encounter.HasPendingChoice;
            if (GUI.Button(new Rect(971, 55, 205, 65), $"DRAW PILE  {encounter.DrawCount}")) { openPile = "Draw pile"; pileScroll = Vector2.zero; }
            if (GUI.Button(new Rect(971, 130, 205, 65), $"DISCARD PILE  {encounter.DiscardCount}")) { openPile = "Discard pile"; pileScroll = Vector2.zero; }
            if (GUI.Button(new Rect(971, 374, 205, 36), $"EXHAUST PILE  {encounter.ExhaustCount}")) { openPile = "Exhaust pile"; pileScroll = Vector2.zero; }
            Label(new Rect(971, 205, 200, 22), "CONSUMABLES", 14, Color.white);
            for (int i = 0; i < PrototypeRun.ConsumableSlotCount; i++)
            {
                var item = run.ConsumableAt(i);
                GUI.enabled = openPile == null && choosingCard < 0 && !encounter.HasPendingChoice && encounter.Result == EncounterResult.Ongoing && item != null;
                if (GUI.Button(new Rect(971 + i * 69, 232, 65, 50), new GUIContent(item == null ? "Empty" : item.Name, item == null ? "" : ItemInfo(item))))
                    if (run.UseConsumable(i, selectedEnemy)) { AfterCombatAction(); break; }
            }
            GUI.enabled = true;
            if (!string.IsNullOrEmpty(GUI.tooltip)) Label(new Rect(970, 286, 225, 85), GUI.tooltip, 12, Color.white);

            Box(new Rect(240, 418, 720, 42), new Color(0.04f, 0.07f, 0.11f, 0.88f));
            Label(new Rect(255, 426, 700, 28), encounter.Message, 17, Color.white);
            float cardStep = Mathf.Min(168f, 830f / Mathf.Max(1, encounter.Hand.Count));
            for (int i = 0; i < encounter.Hand.Count; i++)
            {
                CardDefinition card = encounter.Hand[i];
                GUI.enabled = openPile == null && choosingCard < 0 && !encounter.HasPendingChoice && encounter.Result == EncounterResult.Ongoing && !card.Unplayable && encounter.Energy >= encounter.HandCost(i);
                if (i >= handVisuals.Count) break;
                Rect baseRect = new Rect(handVisuals[i].Position.x, handVisuals[i].Position.y, cardStep - 8, 160);
                bool hovered = GUI.enabled && new Rect(baseRect.x, baseRect.y - 12, baseRect.width, baseRect.height + 12).Contains(Event.current.mousePosition);
                Rect cardRect = new Rect(baseRect.x, baseRect.y - (hovered && dragIndex != i ? 12 : 0), baseRect.width, baseRect.height);
                Color rim = card.Rarity == CardRarity.Legendary ? new Color(0.95f, 0.62f, 0.2f) : card.Rarity == CardRarity.Epic ? new Color(0.68f, 0.45f, 0.85f) : card.Rarity == CardRarity.Rare ? new Color(0.82f, 0.63f, 0.3f) : card.Rarity == CardRarity.Uncommon ? new Color(0.53f, 0.7f, 0.76f) : new Color(0.62f, 0.62f, 0.58f);
                Box(new Rect(cardRect.x + 5, cardRect.y + 7, cardRect.width, cardRect.height), new Color(0, 0, 0, 0.45f));
                Box(cardRect, rim);
                Box(new Rect(cardRect.x + 3, cardRect.y + 3, cardRect.width - 6, cardRect.height - 6), GUI.enabled ? new Color(0.16f, 0.20f, 0.23f) : new Color(0.09f, 0.11f, 0.13f));
                if (HandleCardInput(i, cardRect, cardStep))
                {
                    break;
                }
                if (card.Artwork != null) DrawSprite(new Rect(cardRect.x + 6, cardRect.y + 32, cardRect.width - 12, 58), card.Artwork);
                var cardStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = true, fontSize = cardRect.width < 100 ? 10 : 12 };
                GUI.Label(new Rect(cardRect.x + 4, cardRect.y + 4, cardRect.width - 8, 28), card.DisplayName, cardStyle);
                GUI.Label(new Rect(cardRect.x + 5, cardRect.y + 92, cardRect.width - 10, 40), card.Description + (card.Banish ? "\nBanish" : ""), cardStyle);
                GUI.Label(new Rect(cardRect.x + 5, cardRect.y + 132, cardRect.width - 10, 22), $"{encounter.HandCost(i)} energy  |  {card.Rarity}", cardStyle);
            }
            GUI.enabled = openPile == null && choosingCard < 0 && !encounter.HasPendingChoice && encounter.Result == EncounterResult.Ongoing;
            if (GUI.Button(new Rect(1025, 490, 150, 65), "END TURN")) { encounter.EndTurn(); ResetHandVisuals(); AfterCombatAction(); }
            GUI.enabled = openPile == null && choosingCard < 0;
            if (GUI.Button(new Rect(1025, 570, 150, 55), "RESTART FIGHT")) RestartFight();
            GUI.enabled = true;
            if (openPile != null) DrawPile();
            if (choosingCard >= 0) DrawCardChoice();
            else if (encounter.HasPendingChoice) DrawPendingChoice();
            DrawSaveError();
        }

        private void DrawRunMenu()
        {
            Label(new Rect(400, 110, 500, 60), "ARATHOS", 34, Color.white);
            if (File.Exists(RunSaveStore.DefaultPath) && GUI.Button(new Rect(400, 220, 400, 65), "CONTINUE")) LoadCheckpoint(RunSaveStore.DefaultPath);
            if (GUI.Button(new Rect(400, 305, 400, 65), "NEW RUN")) Restart();
            if ((saveError != null || !File.Exists(RunSaveStore.DefaultPath)) && File.Exists(RunSaveStore.DefaultPath + ".bak") && GUI.Button(new Rect(400, 390, 400, 55), "LOAD BACKUP")) LoadCheckpoint(RunSaveStore.DefaultPath + ".bak");
            DrawSaveError();
        }

        private void DrawSaveError()
        {
            if (string.IsNullOrEmpty(saveError)) return;
            var style = new GUIStyle(GUI.skin.label) { wordWrap = true, fontSize = 14 };
            style.normal.textColor = new Color(1f, 0.55f, 0.45f);
            GUI.Label(new Rect(80, 650, 1040, 45), saveError, style);
        }

        private void AfterCombatAction()
        {
            if (encounter.HasPendingChoice) return;
            run.RefreshCombatRewards();
            if (run.CollectVictory()) { rewardStarted = Time.unscaledTime; SaveCheckpoint(); }
        }

        private bool HandleCardInput(int index, Rect rect, float step)
        {
            int control = GUIUtility.GetControlID(FocusType.Passive);
            Event current = Event.current;
            if (openPile != null || choosingCard >= 0 || encounter.HasPendingChoice || encounter.Result != EncounterResult.Ongoing) return false;
            if (current.type == EventType.MouseDown && current.button == 0 && rect.Contains(current.mousePosition) && dragIndex < 0)
            {
                dragIndex = index; GUIUtility.hotControl = control;
                dragOrigin = current.mousePosition;
                dragOffset = current.mousePosition - handVisuals[index].Position;
                didDrag = false; current.Use();
            }
            else if (index == dragIndex && GUIUtility.hotControl == control && current.type == EventType.MouseDrag)
            {
                if ((current.mousePosition - dragOrigin).sqrMagnitude > 36f) didDrag = true;
                if (didDrag) handVisuals[index].Position = current.mousePosition - dragOffset;
                current.Use();
            }
            else if (index == dragIndex && GUIUtility.hotControl == control && current.type == EventType.MouseUp)
            {
                bool played = false;
                if (didDrag)
                {
                    int destination = Mathf.Clamp(Mathf.FloorToInt((current.mousePosition.x - 185) / step), 0, encounter.Hand.Count - 1);
                    if (encounter.ReorderHand(index, destination))
                    {
                        var visual = handVisuals[index]; handVisuals.RemoveAt(index); handVisuals.Insert(destination, visual);
                    }
                }
                else if (rect.Contains(current.mousePosition) && BeginCardChoice(index))
                {
                    played = true;
                }
                else if (rect.Contains(current.mousePosition) && encounter.Play(index, selectedEnemy, selectedEnemies))
                {
                    handVisuals.RemoveAt(index);
                    selectedEnemies.RemoveWhere(j => j >= encounter.Enemies.Count || !encounter.Enemies[j].Alive);
                    if (selectedEnemy < encounter.Enemies.Count && !encounter.Enemies[selectedEnemy].Alive)
                        for (int j = 0; j < encounter.Enemies.Count; j++) if (encounter.Enemies[j].Alive) { selectedEnemy = j; break; }
                    if (selectedEnemies.Count == 0 && encounter.Enemies[selectedEnemy].Alive) selectedEnemies.Add(selectedEnemy);
                    AfterCombatAction();
                    played = true;
                }
                dragIndex = -1; GUIUtility.hotControl = 0; current.Use();
                return played;
            }
            return false;
        }

        private bool BeginCardChoice(int index)
        {
            var card = encounter.Hand[index];
            if (card.Effects.Count == 0 || !Encounter.IsChoiceEffect(card.Effects[0].Type) || card.Unplayable || encounter.HandCost(index) > encounter.Energy) return false;
            var effect = card.Effects[0];
            if (effect.Condition != EffectCondition.Always || effect.RepeatCount != 1 || card.Type == CardType.Power || (effect.Target != EffectTarget.Self && effect.Target != EffectTarget.Automatic)) return false;
            bool handChoice = Encounter.IsHandChoice(effect.Type);
            if (encounter.ChoiceCards(effect.Type).Count - (handChoice ? 1 : 0) <= 0) return false;
            choosingCard = index; choosingEffect = effect.Type; chosenCardIndices.Clear(); pileScroll = Vector2.zero;
            return true;
        }

        private void DrawPendingChoice()
        {
            var options = encounter.ChoiceCards(encounter.PendingChoiceType);
            int required = encounter.PendingChoiceRequired;
            Box(new Rect(0, 0, 1200, 700), new Color(0, 0, 0, 0.8f));
            Box(new Rect(300, 65, 600, 570), new Color(0.1f, 0.14f, 0.19f));
            Label(new Rect(330, 85, 500, 35), $"SELECT CARDS {chosenCardIndices.Count}/{required}", 22, Color.white);
            pileScroll = GUI.BeginScrollView(new Rect(330, 140, 540, 400), pileScroll, new Rect(0, 0, 500, Mathf.Max(400, options.Count * 42)));
            for (int i = 0; i < options.Count; i++)
            {
                if (!GUI.Button(new Rect(0, i * 42, 480, 36), (chosenCardIndices.Contains(i) ? "[x] " : "[ ] ") + options[i].DisplayName)) continue;
                if (!chosenCardIndices.Remove(i) && chosenCardIndices.Count < required) chosenCardIndices.Add(i);
            }
            GUI.EndScrollView();
            GUI.enabled = chosenCardIndices.Count == required;
            if (GUI.Button(new Rect(625, 560, 245, 45), "CONFIRM") && encounter.SubmitPendingChoice(chosenCardIndices))
            { chosenCardIndices.Clear(); pileScroll = Vector2.zero; ResetHandVisuals(); AfterCombatAction(); }
            GUI.enabled = true;
        }

        private void DrawCardChoice()
        {
            if (choosingCard < 0 || choosingCard >= encounter.Hand.Count) { choosingCard = -1; return; }
            var options = encounter.ChoiceCards(choosingEffect);
            bool handChoice = Encounter.IsHandChoice(choosingEffect);
            int available = options.Count - (handChoice ? 1 : 0);
            if (!handChoice) available = Mathf.Min(available, 11 - encounter.Hand.Count);
            int required = Mathf.Min(Mathf.Max(0, available), encounter.Hand[choosingCard].Effects[0].SelectionCount);
            Box(new Rect(0, 0, 1200, 700), new Color(0, 0, 0, 0.8f));
            Box(new Rect(300, 65, 600, 570), new Color(0.1f, 0.14f, 0.19f));
            Label(new Rect(330, 85, 400, 35), $"SELECT CARDS {chosenCardIndices.Count}/{required}", 22, Color.white);
            if (GUI.Button(new Rect(770, 85, 100, 35), "CANCEL")) { choosingCard = -1; return; }
            pileScroll = GUI.BeginScrollView(new Rect(330, 140, 540, 400), pileScroll, new Rect(0, 0, 500, Mathf.Max(400, options.Count * 42)));
            for (int i = 0; i < options.Count; i++)
            {
                if (handChoice && i == choosingCard) continue;
                if (!GUI.Button(new Rect(0, i * 42, 480, 36), (chosenCardIndices.Contains(i) ? "[x] " : "[ ] ") + options[i].DisplayName)) continue;
                if (!chosenCardIndices.Remove(i) && chosenCardIndices.Count < required) chosenCardIndices.Add(i);
            }
            GUI.EndScrollView();
            GUI.enabled = chosenCardIndices.Count == required;
            if (GUI.Button(new Rect(625, 560, 245, 45), "CONFIRM"))
                if (encounter.Play(choosingCard, selectedEnemy, selectedEnemies, chosenCardIndices: chosenCardIndices)) { choosingCard = -1; chosenCardIndices.Clear(); ResetHandVisuals(); AfterCombatAction(); }
            GUI.enabled = true;
        }

        private void DrawEnemies()
        {
            int count = encounter.Enemies.Count;
            float width = Mathf.Min(270, 700f / Mathf.Max(1, count));
            float left = 600 - width * count / 2;
            for (int i = 0; i < count; i++)
            {
                var enemy = encounter.Enemies[i];
                float x = left + i * width;
                Box(new Rect(x + 4, 50, width - 8, 115), new Color(0.04f, 0.07f, 0.11f, 0.88f));
                Label(new Rect(x + 10, 56, width - 20, 24), $"{enemy.Name} {enemy.Health}/{enemy.MaxHealth}", 15, Color.white);
                Bar(new Rect(x + 10, 83, width - 20, 14), enemy.Health, enemy.MaxHealth, new Color(0.87f, 0.32f, 0.31f));
                var intentStyle = new GUIStyle(GUI.skin.label) { fontSize = 12, wordWrap = true };
                var intentDetails = enemy.Definition == null ? Intent(enemy) : string.Join("\n", enemy.PlannedCards.Select(card => card.DisplayName + ": " + card.Description));
                GUI.Label(new Rect(x + 10, 100, width - 20, 42), new GUIContent($"Block {enemy.Block} | {Intent(enemy)}", intentDetails), intentStyle);
                Label(new Rect(x + 10, 140, width - 20, 20), Statuses(enemy), 11, Color.white);
                if (enemy.Definition != null && enemy.Definition.Artwork != null) DrawSprite(new Rect(x + 8, 170, width - 16, 230), enemy.Definition.Artwork);
                else DrawEnemy(new Rect(x + 8, 170, width - 16, 230));
                if (enemy.Alive && selectedEnemies.Contains(i)) Label(new Rect(x + 12, 380, width - 24, 25), selectedEnemy == i ? "PRIMARY" : "SELECTED", 14, Color.white);
                GUI.enabled = openPile == null && choosingCard < 0 && enemy.Alive;
                if (GUI.Button(new Rect(x + 8, 170, width - 16, 230), "", GUIStyle.none))
                {
                    if (!Event.current.shift) selectedEnemies.Clear();
                    if (Event.current.shift && selectedEnemies.Contains(i) && selectedEnemies.Count > 1) selectedEnemies.Remove(i);
                    else selectedEnemies.Add(i);
                    selectedEnemy = selectedEnemies.Contains(i) ? i : selectedEnemies.First();
                }
                GUI.enabled = true;
            }
            if (!string.IsNullOrEmpty(GUI.tooltip))
            {
                Box(new Rect(240, 370, 720, 42), new Color(0.04f, 0.07f, 0.11f, 0.95f));
                Label(new Rect(250, 375, 700, 32), GUI.tooltip.Replace("\n", "  |  "), 12, Color.white);
            }
        }

        private static string Statuses(Combatant unit)
        {
            var items = new List<string>();
            if (unit.Weakness > 0) items.Add($"Weak {unit.Weakness}");
            if (unit.Vulnerable > 0) items.Add($"Vuln {unit.Vulnerable}");
            if (unit.Frail > 0) items.Add($"Frail {unit.Frail}");
            if (unit.Strength != 0) items.Add($"Str {unit.Strength}");
            if (unit.Dexterity != 0) items.Add($"Dex {unit.Dexterity}");
            if (unit.Poison > 0) items.Add($"Poison {unit.Poison}");
            if (unit.Artifact > 0) items.Add($"Artifact {unit.Artifact}");
            if (unit.Thorns > 0) items.Add($"Thorns {unit.Thorns}");
            if (unit.Intangible > 0) items.Add($"Intangible {unit.Intangible}");
            if (unit.Regen > 0) items.Add($"Regen {unit.Regen}");
            if (unit.Doom > 0) items.Add($"Doom {unit.Doom}");
            return string.Join("  ", items);
        }

        private void DrawPile()
        {
            Box(new Rect(0, 0, 1200, 700), new Color(0, 0, 0, 0.75f));
            Box(new Rect(300, 65, 600, 570), new Color(0.1f, 0.14f, 0.19f));
            Label(new Rect(330, 85, 400, 35), openPile, 25, Color.white);
            if (GUI.Button(new Rect(770, 85, 100, 35), "CLOSE")) { openPile = null; return; }
            if (openPile == "Run deck" && run.Screen == RunScreen.Map)
            {
                if (GUI.Button(new Rect(630, 85, 125, 35), "UPGRADE")) { openPile = "Upgrade cards"; selectedUpgrade = -1; pileScroll = Vector2.zero; }
                if (openPile == "Upgrade cards") return;
            }
            var cards = openPile == "Run deck" ? run.Deck : openPile == "Draw pile" ? encounter.DrawPile : openPile == "Exhaust pile" ? encounter.ExhaustPile : encounter.DiscardPile;
            // Do not reveal the draw order.
            pileScroll = GUI.BeginScrollView(new Rect(330, 140, 540, 465), pileScroll, new Rect(0, 0, 500, Mathf.Max(465, cards.Count * 34)));
            int row = 0;
            foreach (CardDefinition card in cards.OrderBy(card => card.DisplayName))
                GUI.Label(new Rect(5, row++ * 34, 480, 30), $"{card.DisplayName}   |   {card.Description}   |   {card.Cost} energy");
            if (cards.Count == 0) GUI.Label(new Rect(5, 0, 480, 30), "No cards in this pile.");
            GUI.EndScrollView();
        }

        private void DrawUpgradeCards()
        {
            Box(new Rect(0, 0, 1200, 700), new Color(0, 0, 0, 0.75f));
            Box(new Rect(250, 55, 700, 590), new Color(0.1f, 0.14f, 0.19f));
            Label(new Rect(280, 75, 430, 30), "UPGRADE CARDS", 25, Color.white);
            if (GUI.Button(new Rect(810, 75, 110, 35), "BACK")) { openPile = "Run deck"; return; }
            Label(new Rect(280, 115, 610, 28), "Select a card to preview its upgrade.", 14, Color.white);
            pileScroll = GUI.BeginScrollView(new Rect(280, 150, 300, 385), pileScroll, new Rect(0, 0, 275, Mathf.Max(385, run.Deck.Count * 42)));
            for (int i = 0; i < run.Deck.Count; i++)
            {
                var card = run.Deck[i];
                if (GUI.Button(new Rect(0, i * 42, 260, 37), card.DisplayName + (card.UpgradeTo == null ? "  (no upgrade)" : ""))) selectedUpgrade = i;
            }
            GUI.EndScrollView();
            if (selectedUpgrade >= 0 && selectedUpgrade < run.Deck.Count)
            {
                var card = run.Deck[selectedUpgrade];
                var upgrade = card.UpgradeTo;
                Label(new Rect(605, 155, 300, 35), card.DisplayName, 19, Color.white);
                Label(new Rect(605, 195, 300, 70), card.Description, 14, Color.white);
                if (upgrade == null) Label(new Rect(605, 275, 300, 70), "No upgrade has been defined yet.", 14, Color.white);
                else
                {
                    Label(new Rect(605, 275, 300, 35), "UPGRADES TO " + upgrade.DisplayName, 16, Color.white);
                    Label(new Rect(605, 315, 300, 85), upgrade.Description, 14, Color.white);
                    Label(new Rect(605, 405, 300, 30), $"Energy {card.Cost}  >  {upgrade.Cost}", 14, Color.white);
                    if (GUI.Button(new Rect(605, 465, 245, 50), "UPGRADE THIS COPY"))
                    {
                        if (run.UpgradeCard(selectedUpgrade)) { SaveCheckpoint(); selectedUpgrade = -1; }
                        else saveError = "Upgrade unavailable. The upgrade must be in the player card catalogue.";
                    }
                }
            }
            DrawSaveError();
        }

        private void DrawReward()
        {
            Box(new Rect(50, 30, 1100, 640), new Color(0.12f, 0.17f, 0.22f));
            int displayed = Mathf.RoundToInt(run.LastRewardMoney * Mathf.Clamp01((Time.unscaledTime - rewardStarted) / 0.7f));
            Label(new Rect(80, 55, 950, 35), $"MONEY COLLECTED: +{displayed}     TOTAL: {run.Money - run.LastRewardMoney + displayed}", 22, new Color(0.94f, 0.77f, 0.39f));
            Label(new Rect(80, 130, 900, 35), "Choose a bucket: add all three cards to your deck", 24, Color.white);
            if (run.Buckets.Count == 0)
            {
                Label(new Rect(80, 190, 900, 35), "No lootable cards are available in this biome.", 20, Color.white);
                if (GUI.Button(new Rect(80, 250, 220, 55), "CONTINUE") && run.ContinueWithoutReward()) SaveCheckpoint();
            }
            for (int i = 0; i < run.Buckets.Count; i++)
            {
                var cards = run.Buckets[i];
                string text = $"{run.BucketRarities[i].ToString().ToUpperInvariant()} BUCKET\n\n{cards[0].DisplayName}\n\n{cards[1].DisplayName}\n\n{cards[2].DisplayName}\n\nADD TO DECK";
                if (GUI.Button(new Rect(85 + i * 350, 205, 300, 330), text)) { if (run.ChooseBucket(i)) SaveCheckpoint(); return; }
            }
            DrawSaveError();
        }

        private void DrawMap()
        {
            if (openPile == "Inventory") { DrawInventory(); DrawSaveError(); return; }
            Box(new Rect(50, 30, 1100, 640), new Color(0.12f, 0.17f, 0.22f));
            Label(new Rect(75, 43, 220, 32), "CITY MAP", 25, Color.white);
            Label(new Rect(310, 48, 400, 25), $"Health {run.PlayerHealth}/{run.PlayerMaxHealth}   |   Money {run.Money}", 18, Color.white);
            GUI.enabled = openPile == null;
            if (GUI.Button(new Rect(750, 43, 165, 40), $"DECK  {run.Deck.Count}")) { openPile = "Run deck"; pileScroll = Vector2.zero; }
            if (GUI.Button(new Rect(930, 43, 170, 40), "INVENTORY")) openPile = "Inventory";
            GUI.enabled = true;
            if (run.Screen == RunScreen.Complete)
            {
                Label(new Rect(75, 100, 900, 30), "Boss defeated. Route complete.", 19, Color.white);
                GUI.enabled = openPile == null;
                if (GUI.Button(new Rect(85, 150, 220, 55), "START NEW RUN")) Restart();
                GUI.enabled = true;
            }
            else
            {
                Label(new Rect(75, 95, 900, 27), "Choose a route. Left and right lead to different bosses.", 17, Color.white);
                var start = new Vector2(600, 165);
                float[] xs = { 230, 470, 730, 970 };
                for (int i = 0; i < 4; i++)
                {
                    Road(start, new Vector2(xs[i], 255));
                    Road(new Vector2(xs[i], 255), new Vector2(xs[i], 390));
                    Road(new Vector2(xs[i], 390), new Vector2(i < 2 ? 350 : 850, 535));
                }
                Box(new Rect(545, 142, 110, 40), new Color(0.20f, 0.35f, 0.38f));
                Label(new Rect(575, 149, 90, 25), "START", 17, Color.white);
                for (int row = 0; row < 2; row++)
                    for (int col = 0; col < 4; col++)
                        if (MapNode(row, col, new Rect(xs[col] - 95, 220 + row * 135, 190, 70), $"{(col < 2 ? "WEST" : "EAST")} ROUTE {col % 2 + 1}\nENCOUNTER {row + 1}")) return;
                if (MapNode(2, 0, new Rect(255, 500, 190, 70), "WEST BOSS")) return;
                if (MapNode(2, 1, new Rect(755, 500, 190, 70), "EAST BOSS")) return;
            }
            GUI.enabled = true;
            if (openPile == "Run deck") DrawPile();
            else if (openPile == "Upgrade cards") DrawUpgradeCards();
            DrawSaveError();
        }

        private bool MapNode(int row, int col, Rect rect, string title)
        {
            GUI.enabled = openPile == null && run.CanVisit(row, col);
            bool selected = GUI.Button(rect, title);
            GUI.enabled = true;
            if (!selected || !run.Visit(row, col)) return false;
            SaveCheckpoint();
            encounter = run.Encounter;
            openPile = null;
            selectedEnemy = 0;
            selectedEnemies.Clear(); selectedEnemies.Add(0);
            ResetHandVisuals();
            return true;
        }

        private void DrawInventory()
        {
            Box(new Rect(0, 0, 1200, 700), new Color(0.08f, 0.11f, 0.15f));
            Label(new Rect(65, 45, 300, 35), "INVENTORY", 25, Color.white);
            Label(new Rect(720, 48, 260, 30), $"MONEY  {run.Money}", 20, new Color(0.94f, 0.77f, 0.39f));
            if (GUI.Button(new Rect(1010, 45, 130, 42), "BACK TO MAP")) { openPile = null; return; }
            Label(new Rect(65, 115, 440, 25), "EQUIPMENT  -  click a slot to remove", 16, Color.white);
            Slot(EquipmentSlot.Head, new Rect(230, 160, 150, 60));
            Slot(EquipmentSlot.Body, new Rect(230, 240, 150, 70));
            Slot(EquipmentSlot.Hands, new Rect(65, 250, 140, 55));
            Slot(EquipmentSlot.Accessory, new Rect(405, 250, 140, 55));
            Slot(EquipmentSlot.Legs, new Rect(230, 330, 150, 60));
            Label(new Rect(630, 115, 500, 25), "BAG  -  click an item to equip", 16, Color.white);
            int rows = Mathf.Max(4, Mathf.CeilToInt(run.Inventory.Count / 4f));
            inventoryScroll = GUI.BeginScrollView(new Rect(630, 155, 510, 420), inventoryScroll, new Rect(0, 0, 480, rows * 90));
            for (int i = 0; i < rows * 4; i++)
            {
                string text = i < run.Inventory.Count ? run.Inventory[i].Name : "";
                if (i < run.Inventory.Count && GUI.Button(new Rect((i % 4) * 120, (i / 4) * 90, 110, 80), new GUIContent(text, ItemInfo(run.Inventory[i]))))
                {
                    var item = run.Inventory[i];
                    bool changed = item.Definition != null && item.Definition.Kind == ItemKind.Consumable
                        ? run.AssignConsumable(i, selectedConsumableSlot) : run.Equip(i);
                    if (changed) SaveCheckpoint();
                    break;
                }
            }
            GUI.EndScrollView();
            Label(new Rect(65, 405, 500, 25), "CONSUMABLES - select slot, then a bag item", 14, Color.white);
            for (int i = 0; i < PrototypeRun.ConsumableSlotCount; i++)
            {
                var active = run.ConsumableAt(i);
                if (GUI.Button(new Rect(65 + i * 165, 435, 125, 45), new GUIContent((selectedConsumableSlot == i ? "> " : "") + (active == null ? "Empty" : active.Name), active == null ? "" : ItemInfo(active)))) selectedConsumableSlot = i;
                if (GUI.Button(new Rect(190 + i * 165, 435, 30, 45), "X") && run.RemoveConsumable(i)) SaveCheckpoint();
            }
            Label(new Rect(65, 490, 500, 50), GUI.tooltip, 14, Color.white);
            Label(new Rect(65, 555, 450, 25), "RELICS", 16, Color.white);
            Label(new Rect(65, 585, 500, 80), run.Relics.Count == 0 ? "No relics yet." : string.Join(", ", run.Relics), 14, Color.white);
        }

        private void Slot(EquipmentSlot slot, Rect rect)
        {
            var item = run.Equipped(slot);
            if (GUI.Button(rect, new GUIContent($"{slot}\n{(item == null ? "Empty" : item.Name)}", item == null ? "" : ItemInfo(item))) && item != null && run.Unequip(slot)) SaveCheckpoint();
        }

        private static string ItemInfo(EquipmentItem item)
        {
            if (item.Definition == null) return item.Name + " (placeholder)";
            var definition = item.Definition;
            if (definition.Kind == ItemKind.Consumable)
            {
                string use = definition.Description;
                foreach (var effect in definition.UseEffects) use += "  |  Use: " + effect.Type + " " + effect.Amount + " (" + effect.Target + ")";
                return use;
            }
            string text = definition.Description + "  Max HP +" + definition.MaxHealthBonus;
            foreach (var effect in definition.CombatStartEffects) text += "  |  Start: " + effect.Type + " " + effect.Amount + " (" + effect.Target + ")";
            return text;
        }

        private void Road(Vector2 from, Vector2 to)
        {
            Matrix4x4 old = GUI.matrix;
            Vector2 delta = to - from;
            GUI.matrix = old * Matrix4x4.TRS(new Vector3(from.x, from.y, 0), Quaternion.Euler(0, 0, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg), Vector3.one);
            Box(new Rect(0, -2, delta.magnitude, 4), new Color(0.35f, 0.42f, 0.46f));
            GUI.matrix = old;
        }

        private void DrawEnemy(Rect rect)
        {
            if (enemyIdleFrames == null || enemyIdleFrames.Length == 0)
            {
                Box(new Rect(rect.x + 45, rect.y + 35, rect.width - 90, rect.height - 35), new Color(0.27f, 0.32f, 0.36f, 0.8f));
                Label(new Rect(rect.x + 55, rect.y + 125, rect.width - 100, 25), "ENEMY SPRITE", 16, Color.white);
                return;
            }
            int frame = Mathf.FloorToInt(Time.time * Mathf.Max(0.1f, enemyFramesPerSecond)) % enemyIdleFrames.Length;
            Sprite sprite = enemyIdleFrames[frame];
            if (sprite == null) return;
            Rect textureRect = sprite.textureRect;
            Rect uv = new Rect(textureRect.x / sprite.texture.width, textureRect.y / sprite.texture.height,
                textureRect.width / sprite.texture.width, textureRect.height / sprite.texture.height);
            float ratio = textureRect.width / textureRect.height;
            float width = Mathf.Min(rect.width, rect.height * ratio);
            float height = width / ratio;
            GUI.DrawTextureWithTexCoords(new Rect(rect.center.x - width / 2, rect.yMax - height, width, height), sprite.texture, uv);
        }

        private static void DrawSprite(Rect rect, Sprite sprite)
        {
            Rect source = sprite.textureRect;
            Rect uv = new Rect(source.x / sprite.texture.width, source.y / sprite.texture.height,
                source.width / sprite.texture.width, source.height / sprite.texture.height);
            float ratio = source.width / source.height;
            float width = Mathf.Min(rect.width, rect.height * ratio);
            float height = width / ratio;
            GUI.DrawTextureWithTexCoords(new Rect(rect.center.x - width / 2, rect.center.y - height / 2, width, height), sprite.texture, uv);
        }

        private string Intent(Combatant enemy)
        {
            if (enemy.Definition != null) return enemy.PlannedCards.Count == 0 ? "Pass" : string.Join(" > ", enemy.PlannedCards.Select(card => card.DisplayName));
            return enemy.Intent == Move.Guard ? "Block 6" : $"Attack {encounter.EnemyAttackDamage(enemy, enemy.Intent == Move.HeavyStrike ? 10 : 6)}";
        }
        private void Bar(Rect rect, int value, int max, Color color)
        {
            Box(rect, new Color(0.17f, 0.19f, 0.22f));
            Box(new Rect(rect.x, rect.y, rect.width * value / max, rect.height), color);
        }
        private void Box(Rect rect, Color color) { Color old = GUI.color; GUI.color = color; GUI.DrawTexture(rect, white); GUI.color = old; }
        private static void Label(Rect rect, string text, int size, Color color)
        {
            var style = new GUIStyle(GUI.skin.label) { fontSize = size, fontStyle = FontStyle.Bold };
            style.normal.textColor = color;
            GUI.Label(rect, text, style);
        }
    }
}
