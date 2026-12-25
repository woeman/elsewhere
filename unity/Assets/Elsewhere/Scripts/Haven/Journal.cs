using System;
using System.Collections.Generic;
using UnityEngine;

namespace Elsewhere
{
    /// <summary>What the warlock remembers between sessions: friends, rumours, favours, creatures, places, the hearth's embers and his nerve.
    /// Saved as JSON in PlayerPrefs ("elsewhere.journal") whenever something changes.</summary>
    public static class Journal
    {
        [Serializable]
        class Save
        {
            public int version = 1;
            public List<string> met = new List<string>(), rumours = new List<string>(), told = new List<string>(), gathered = new List<string>(),
                asked = new List<string>(), done = new List<string>(), beaten = new List<string>(), friends = new List<string>(), places = new List<string>(),
                embers = new List<string>(), leads = new List<string>(), laid = new List<string>(), seen = new List<string>();
            public List<int> stage = new List<int>();   // beside asked: which step that favour is on
            public int hearth;                          // the main quest: 0 not heard of, 1 looking for embers, 2 relit
            public float nerve = 30f;
        }

        static string Key = "elsewhere.journal";
        static Save s;

        /// <summary>For scripted play-tests: a separate, empty journal, so the player's own is never touched.</summary>
        public static void UseTestCopy() { Key = "elsewhere.journal.test"; PlayerPrefs.DeleteKey(Key); s = null; }

        static Save S { get { if (s == null) Load(); return s; } }

        static void Load()
        {
            try { s = JsonUtility.FromJson<Save>(PlayerPrefs.GetString(Key, "{}")); }
            catch (Exception e) { Debug.LogWarning("Elsewhere: the journal could not be read, starting a new one. " + e.Message); }
            if (s == null) s = new Save();
            while (s.stage.Count < s.asked.Count) s.stage.Add(0);
            s.nerve = Mathf.Clamp(s.nerve, 1f, NerveMax);
        }

        public static void Write() { PlayerPrefs.SetString(Key, JsonUtility.ToJson(S)); PlayerPrefs.Save(); }

        static bool Add(List<string> list, string id) { if (list.Contains(id)) return false; list.Add(id); Write(); return true; }

        // People
        public static bool Met(string id) => S.met.Contains(id);
        public static bool Meet(string id) => Add(S.met, id);
        public static bool Heard(string id, int rumour) => S.rumours.Contains(id + ":" + rumour);
        public static bool Hear(string id, int rumour) => Add(S.rumours, id + ":" + rumour);
        public static int RumourCount => S.rumours.Count;
        /// <summary>Which long talks he has sat through, as "id:section".</summary>
        public static bool Told(string talk) => S.told.Contains(talk);
        public static void Tell(string talk) => Add(S.told, talk);

        // Favours: not asked, then a step number, then done.
        public static bool Asked(string id) => S.asked.Contains(id);
        public static bool Done(string id) => S.done.Contains(id);
        public static void Ask(string id) { if (S.asked.Contains(id)) return; S.asked.Add(id); S.stage.Add(0); Write(); }
        public static int StepOf(string id) { int i = S.asked.IndexOf(id); return i < 0 ? -1 : S.stage[i]; }
        public static void NextStep(string id) { int i = S.asked.IndexOf(id); if (i < 0) return; S.stage[i]++; Write(); }
        public static bool Gathered(string id, int step, int spot) => S.gathered.Contains(id + ":" + step + ":" + spot);
        public static void Gather(string id, int step, int spot) => Add(S.gathered, id + ":" + step + ":" + spot);
        public static void Finish(string id) { if (Add(S.done, id)) Nerve = NerveMax; }
        public static int Keepsakes => S.done.Count;

        // Creatures
        public static bool Beaten(string id) => S.beaten.Contains(id);
        public static bool Befriended(string id) => S.friends.Contains(id);
        public static void Beat(string id) => Add(S.beaten, id);
        public static void Befriend(string id) => Add(S.friends, id);
        public static string LastFriend => S.friends.Count > 0 ? S.friends[S.friends.Count - 1] : null;
        public static int FriendCount => S.friends.Count;

        /// <summary>A creature met in another world, for the journal's Creatures page. The world is a Wander id ("wend", "pale"...),
        /// the name is what to show ("Sea serpent"). True the first time. Safe to call every frame.</summary>
        public static bool Spot(string world, string name) => Add(S.seen, world + "|" + name);
        /// <summary>Everything spotted, as "world|name", oldest first.</summary>
        public static IReadOnlyList<string> Spotted => S.seen;

        // The hearth's embers (Embers.cs has the story; these only remember it). Ids are Wander world ids.
        public static int Hearth { get => S.hearth; set { if (S.hearth == value) return; S.hearth = value; Write(); } }
        public static bool HasEmber(string world) => S.embers.Contains(world);
        public static bool AddEmber(string world) => Add(S.embers, world);
        public static int EmberCount => S.embers.Count;
        public static bool HasLead(string world) => S.leads.Contains(world);
        public static void AddLead(string world) => Add(S.leads, world);
        public static bool Laid(string world) => S.laid.Contains(world);
        public static bool LayEmber(string world) => Add(S.laid, world);
        public static int LaidCount => S.laid.Count;

        // Places
        public static bool Been(string place) => S.places.Contains(place);
        public static bool Visit(string place) => Add(S.places, place);
        public static int PlaceCount => S.places.Count;

        /// <summary>How much of a fight he has left in him. It comes back by itself, a little a second; each keepsake adds three, the relit hearth ten.</summary>
        public static int NerveMax => 30 + 3 * S.done.Count + (S.hearth >= 2 ? 10 : 0);
        public static float Nerve { get => S.nerve; set => S.nerve = Mathf.Clamp(value, 0f, NerveMax); }
    }
}
