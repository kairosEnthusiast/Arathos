using UnityEngine;

namespace Arathos.Prototype
{
    public sealed class EncounterView : MonoBehaviour
    {
        private Encounter encounter;
        private Texture2D white;

        private void Awake()
        {
            white = Texture2D.whiteTexture;
            Restart();
        }

        private void Restart() => encounter = new Encounter(unchecked((int)System.DateTime.UtcNow.Ticks));

        private void OnGUI()
        {
            if (encounter == null) return;
            float scale = Mathf.Min(Screen.width / 1200f, Screen.height / 700f);
            float x = (Screen.width - 1200 * scale) / 2;
            float y = (Screen.height - 700 * scale) / 2;
            GUI.matrix = Matrix4x4.TRS(new Vector3(x, y, 0), Quaternion.identity, Vector3.one * scale);
            Box(new Rect(0, 0, 1200, 700), new Color(0.06f, 0.08f, 0.13f));
            Box(new Rect(30, 30, 1140, 380), new Color(0.12f, 0.17f, 0.22f));
            Label(new Rect(55, 48, 600, 35), "ARATHOS  /  ENCOUNTER PROTOTYPE", 22, Color.white);
            Label(new Rect(65, 135, 340, 35), "HERO", 28, Color.white);
            Bar(new Rect(65, 177, 300, 24), encounter.PlayerHealth, Encounter.PlayerMaxHealth, new Color(0.25f, 0.78f, 0.55f));
            Label(new Rect(65, 205, 400, 30), $"Health {encounter.PlayerHealth}/{Encounter.PlayerMaxHealth}   Block {encounter.PlayerBlock}", 18, Color.white);
            Label(new Rect(735, 115, 400, 40), "KAIJU", 32, new Color(1f, 0.65f, 0.45f));
            Bar(new Rect(735, 177, 350, 24), encounter.EnemyHealth, Encounter.EnemyMaxHealth, new Color(0.87f, 0.32f, 0.31f));
            Label(new Rect(735, 205, 400, 30), $"Health {encounter.EnemyHealth}/{Encounter.EnemyMaxHealth}   Block {encounter.EnemyBlock}", 18, Color.white);
            Label(new Rect(735, 252, 400, 30), $"Intent: {Intent(encounter.EnemyIntent)}", 20, Color.white);
            Label(new Rect(65, 320, 1000, 35), encounter.Message, 20, Color.white);
            Label(new Rect(45, 432, 800, 30), $"ENERGY {encounter.Energy}/3     DRAW {encounter.DrawCount}     DISCARD {encounter.DiscardCount}", 19, Color.white);
            for (int i = 0; i < encounter.Hand.Count; i++)
            {
                Move card = encounter.Hand[i];
                GUI.enabled = encounter.Result == EncounterResult.Ongoing && encounter.Energy >= Encounter.Cost(card);
                if (GUI.Button(new Rect(45 + i * 172, 480, 155, 150), $"{Name(card)}\n\n{Description(card)}\n\nCost: {Encounter.Cost(card)}"))
                {
                    encounter.Play(i);
                    break;
                }
            }
            GUI.enabled = encounter.Result == EncounterResult.Ongoing;
            if (GUI.Button(new Rect(940, 480, 210, 65), "END TURN")) encounter.EndTurn();
            GUI.enabled = true;
            if (GUI.Button(new Rect(940, 560, 210, 55), "RESTART")) Restart();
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
