using System.Collections.Generic;
using UnityEngine;

namespace Elsewhere
{
    /// <summary>
    /// The warlock's look, separate from his body: the CharacterController, momentum, camera, bow and
    /// everything else stay put while the visible character swaps underneath in a puff of magic.
    /// Five slots: The Commuter (default) and The Committee, and three kept for future models.
    /// V (or d-pad right / left) cycles through the filled slots; the choice is saved between sessions.
    /// F2 swaps between the Lite and Detailed models. Each model is loaded once and kept, so switching
    /// back and forth never loads anything again. If a model is missing, the frog wizard stands in.
    /// </summary>
    public class WarlockAppearance : MonoBehaviour
    {
        public class Slot
        {
            public string Name, Spell, Lite, Detailed;
            public WarlockKind Kind;
            public Color Puff1, Puff2;
            public bool Empty => string.IsNullOrEmpty(Lite);
        }

        public const int SlotCount = 5;
        public static readonly Slot[] Roster =
        {
            new Slot { Name = "The Commuter", Spell = "Earl Grey Catastrophe", Kind = WarlockKind.Commuter,
                       Lite = "Models/Commuter/Commuter", Detailed = "Models/Commuter/CommuterDetailed",
                       Puff1 = new Color(0.3f, 1f, 0.95f), Puff2 = new Color(1f, 0.78f, 0.25f) },
            new Slot { Name = "The Committee", Spell = "Motion Carried", Kind = WarlockKind.Committee,
                       Lite = "Models/Committee/Committee", Detailed = "Models/Committee/CommitteeDetailed",
                       Puff1 = new Color(0.65f, 0.3f, 1f), Puff2 = new Color(1f, 0.82f, 0.3f) },
            new Slot { Name = "Reserved slot 3" },
            new Slot { Name = "Reserved slot 4" },
            new Slot { Name = "Reserved slot 5" },
        };

        const string PrefSlot = "Elsewhere.WarlockSlot", PrefDetail = "Elsewhere.WarlockDetailed";

        public int Index { get; private set; }
        public bool Detailed { get; private set; }
        public GltfWarlock Active { get; private set; }
        public Slot Current => Roster[Index];
        public WarlockWings Wings => Active ? Active.Wings : frogWings;

        readonly Dictionary<string, GltfWarlock> built = new Dictionary<string, GltfWarlock>();
        GameObject frog;
        WarlockWings frogWings;
        bool visible = true;
        float noteAt = -10f;
        string noteTitle = "", noteSub = "";
        GUIStyle titleStyle, subStyle, boxStyle;

        public void Init()
        {
            Index = Mathf.Clamp(PlayerPrefs.GetInt(PrefSlot, 0), 0, SlotCount - 1);
            if (Roster[Index].Empty) Index = 0;
            Detailed = PlayerPrefs.GetInt(PrefDetail, 0) == 1;
            Show(Index, false);
            Note(Current.Name, "V or d-pad to change warlock  ·  right click / RB for " + Current.Spell);
        }

        /// <summary>Next (+1) or previous (-1) filled slot, with the puff.</summary>
        public void Cycle(int dir)
        {
            int i = Index;
            for (int n = 0; n < SlotCount; n++)
            {
                i = (i + dir + SlotCount) % SlotCount;
                if (!Roster[i].Empty) break;
            }
            if (i == Index) { Note(Current.Name, "No other warlocks yet"); return; }
            Show(i, true);
            PlayerPrefs.SetInt(PrefSlot, Index);
            PlayerPrefs.Save();
        }

        public void ToggleDetail()
        {
            Detailed = !Detailed;
            PlayerPrefs.SetInt(PrefDetail, Detailed ? 1 : 0);
            PlayerPrefs.Save();
            Show(Index, true);
            Note(Detailed ? "Detailed models" : "Lite models", Detailed ? "Full geometry and fabric. F2 for Lite." : "Faster. F2 for Detailed.");
        }

        /// <summary>Hide or show the look (first person, aboard a ship) without losing which one it is.</summary>
        public void SetVisible(bool on)
        {
            visible = on;
            if (Active) Active.gameObject.SetActive(on);
            else if (frog) frog.SetActive(on);
        }

        void Show(int i, bool puff)
        {
            var slot = Roster[i];
            string path = Detailed && !string.IsNullOrEmpty(slot.Detailed) ? slot.Detailed : slot.Lite;
            var next = Get(path, slot);
            if (next == null && Detailed) next = Get(slot.Lite, slot);   // detailed missing: use Lite

            // Carry on mid-stride: the new look takes the old one's facing.
            if (Active) Active.gameObject.SetActive(false);
            if (frog) frog.SetActive(false);
            Index = i;
            Active = next;
            if (Active)
            {
                Active.gameObject.SetActive(visible);
                if (puff) Active.Pop();
            }
            else
            {
                if (!frog) frog = FrogWarlock.Make(transform, out frogWings);
                frog.SetActive(visible);
            }

            if (puff)
            {
                SwitchPuff.Play(transform.position, slot);
                Note(slot.Name, slot.Spell + "  ·  right click / RB");
            }
        }

