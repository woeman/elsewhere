using System.Collections.Generic;
using UnityEngine;

namespace Elsewhere
{
    /// <summary>
    /// The look of conversations, battles and the journal: dark ink panels, thin gold lines, parchment text.
    /// Drawn at 1280 x 720 and scaled to the window. All the colours and sizes are here so ChatGPT's UI art can replace them.
    /// </summary>
    public static class HavenUi
    {
        public static readonly Color Ink = new Color(0.055f, 0.05f, 0.075f, 0.92f), Gold = new Color(0.80f, 0.66f, 0.36f),
            Paper = new Color(0.93f, 0.89f, 0.80f), Dim = new Color(0.68f, 0.64f, 0.58f), Teal = new Color(0.42f, 0.86f, 0.80f), Red = new Color(0.86f, 0.32f, 0.30f);
        static readonly Dictionary<int, GUIStyle> styles = new Dictionary<int, GUIStyle>();
        public static float W { get; private set; } = 1280f;
        public const float H = 720f;
        static Matrix4x4 old;

        public static void Begin()
        {
            float k = Screen.height / H;
            W = Screen.width / k;
            old = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(k, k, 1f));
        }
        public static void End() { GUI.matrix = old; GUI.color = Color.white; }

        public static void Fill(Rect r, Color c) { var o = GUI.color; GUI.color = c; GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = o; }

        public static void Panel(Rect r)
        {
            Fill(r, Ink);
            Color g = Gold; g.a = 0.7f;
            Fill(new Rect(r.x + 5, r.y + 5, r.width - 10, 1), g); Fill(new Rect(r.x + 5, r.yMax - 6, r.width - 10, 1), g);
            Fill(new Rect(r.x + 5, r.y + 5, 1, r.height - 10), g); Fill(new Rect(r.xMax - 6, r.y + 5, 1, r.height - 10), g);
        }

        static GUIStyle Style(int size, bool bold, TextAnchor at)
        {
            int k = size * 32 + (bold ? 16 : 0) + (int)at;
            if (styles.TryGetValue(k, out var s)) return s;
            s = new GUIStyle(GUI.skin.label) { fontSize = size, fontStyle = bold ? FontStyle.Bold : FontStyle.Normal, alignment = at, wordWrap = true, richText = false };
            s.normal.textColor = Color.white;
            return styles[k] = s;
        }

        public static void Text(Rect r, string t, int size, Color c, bool bold = false, TextAnchor at = TextAnchor.UpperLeft)
        {
            var o = GUI.color; GUI.color = c;
            GUI.Label(r, t, Style(size, bold, at));
            GUI.color = o;
        }

        public static float Tall(string t, int size, float width) => Style(size, false, TextAnchor.UpperLeft).CalcHeight(new GUIContent(t), width);

        /// <summary>A row to choose. True when it is clicked; hovering selects it.</summary>
        public static bool Row(Rect r, string label, bool on, bool live = true, int size = 17)
        {
            if (on) { Fill(r, new Color(Gold.r, Gold.g, Gold.b, 0.18f)); Fill(new Rect(r.x, r.y, 3, r.height), Gold); }
            Text(new Rect(r.x + 14, r.y, r.width - 20, r.height), label, size, live ? on ? Paper : Dim : new Color(0.42f, 0.4f, 0.38f), on, TextAnchor.MiddleLeft);
            return live && GUI.Button(r, GUIContent.none, GUIStyle.none);
        }

        public static void Bar(Rect r, float k, Color c, string label)
        {
            Fill(r, new Color(0f, 0f, 0f, 0.55f));
            Fill(new Rect(r.x + 2, r.y + 2, (r.width - 4) * Mathf.Clamp01(k), r.height - 4), c);
            Text(new Rect(r.x + 8, r.y, r.width - 16, r.height), label, 14, Paper, true, TextAnchor.MiddleLeft);
        }
    }
}
