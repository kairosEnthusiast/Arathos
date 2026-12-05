using UnityEngine;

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
        private Texture2D white;

        private void Awake()
        {
            white = Texture2D.whiteTexture;
            Restart();
        }

        private void Restart()
        {
            run = new PrototypeRun(unchecked((int)System.DateTime.UtcNow.Ticks));
            encounter = run.Encounter;
            openPile = null;
        }

        private void OnGUI()
        {
            if (run == null) return;
            float scale = Mathf.Min(Screen.width / 1200f, Screen.height / 700f);
            float x = (Screen.width - 1200 * scale) / 2;
            float y = (Screen.height - 700 * scale) / 2;
            GUI.matrix = Matrix4x4.TRS(new Vector3(x, y, 0), Quaternion.identity, Vector3.one * scale);
            Box(new Rect(0, 0, 1200, 700), new Color(0.06f, 0.08f, 0.13f));
            if (run.Screen == RunScreen.Reward) { DrawReward(); return; }
            if (run.Screen == RunScreen.Map || run.Screen == RunScreen.Complete) { DrawMap(); return; }
            var battlefield = new Rect(0, 0, 1200, 470);
            if (background != null) GUI.DrawTexture(battlefield, background, ScaleMode.ScaleAndCrop);
            else Box(battlefield, new Color(0.12f, 0.17f, 0.22f));

            Box(new Rect(0, 0, 1200, 36), new Color(0.04f, 0.07f, 0.11f, 0.9f));
            Label(new Rect(20, 6, 800, 24), "ARTIFACTS     -   -   -", 15, Color.white);
            Box(new Rect(24, 55, 205, 175), new Color(0.04f, 0.07f, 0.11f, 0.88f));
            Label(new Rect(42, 68, 165, 28), "ENERGY", 18, Color.white);
            Label(new Rect(42, 96, 165, 40), $"{encounter.Energy} / 3", 30, new Color(0.94f, 0.77f, 0.39f));
            Label(new Rect(42, 148, 165, 26), "HEALTH", 18, Color.white);
            Bar(new Rect(42, 178, 165, 17), encounter.PlayerHealth, Encounter.PlayerMaxHealth, new Color(0.25f, 0.78f, 0.55f));
            Label(new Rect(42, 198, 170, 24), $"{encounter.PlayerHealth}/{Encounter.PlayerMaxHealth}   Block {encounter.PlayerBlock}", 15, Color.white);

            Box(new Rect(457, 50, 286, 88), new Color(0.04f, 0.07f, 0.11f, 0.88f));
            Label(new Rect(474, 56, 255, 24), $"{encounter.EnemyName.ToUpperInvariant()}   {encounter.EnemyHealth}/{encounter.EnemyMaxHealth}", 19, Color.white);
            Bar(new Rect(474, 83, 250, 16), encounter.EnemyHealth, encounter.EnemyMaxHealth, new Color(0.87f, 0.32f, 0.31f));
            Label(new Rect(474, 105, 255, 24), $"Block {encounter.EnemyBlock}   |   {Intent(encounter.EnemyIntent)}", 15, Color.white);
            DrawEnemy(new Rect(465, 145, 270, 255));

            GUI.enabled = openPile == null;
            if (GUI.Button(new Rect(971, 55, 205, 65), $"DRAW PILE  {encounter.DrawCount}")) { openPile = "Draw pile"; pileScroll = Vector2.zero; }
            if (GUI.Button(new Rect(971, 130, 205, 65), $"DISCARD PILE  {encounter.DiscardCount}")) { openPile = "Discard pile"; pileScroll = Vector2.zero; }

            Box(new Rect(240, 418, 720, 42), new Color(0.04f, 0.07f, 0.11f, 0.88f));
            Label(new Rect(255, 426, 700, 28), encounter.Message, 17, Color.white);
            for (int i = 0; i < encounter.Hand.Count; i++)
            {
                Move card = encounter.Hand[i];
                GUI.enabled = openPile == null && encounter.Result == EncounterResult.Ongoing && encounter.Energy >= Encounter.Cost(card);
                if (GUI.Button(new Rect(185 + i * 168, 490, 153, 160), $"{Name(card)}\n\n{Description(card)}\n\nCost: {Encounter.Cost(card)}"))
                {
                    encounter.Play(i);
                    if (run.CollectVictory()) rewardStarted = Time.unscaledTime;
                    break;
                }
            }
            GUI.enabled = openPile == null && encounter.Result == EncounterResult.Ongoing;
            if (GUI.Button(new Rect(1025, 490, 150, 65), "END TURN")) encounter.EndTurn();
            GUI.enabled = openPile == null;
            if (GUI.Button(new Rect(1025, 570, 150, 55), "RESTART")) Restart();
            GUI.enabled = true;
            if (openPile != null) DrawPile();
        }

        private void DrawPile()
        {
            Box(new Rect(0, 0, 1200, 700), new Color(0, 0, 0, 0.75f));
            Box(new Rect(300, 65, 600, 570), new Color(0.1f, 0.14f, 0.19f));
            Label(new Rect(330, 85, 400, 35), openPile, 25, Color.white);
            if (GUI.Button(new Rect(770, 85, 100, 35), "CLOSE")) { openPile = null; return; }
            var cards = openPile == "Run deck" ? run.Deck : openPile == "Draw pile" ? encounter.DrawPile : encounter.DiscardPile;
            // Do not reveal the draw order.
            pileScroll = GUI.BeginScrollView(new Rect(330, 140, 540, 465), pileScroll, new Rect(0, 0, 500, Mathf.Max(465, cards.Count * 34)));
            int row = 0;
            foreach (Move kind in new[] { Move.Strike, Move.Guard, Move.HeavyStrike })
                for (int i = 0; i < cards.Count; i++)
                    if (cards[i] == kind) { GUI.Label(new Rect(5, row++ * 34, 480, 30), $"{Name(kind)}   |   {Description(kind)}   |   {Encounter.Cost(kind)} energy"); }
            if (cards.Count == 0) GUI.Label(new Rect(5, 0, 480, 30), "No cards in this pile.");
            GUI.EndScrollView();
        }

        private void DrawReward()
        {
            Box(new Rect(50, 30, 1100, 640), new Color(0.12f, 0.17f, 0.22f));
            int displayed = Mathf.RoundToInt(PrototypeRun.RewardMoney * Mathf.Clamp01((Time.unscaledTime - rewardStarted) / 0.7f));
            Label(new Rect(80, 55, 950, 35), $"MONEY COLLECTED: +{displayed}     TOTAL: {run.Money - PrototypeRun.RewardMoney + displayed}", 22, new Color(0.94f, 0.77f, 0.39f));
            Label(new Rect(80, 130, 900, 35), "Choose a bucket: add all three cards to your deck", 24, Color.white);
            for (int i = 0; i < run.Buckets.Count; i++)
            {
                var cards = run.Buckets[i];
                string text = $"BUCKET {i + 1}\n\n{Name(cards[0])}\n\n{Name(cards[1])}\n\n{Name(cards[2])}\n\nADD TO DECK";
                if (GUI.Button(new Rect(85 + i * 350, 205, 300, 330), text)) { run.ChooseBucket(i); return; }
            }
        }

        private void DrawMap()
        {
            Box(new Rect(50, 30, 1100, 640), new Color(0.12f, 0.17f, 0.22f));
            Label(new Rect(75, 43, 220, 32), "CITY MAP", 25, Color.white);
            Label(new Rect(310, 48, 400, 25), $"Health {run.PlayerHealth}/{Encounter.PlayerMaxHealth}   |   Money {run.Money}", 18, Color.white);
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
            if (openPile == "Inventory") DrawInventory();
            else if (openPile == "Run deck") DrawPile();
        }

        private bool MapNode(int row, int col, Rect rect, string title)
        {
            GUI.enabled = openPile == null && run.CanVisit(row, col);
            bool selected = GUI.Button(rect, title);
            GUI.enabled = true;
            if (!selected || !run.Visit(row, col)) return false;
            encounter = run.Encounter;
            openPile = null;
            return true;
        }

        private void DrawInventory()
        {
            Box(new Rect(0, 0, 1200, 700), new Color(0, 0, 0, 0.75f));
            Box(new Rect(220, 65, 760, 570), new Color(0.1f, 0.14f, 0.19f));
            Label(new Rect(250, 85, 300, 35), "INVENTORY", 25, Color.white);
            if (GUI.Button(new Rect(850, 85, 100, 35), "CLOSE")) { openPile = null; return; }
            Label(new Rect(260, 135, 400, 25), "PAPER DOLL  -  click a slot to remove", 16, Color.white);
            Slot(EquipmentSlot.Head, new Rect(400, 175, 150, 55));
            Slot(EquipmentSlot.Body, new Rect(400, 250, 150, 65));
            Slot(EquipmentSlot.Hands, new Rect(250, 260, 130, 55));
            Slot(EquipmentSlot.Accessory, new Rect(570, 260, 130, 55));
            Slot(EquipmentSlot.Legs, new Rect(400, 335, 150, 55));
            Label(new Rect(250, 425, 660, 25), "BAG  -  click an item to equip (placeholder items)", 16, Color.white);
            for (int i = 0; i < run.Inventory.Count; i++)
                if (GUI.Button(new Rect(250 + (i % 3) * 225, 465 + (i / 3) * 50, 205, 40), run.Inventory[i].Name)) { run.Equip(i); break; }
        }

        private void Slot(EquipmentSlot slot, Rect rect)
        {
            var item = run.Equipped(slot);
            if (GUI.Button(rect, $"{slot}\n{(item == null ? "Empty" : item.Name)}") && item != null) run.Unequip(slot);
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

        private static string Name(Move move) => move == Move.Guard ? "GUARD" : move == Move.HeavyStrike ? "HEAVY STRIKE" : "STRIKE";
        private static string Description(Move move) => move == Move.Guard ? "Gain 5 block" : move == Move.HeavyStrike ? "Deal 11 damage" : "Deal 6 damage";
        private static string Intent(Move move) => move == Move.Guard ? "Gain 6 block" : move == Move.HeavyStrike ? "Attack for 10" : "Attack for 6";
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
