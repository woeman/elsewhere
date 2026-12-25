using UnityEngine;

namespace Elsewhere
{
    /// <summary>
    /// A plain on-screen label for stage 1: where you are, the view and theme, the controls,
    /// and the collider check's result. Placeholder until the real UI.
    /// </summary>
    public class PlaceHud : MonoBehaviour
    {
        public Transform player;
        public WarlockCamera rig;
        public WarlockController body;
        /// <summary>A one-line prompt at the bottom of the screen (board the ship, land, and so on); set each frame.</summary>
        public static string Prompt = "";
        bool showHelp = true;
        GUIStyle promptStyle;
        GUIStyle box, small;

        string Where(out string about)
        {
            if (RealmGate.InRealm) { about = RealmGate.RealmStatus; return RealmGate.RealmTitle; }
            about = "";
            if (!player) return "";
            float x = player.position.x, z = -player.position.z, y = player.position.y;
            if (y > 600f) { about = "Stars, a ringed giant and two far worlds. Haven Isle is far below."; return "Space"; }
            if (y > 120f) { about = "High above Haven Isle"; return "The sky"; }
            bool inCastle = x > HavenIsle.CastleX0 && x < HavenIsle.CastleX1 && z > HavenIsle.CastleZ0 && z < HavenIsle.CastleZ1;
            if (inCastle && y < 16.5f)
            {
                bool nearCrypt = Vector2.Distance(new Vector2(x, z), new Vector2(-14.6f, -128f)) < 4f;
                about = nearCrypt ? "The crypt door. Locked. For later." : "Cells, chains and dripping stone under the great hall";
                return "Dungeon";
            }
            string best = ""; float bd = 1e9f;
            foreach (var p in HavenIsle.Places)
            {
                float d = (p.x - x) * (p.x - x) + (p.z - z) * (p.z - z);
                if (d < bd) { bd = d; best = p.name; about = p.about; }
            }
            return best;
        }

        void OnGUI()
        {
            if (WarlockInput.Modal) return;   // a conversation, battle or the journal has the screen
            if (box == null)
            {
                box = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.UpperLeft, fontSize = 15, wordWrap = true };
                small = new GUIStyle(GUI.skin.label) { fontSize = 13 };
            }
            if (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.F1) showHelp = !showHelp;

            string place = Where(out string about);
            string state = body && body.Riding != null ? "  (" + body.Riding.Label + ")" : body && body.Flying ? "  (flying)" : body && body.Swimming ? "  (swimming)" : body && body.Gliding ? "  (gliding)" : body && body.JumpsUsed > 1 ? "  (jump " + body.JumpsUsed + " of " + body.maxJumps + ")" : "";
            GUI.Box(new Rect(12, 12, 360, 64), place + state + "\n" + about, box);
            string view = rig ? rig.ViewName : "";
            string who = body && body.Appearance ? "   Warlock: " + body.Appearance.Current.Name : "";
            GUI.Label(new Rect(12, 80, 560, 22), "View: " + view + "   Theme: " + Look.Names[(int)Mats.Current] + who, small);
            // The collider check is for building, not playing: shown with the controls (F1), or when it finds something.
            string check = ColliderAudit.LastMissing < 0 ? "not run" :
                ColliderAudit.LastMissing == 0 ? "every solid mesh has a collider (" + ColliderAudit.LastChecked + " checked)" :
                ColliderAudit.LastMissing + " meshes with no collider (see Console)";
            if (showHelp || ColliderAudit.LastMissing > 0) GUI.Label(new Rect(12, 100, 520, 22), "Collider check: " + check, small);
            string range = player ? PracticeRange.Readout(player.position) : "";
            if (range.Length > 0) GUI.Box(new Rect(12, 144, 420, 46), range, box);
            if (Cursor.lockState != CursorLockMode.Locked)
                GUI.Label(new Rect(12, 120, 420, 22), "Click the game to look around with the mouse.", small);

            if (!string.IsNullOrEmpty(Prompt))
            {
                if (promptStyle == null) promptStyle = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.MiddleCenter, fontSize = 18 };
                GUI.Box(new Rect(Screen.width * 0.5f - 260, Screen.height - 90, 520, 40), Prompt, promptStyle);
            }

            if (showHelp)
            {
                string helpText = "Controls (F1 hides)\n" + string.Join("\n", WarlockInput.Help);
                float h = box.CalcHeight(new GUIContent(helpText), 340f) + 8f;
                GUI.Box(new Rect(Screen.width - 352, 12, 340, h), helpText, box);
            }
        }
    }
}
