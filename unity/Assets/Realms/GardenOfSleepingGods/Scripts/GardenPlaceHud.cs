using UnityEngine;

namespace Elsewhere.Realms.GardenOfSleepingGods
{
    /// <summary>
    /// Styled dark-vellum and tarnished-gold HUD for The Garden of Sleeping Gods:
    /// displays the current landmark, Warlock view state, collider check status, and portal prompt.
    /// Press F1 to toggle the controls panel.
    /// </summary>
    public class GardenPlaceHud : MonoBehaviour
    {
        public Transform player;
        public WarlockCamera rig;
        public WarlockController body;
        public Transform portalReturn;

        public static string PortalPrompt = "";
        static string toastText = "";
        static float toastTimer;

        bool showHelp;
        Texture2D vellumTex;
        Texture2D borderTex;
        GUIStyle panelStyle;
        GUIStyle titleStyle;
        GUIStyle subStyle;
        GUIStyle promptStyle;
        GUIStyle helpStyle;

        public static void ShowToast(string message, float duration = 4f)
        {
            toastText = message;
            toastTimer = duration;
        }

        void Update()
        {
            if (toastTimer > 0f) toastTimer -= Time.deltaTime;
        }

        void LateUpdate()
        {
            // Reset per-frame prompt after OnGUI has read it on next frame? No — reset at start of Update in portal or here after render.
        }

        void OnDestroy()
        {
            if (vellumTex != null) Destroy(vellumTex);
            if (borderTex != null) Destroy(borderTex);
        }

        void EnsureStyles()
        {
            if (panelStyle != null) return;

            vellumTex = MakeSolid(new Color(0.045f, 0.06f, 0.095f, 0.86f));
            borderTex = MakeSolid(new Color(0.76f, 0.62f, 0.36f, 0.72f));

            panelStyle = new GUIStyle(GUI.skin.box);
            panelStyle.normal.background = vellumTex;
            panelStyle.padding = new RectOffset(14, 14, 10, 10);

            titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 17,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(0.92f, 0.88f, 0.78f, 1f) }
            };

            subStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                wordWrap = true,
                normal = { textColor = new Color(0.68f, 0.80f, 0.78f, 0.95f) }
            };

            promptStyle = new GUIStyle(panelStyle)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 15,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(0.95f, 0.84f, 0.58f, 1f) }
            };

            helpStyle = new GUIStyle(panelStyle)
            {
                alignment = TextAnchor.UpperLeft,
                fontSize = 12,
                wordWrap = true,
                normal = { textColor = new Color(0.86f, 0.84f, 0.78f, 0.95f) }
            };
        }

        static Texture2D MakeSolid(Color c)
        {
            var t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            t.SetPixels(new[] { c, c, c, c });
            t.Apply();
            return t;
        }

        string DescribePlace(out string whisper)
        {
            whisper = "Giant bioluminescent caps and ancient roots breathe in twilight mist.";
            if (player == null) return "The Garden of Sleeping Gods";

            Vector3 p = player.position;
            float dx, dz;

            dx = p.x; dz = p.z - 102f;
            if (dx * dx + dz * dz < 46f * 46f && p.y > 24f)
            {
                whisper = "Aethelgard's rain-carved brow overlooks the entire luminous canopy.";
                return "Temple of Weeping Stone";
            }

            dx = p.x + 50f; dz = p.z - 46f;
            if (dx * dx + dz * dz < 28f * 28f && p.y > 14f)
            {
                whisper = "A ruined gothic cloister cradles embers inside the titan's open palm.";
                return "Aethelgard's Open Palm";
            }

            dx = p.x + 30f; dz = p.z - 76f;
            if (dx * dx + dz * dz < 26f * 26f && p.y > 18f)
            {
                whisper = "A colossal moss-veined stone finger arches across the misty chasm.";
                return "The Stone Finger Bridge";
            }

            dx = p.x - 86f; dz = p.z - 22f;
            if (dx * dx + dz * dz < 44f * 44f)
            {
                whisper = "Luminous amber spores drift between Cernun-Vael's branching bone antlers.";
                return "Cernun-Vael's Mossy Spine";
            }

            dx = p.x + 92f; dz = p.z + 28f;
            if (dx * dx + dz * dz < 44f * 44f)
            {
                whisper = "Six shingled alabaster wings rise out of the glowing indigo fen.";
                return "Ophaniel's Feathered Wings";
            }

            dx = p.x - 72f; dz = p.z + 76f;
            if (dx * dx + dz * dz < 48f * 48f)
            {
                whisper = "Terraced carapace domes slumber like mossy islands in the emerald tarn.";
                return "Chelonia-Nyx's Shell Isles";
            }

            dx = p.x - 38f; dz = p.z + 34f;
            if (dx * dx + dz * dz < 24f * 24f)
            {
                whisper = "Warped timber planks and bronze censers watch the dark mirror waters.";
                return "Vesperhaven Pier";
            }

            dx = p.x; dz = p.z - 12f;
            if (dx * dx + dz * dz < 42f * 42f)
            {
                whisper = "Aethelgard's weeping tears ripple across the bioluminescent mirror lake.";
                return "The Weeping Mirror-Lake";
            }

            dx = p.x; dz = p.z + 56f;
            if (dx * dx + dz * dz < 18f * 18f)
            {
                whisper = "Ancient mycelial roots frame the threshold back to Haven Isle.";
                return "Portal Glade";
            }

            return "Mire of Towering Caps";
        }

        void OnGUI()
        {
            // Only while the garden is where the player is (not during the walk home).
            if (gameObject.scene != UnityEngine.SceneManagement.SceneManager.GetActiveScene()) return;
            EnsureStyles();

            if (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.F1)
                showHelp = !showHelp;

            string place = DescribePlace(out string whisper);
            string state = body != null && body.Flying ? "  ·  Wing Flight"
                : body != null && body.Gliding ? "  ·  Gliding"
                : body != null && body.Swimming ? "  ·  Swimming"
                : "";

            var cardRect = new Rect(16, 16, 390, 74);
            GUI.DrawTexture(new Rect(cardRect.x - 1, cardRect.y - 1, cardRect.width + 2, cardRect.height + 2), borderTex);
            GUI.Box(cardRect, GUIContent.none, panelStyle);
            GUI.Label(new Rect(cardRect.x + 14, cardRect.y + 8, cardRect.width - 28, 24), place + state, titleStyle);
            GUI.Label(new Rect(cardRect.x + 14, cardRect.y + 32, cardRect.width - 28, 36), whisper, subStyle);

            string hint = "F1: Controls  ·  C: View (" + (rig != null ? rig.ViewName : "Third person") + ")  ·  H: Back to arrival";
            var hintRect = new Rect(16, 94, 390, 24);
            GUI.Box(hintRect, GUIContent.none, panelStyle);
            GUI.Label(new Rect(hintRect.x + 12, hintRect.y + 3, hintRect.width - 24, 18), hint, subStyle);

            string activePrompt = toastTimer > 0f ? toastText : PortalPrompt;
            if (!string.IsNullOrEmpty(activePrompt))
            {
                var pRect = new Rect(Screen.width * 0.5f - 250f, Screen.height - 76f, 500f, 44f);
                GUI.DrawTexture(new Rect(pRect.x - 1, pRect.y - 1, pRect.width + 2, pRect.height + 2), borderTex);
                GUI.Box(pRect, activePrompt, promptStyle);
            }

            if (showHelp)
            {
                string controls =
                    "Warlock Controls (F1 hides)\n" +
                    "Move: WASD / Left Stick   ·   Run: Shift\n" +
                    "Look: Mouse (click game) or I J K L / Right Stick\n" +
                    "Jump (x5) & Hold to Glide: Space / A\n" +
                    "Toggle Wing Flight: F / B (Space up, Q/Ctrl down)\n" +
                    "Cast Fireball: Left Click / RT   ·   View: C\n" +
                    "Home: walk into the return arch   ·   Back to arrival: H";
                var hRect = new Rect(Screen.width - 376f, 16f, 360f, 148f);
                GUI.DrawTexture(new Rect(hRect.x - 1, hRect.y - 1, hRect.width + 2, hRect.height + 2), borderTex);
                GUI.Box(hRect, controls, helpStyle);
            }

            if (Event.current.type == EventType.Repaint)
                PortalPrompt = "";
        }
    }
}
