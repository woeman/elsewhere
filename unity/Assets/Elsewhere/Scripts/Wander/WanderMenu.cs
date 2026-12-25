using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Elsewhere
{
    /// <summary>
    /// The title screen and the Wander cards. Lives in the Title scene (made by Elsewhere > Wander >
    /// Make title scene, which also puts it first in the build). Controller first:
    /// left stick or d-pad to choose, A to go, B to go back. Keyboard: arrows or W A S D, Enter or Space
    /// to go, Esc or Backspace to go back. A click on a card works too.
    /// "Wander" opens the seven world cards; "Haven Isle" is the whole walk, with every portal where it was.
    /// </summary>
    public class WanderMenu : MonoBehaviour
    {
        /// <summary>Set by the back key so the menu opens straight onto the cards.</summary>
        public static bool OpenCardsOnLoad;
        public static bool OverlayOpen => overlay != null && overlay.enabled;
        static WanderMenu overlay;

        enum Page { Title, Cards }
        Page page;
        int titleSel, cardSel;
        bool isOverlay;
        float navCool;
        Vector2 lastNav;
        string toast = ""; float toastUntil;

        readonly Dictionary<string, Texture2D> cards = new Dictionary<string, Texture2D>();
        Texture2D sky, white;
        GUIStyle big, sub, cardName, cardBlurb, button, badge, foot;
        float scale = 1f;

        static readonly string[] TitleItems = { "Wander", "Haven Isle", "Quit" };
        static readonly string[] TitleBlurbs =
        {
            "Straight into a world. No walking to your quarters.",
            "The whole island on foot, every portal where it always was.",
            "",
        };
        const int Cols = 4;

        /// <summary>No title scene in the build: put the menu over the current scene instead.</summary>
        public static void ShowOverlay()
        {
            if (overlay == null)
            {
                var go = new GameObject("Wander menu (overlay)");
                DontDestroyOnLoad(go);
                overlay = go.AddComponent<WanderMenu>();
                overlay.isOverlay = true;
            }
            overlay.enabled = true;
            overlay.page = Page.Cards;
            Time.timeScale = 0f;
        }

        void Start()
        {
            if (!isOverlay)
            {
                // The title scene is empty: make a camera so the screen isn't black-on-nothing.
                if (Camera.main == null)
                {
                    var camGo = new GameObject("Title camera");
                    var cam = camGo.AddComponent<Camera>();
                    cam.clearFlags = CameraClearFlags.SolidColor;
                    cam.backgroundColor = new Color(0.04f, 0.035f, 0.06f);
                    camGo.tag = "MainCamera";
                    camGo.AddComponent<AudioListener>();
                }
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                Time.timeScale = 1f;
                page = OpenCardsOnLoad ? Page.Cards : Page.Title;
                OpenCardsOnLoad = false;
            }
            WanderReturn.Ensure();
            // The scripted tours happen on the island, so they skip the title screen.
            var args = System.Environment.GetCommandLineArgs();
            if (!isOverlay && !scripted && (System.Array.IndexOf(args, "-elsewhereHaven") >= 0 || System.Array.IndexOf(args, "-elsewhereEmbers") >= 0 || System.Array.IndexOf(args, "-elsewhereDemo") >= 0))
            { scripted = true; Wander.GoHavenIsle(); }
        }
        static bool scripted;

        void Close()
        {
            if (!isOverlay) return;
            enabled = false;
            Time.timeScale = 1f;
        }

        // ---------- input ----------

        void Update()
        {
            Vector2 nav = Vector2.zero;
            bool go = false, back = false;
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.leftArrowKey.isPressed || kb.aKey.isPressed) nav.x -= 1;
                if (kb.rightArrowKey.isPressed || kb.dKey.isPressed) nav.x += 1;
                if (kb.upArrowKey.isPressed || kb.wKey.isPressed) nav.y += 1;
                if (kb.downArrowKey.isPressed || kb.sKey.isPressed) nav.y -= 1;
                go |= kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame;
                back |= kb.escapeKey.wasPressedThisFrame || kb.backspaceKey.wasPressedThisFrame;
                if (isOverlay) back |= kb.mKey.wasPressedThisFrame;
            }
            var pad = Gamepad.current;
            if (pad != null)
            {
                nav += pad.leftStick.ReadValue() + pad.dpad.ReadValue();
                go |= pad.buttonSouth.wasPressedThisFrame || (!isOverlay && pad.startButton.wasPressedThisFrame);
                back |= pad.buttonEast.wasPressedThisFrame;
            }
#endif
            Step(nav, go, back);
        }

        void Step(Vector2 nav, bool go, bool back)
        {
            // Stick and d-pad: one step per push, then repeat while held.
            Vector2 n = new Vector2(Mathf.Abs(nav.x) > 0.5f ? Mathf.Sign(nav.x) : 0f, Mathf.Abs(nav.y) > 0.5f ? Mathf.Sign(nav.y) : 0f);
            navCool -= Time.unscaledDeltaTime;
            bool fresh = n != lastNav;
            lastNav = n;
            if (n != Vector2.zero && (fresh || navCool <= 0f))
            {
                navCool = fresh ? 0.38f : 0.13f;
                Move((int)n.x, (int)-n.y);
            }
            if (go) Choose();
            else if (back)
            {
                if (page == Page.Cards && !isOverlay) page = Page.Title;
                else Close();
            }
        }

        void Move(int dx, int dy)
        {
            if (page == Page.Title)
            {
                titleSel = Mathf.Clamp(titleSel + dy + dx, 0, TitleItems.Length - 1);
                return;
            }
            int count = Wander.Worlds.Count;
            if (count == 0) return;
            int col = cardSel % Cols, row = cardSel / Cols;
            col += dx; row += dy;
            int rows = (count + Cols - 1) / Cols;
            row = Mathf.Clamp(row, 0, rows - 1);
            int inRow = Mathf.Min(Cols, count - row * Cols);
            col = Mathf.Clamp(col, 0, inRow - 1);
            cardSel = row * Cols + col;
        }

        void Choose()
        {
            if (page == Page.Title)
            {
                switch (titleSel)
                {
                    case 0: page = Page.Cards; break;
                    case 1: Close(); Wander.GoHavenIsle(); break;
                    case 2: Application.Quit(); break;
                }
                return;
            }
            if (cardSel < 0 || cardSel >= Wander.Worlds.Count) return;
            var w = Wander.Worlds[cardSel];
            if (!w.Playable) { Toast(Cap(w.Activity) + " is still being built."); return; }
            Close();
            Wander.Go(w);
        }

        void Toast(string s) { toast = s; toastUntil = Time.unscaledTime + 2.5f; }
        static string Cap(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpper(s[0]) + s.Substring(1);

        // ---------- drawing ----------

        void Styles()
        {
            float s = Mathf.Clamp(Screen.height / 1080f, 0.6f, 2.5f);
            if (big != null && Mathf.Approximately(s, scale)) return;
            scale = s;
            Color ink = new Color(0.93f, 0.89f, 0.82f), dim = new Color(0.72f, 0.65f, 0.62f);
            big = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(110 * s), alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Normal };
            big.normal.textColor = ink;
            sub = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(22 * s), alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Italic, wordWrap = true };
            sub.normal.textColor = dim;
            button = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(40 * s), alignment = TextAnchor.MiddleCenter };
            button.normal.textColor = ink;
            cardName = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(26 * s), alignment = TextAnchor.LowerLeft, wordWrap = true, fontStyle = FontStyle.Bold };
            cardName.normal.textColor = Color.white;
            cardBlurb = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(15 * s), alignment = TextAnchor.UpperLeft, wordWrap = true };
            cardBlurb.normal.textColor = dim;
            badge = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(13 * s), alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            badge.normal.textColor = new Color(0.1f, 0.08f, 0.1f);
            foot = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(16 * s), alignment = TextAnchor.MiddleCenter };
            foot.normal.textColor = dim;
        }

        void OnGUI()
        {
            Styles();
            GUI.depth = -100;
            if (sky == null) sky = SkyTexture(4, 128, new Color(0.19f, 0.14f, 0.21f), new Color(0.03f, 0.03f, 0.05f), 0f);
            if (white == null) { white = new Texture2D(1, 1); white.SetPixel(0, 0, Color.white); white.Apply(); }
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), sky);
            Stars();
            if (page == Page.Title) DrawTitle(); else DrawCards();
            if (Time.unscaledTime < toastUntil)
                GUI.Label(new Rect(0, Screen.height - 110 * scale, Screen.width, 30 * scale), toast, sub);
        }

        void Stars()
        {
            var old = GUI.color;
            float t = Time.unscaledTime;
            for (int i = 0; i < 90; i++)
            {
                float x = Mathf.Repeat(Hash(i) * Screen.width + t * (4f + 10f * Hash(i + 7)), Screen.width);
                float y = Hash(i + 300) * Screen.height * 0.8f;
                float a = 0.25f + 0.5f * Mathf.Abs(Mathf.Sin(t * (0.5f + Hash(i + 50)) + i));
                GUI.color = new Color(1f, 0.95f, 0.85f, a);
                float r = (1f + 2f * Hash(i + 99)) * scale;
                GUI.DrawTexture(new Rect(x, y, r, r), white);
            }
            GUI.color = old;
        }

        static float Hash(int i) { float f = Mathf.Sin(i * 127.1f + 311.7f) * 43758.5453f; return f - Mathf.Floor(f); }

        void DrawTitle()
        {
            float w = Screen.width, h = Screen.height;
            GUI.Label(new Rect(0, h * 0.14f, w, 150 * scale), "Elsewhere", big);
            GUI.Label(new Rect(0, h * 0.14f + 140 * scale, w, 34 * scale), "A warlock, an island, and seven ways out", sub);
            float y = h * 0.5f;
            for (int i = 0; i < TitleItems.Length; i++)
            {
                var r = new Rect(w * 0.5f - 220 * scale, y + i * 84 * scale, 440 * scale, 64 * scale);
                bool sel = i == titleSel;
                if (r.Contains(Event.current.mousePosition))
                {
                    if (Event.current.type == EventType.MouseMove || Event.current.type == EventType.MouseDown) titleSel = i;
                    if (Event.current.type == EventType.MouseUp) { titleSel = i; Choose(); Event.current.Use(); }
                }
                Panel(r, sel ? new Color(0.92f, 0.78f, 0.55f, 0.95f) : new Color(1f, 1f, 1f, 0.07f), sel ? 3f : 1f);
                var old = button.normal.textColor;
                if (sel) button.normal.textColor = new Color(0.12f, 0.08f, 0.1f);
                GUI.Label(r, TitleItems[i], button);
                button.normal.textColor = old;
            }
            GUI.Label(new Rect(0, y + TitleItems.Length * 84 * scale + 6 * scale, w, 30 * scale), TitleBlurbs[titleSel], sub);
            GUI.Label(new Rect(0, h - 48 * scale, w, 30 * scale), "Stick or arrows to choose  ·  A / Enter to go", foot);
        }

        void DrawCards()
        {
            float sw = Screen.width, sh = Screen.height;
            GUI.Label(new Rect(0, sh * 0.04f, sw, 90 * scale), "Wander", new GUIStyle(big) { fontSize = Mathf.RoundToInt(64 * scale) });
            GUI.Label(new Rect(0, sh * 0.04f + 80 * scale, sw, 30 * scale), "Pick a world and you're in it. M or hold Start brings you back here.", sub);

            var list = Wander.Worlds;
            if (list.Count == 0) { GUI.Label(new Rect(0, sh * 0.5f, sw, 40), "No worlds registered yet.", sub); return; }
            cardSel = Mathf.Clamp(cardSel, 0, list.Count - 1);
            float gap = 22 * scale;
            float cw = Mathf.Min((sw - gap * (Cols + 1)) / Cols, 400 * scale);
            float ch = cw * 0.62f + 92 * scale;
            int rows = (list.Count + Cols - 1) / Cols;
            float top = Mathf.Max(sh * 0.04f + 130 * scale, (sh - rows * ch - (rows - 1) * gap) * 0.5f + 30 * scale);
            for (int i = 0; i < list.Count; i++)
            {
                int row = i / Cols, col = i % Cols;
                int inRow = Mathf.Min(Cols, list.Count - row * Cols);
                float left = (sw - inRow * cw - (inRow - 1) * gap) * 0.5f;
                var r = new Rect(left + col * (cw + gap), top + row * (ch + gap), cw, ch);
                if (r.Contains(Event.current.mousePosition))
                {
                    if (Event.current.type == EventType.MouseMove || Event.current.type == EventType.MouseDown) cardSel = i;
                    if (Event.current.type == EventType.MouseUp) { cardSel = i; Choose(); Event.current.Use(); }
                }
                Card(r, list[i], i == cardSel);
            }
            GUI.Label(new Rect(0, sh - 48 * scale, sw, 30 * scale),
                isOverlay ? "A / Enter to go  ·  B / Esc to close" : "A / Enter to go  ·  B / Esc for the title screen", foot);
        }

        void Card(Rect r, WanderWorld w, bool sel)
        {
            float lift = sel ? 6f * scale * (1f + 0.25f * Mathf.Sin(Time.unscaledTime * 3f)) : 0f;
            r.y -= lift;
            Panel(new Rect(r.x - 4 * scale, r.y - 4 * scale, r.width + 8 * scale, r.height + 8 * scale),
                  sel ? new Color(0.95f, 0.8f, 0.55f, 1f) : new Color(1f, 1f, 1f, 0.08f), 1f);
            Panel(r, new Color(0.07f, 0.06f, 0.09f, 1f), 1f);
            var pic = new Rect(r.x, r.y, r.width, r.width * 0.62f);
            GUI.DrawTexture(pic, Picture(w), ScaleMode.ScaleAndCrop);
            if (!w.Playable)
            {
                var old = GUI.color;
                GUI.color = new Color(0f, 0f, 0f, 0.35f);
                GUI.DrawTexture(pic, white);
                GUI.color = new Color(0.95f, 0.8f, 0.55f, 0.95f);
                var b = new Rect(pic.xMax - 120 * scale, pic.y + 10 * scale, 110 * scale, 24 * scale);
                GUI.DrawTexture(b, white);
                GUI.color = old;
                GUI.Label(b, "BEING BUILT", badge);
            }
            var nameRect = new Rect(pic.x + 12 * scale, pic.yMax - 60 * scale, pic.width - 24 * scale, 54 * scale);
            var shadow = new GUIStyle(cardName); shadow.normal.textColor = new Color(0, 0, 0, 0.7f);
            GUI.Label(new Rect(nameRect.x + 2, nameRect.y + 2, nameRect.width, nameRect.height), Cap(w.Activity), shadow);
            GUI.Label(nameRect, Cap(w.Activity), cardName);
            GUI.Label(new Rect(r.x + 12 * scale, pic.yMax + 10 * scale, r.width - 24 * scale, r.height - pic.height - 14 * scale), w.Blurb ?? "", cardBlurb);
        }

        void Panel(Rect r, Color c, float _)
        {
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, white);
            GUI.color = old;
        }

        Texture2D Picture(WanderWorld w)
        {
            if (cards.TryGetValue(w.Id, out var t) && t) return t;
            t = string.IsNullOrEmpty(w.Card) ? null : Resources.Load<Texture2D>(w.Card);
            if (t == null) t = Placeholder(w);
            cards[w.Id] = t;
            return t;
        }

        /// <summary>A painted stand-in until the world has its own card: sky gradient, a few stars,
        /// and a hill line, all from the world's two tints.</summary>
        static Texture2D Placeholder(WanderWorld w)
        {
            const int W = 320, H = 200;
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[W * H];
            int seed = w.Id.GetHashCode();
            float ph = (seed & 255) / 40f;
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float v = y / (float)(H - 1);   // 0 bottom, 1 top
                    Color c = Color.Lerp(w.TintBottom, w.TintTop, v);
                    float hill = 0.3f + 0.08f * Mathf.Sin(x * 0.02f + ph) + 0.05f * Mathf.Sin(x * 0.051f + ph * 2f);
                    if (v < hill) c = Color.Lerp(w.TintBottom * 0.55f, w.TintBottom, v / hill);
                    float sx = Hash(x * 73 + y * 1031 + seed);
                    if (v > hill + 0.1f && sx > 0.996f) c = Color.Lerp(c, Color.white, 0.8f);
                    c.a = 1f;
                    px[y * W + x] = c;
                }
            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        static Texture2D SkyTexture(int w, int h, Color top, Color bottom, float _)
        {
            var t = new Texture2D(w, h) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < h; y++)
            {
                var c = Color.Lerp(bottom, top, y / (float)(h - 1));
                for (int x = 0; x < w; x++) t.SetPixel(x, y, c);
            }
            t.Apply();
            return t;
        }
    }
}