        GltfWarlock Get(string path, Slot slot)
        {
            if (string.IsNullOrEmpty(path)) return null;
            if (built.TryGetValue(path, out var w)) return w;
            w = GltfWarlock.Load(transform, path, slot.Kind, slot.Name);
            if (w)
            {
                w.Wings = WingKit.Make(w, slot.Kind == WarlockKind.Commuter ? 0.85f : 1.05f);
                w.gameObject.SetActive(false);
            }
            built[path] = w;   // a miss is remembered too, so a missing file is only looked for once
            return w;
        }

        public void Note(string title, string sub) { noteTitle = title; noteSub = sub; noteAt = Time.unscaledTime; }

        void OnGUI()
        {
            float age = Time.unscaledTime - noteAt;
            if (age > 2.6f) return;
            if (titleStyle == null)
            {
                titleStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 26, fontStyle = FontStyle.Italic };
                subStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 14 };
                boxStyle = new GUIStyle(GUI.skin.box);
            }
            float a = Mathf.Clamp01(age / 0.15f) * Mathf.Clamp01((2.6f - age) / 0.6f);
            float rise = (1f - Mathf.Clamp01(age / 0.25f)) * 14f;
            var old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, a * 0.85f);
            var r = new Rect(Screen.width * 0.5f - 180f, 70f + rise, 360f, 64f);
            GUI.Box(r, "", boxStyle);
            GUI.color = new Color(1f, 0.93f, 0.78f, a);
            GUI.Label(new Rect(r.x, r.y + 4f, r.width, 34f), noteTitle, titleStyle);
            GUI.color = new Color(0.85f, 0.95f, 1f, a * 0.9f);
            GUI.Label(new Rect(r.x, r.y + 36f, r.width, 22f), noteSub, subStyle);
            GUI.color = old;
        }
    }

    /// <summary>Dragon wings for the glTF warlocks (the frog has his own): folded flat on the back,
    /// half open to glide, beating to fly. They ride on the chest bone, so they follow the body.</summary>
    public static class WingKit
    {
        public static WarlockWings Make(GltfWarlock w, float scale)
        {
            var holder = new GameObject("Wings");
            holder.transform.SetParent(w.Pivot, false);
            holder.layer = 2;
            var follow = holder.AddComponent<WingFollow>();
            follow.Init(w, scale);
            var rig = holder.AddComponent<WarlockWings>();
            foreach (float s in new[] { -1f, 1f })
            {
                var wing = new GameObject(s < 0 ? "Left wing" : "Right wing");
                wing.transform.SetParent(holder.transform, false);
                wing.layer = 2;
                wing.transform.localPosition = new Vector3(s * 0.12f, 0f, 0f);
                Vector3 elbow = new Vector3(s * 0.55f, 0.18f, -0.05f), wrist = new Vector3(s * 1.05f, 0.38f, 0.05f);
                var tips = new[]
                {
                    new Vector3(s * 1.85f, 0.22f, -0.15f), new Vector3(s * 1.6f, -0.12f, -0.5f),
                    new Vector3(s * 1.1f, -0.3f, -0.62f), new Vector3(s * 0.5f, -0.28f, -0.42f)
                };
                var bones = new MeshBuilder();
                bones.Beam(Vector3.zero, elbow, 0.07f, 0.07f);
                bones.Beam(elbow, wrist, 0.055f, 0.055f);
                for (int f = 0; f < 3; f++) bones.Beam(wrist, tips[f], 0.03f, 0.03f);
                bones.Cone(wrist, 0.035f, 0.14f, 5);
                var b = Build.Soft(wing.transform, "Bones", bones, "dragon", "wings (the warlock's look)");
                var membrane = new MeshBuilder();
                membrane.TriBoth(Vector3.zero, elbow, tips[3]);
                membrane.TriBoth(elbow, wrist, tips[3]);
                membrane.TriBoth(wrist, tips[2], tips[3]);
                membrane.TriBoth(wrist, tips[1], tips[2]);
                membrane.TriBoth(wrist, tips[0], tips[1]);
                var mm = Build.Soft(wing.transform, "Membrane", membrane, "wing", "wings (the warlock's look)");
                if (b) b.layer = 2;
                if (mm) mm.layer = 2;
                if (s < 0) rig.left = wing.transform; else rig.right = wing.transform;
            }
            return rig;
        }
    }

    /// <summary>Keeps the wings on the warlock's back: at the chest bone, behind it, upright with the body.
    /// Shrinks them right away when folded, so they hide behind the robe on the ground.</summary>
    public class WingFollow : MonoBehaviour
    {
        Transform chest, pivot; float scale; WarlockWings rig;

        public void Init(GltfWarlock w, float s)
        {
            pivot = w.Pivot; scale = s;
            foreach (var t in w.GetComponentsInChildren<Transform>(true)) if (t.name == "Chest") { chest = t; break; }
        }

        void LateUpdate()
        {
            if (!rig) rig = GetComponent<WarlockWings>();
            Vector3 at = chest ? chest.position : pivot.position + pivot.up * 0.3f;
            transform.position = at + pivot.up * 0.12f - pivot.forward * 0.28f * scale;
            transform.rotation = pivot.rotation;
            float open = rig ? rig.target : 0f;
            // Folded wings tuck right away (no wings poking through the robe while he walks).
            transform.localScale = Vector3.one * scale * (open < 0.05f ? 0.001f : 1f);
        }
    }
}
