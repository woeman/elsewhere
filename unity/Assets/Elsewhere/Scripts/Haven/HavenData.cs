using System.Collections.Generic;
using UnityEngine;

namespace Elsewhere
{
    /// <summary>
    /// The islanders and creatures, read from Resources/Haven/haven.json. That file is made by
    /// tools/haven-data/build.py from Grok's text, the shapes in art.py and the numbers in build.py,
    /// so edit those and run it again rather than editing the JSON. Places are island coordinates (x, z south).
    /// </summary>
    public static class HavenData
    {
        public class Rumour { public string Text, About, Truth; }
        public class Step { public string Do, Text, Take, What, To, Creature; public float Secs; public Vector2[] Spots; public string[] Say; }
        public class Favour { public string Title, Ask, Keepsake, About; public List<Step> Steps = new List<Step>(); }
        public class Person
        {
            public string Id, Name, Role;
            public Vector2 Spot, Face;
            public string[] Barks;
            public Dictionary<string, string[]> Reactions, Monologues;
            public List<Rumour> Rumours = new List<Rumour>();
            public Favour Favour;
            public object Art;
        }
        public class Creature
        {
            public string Id, Name, Area, Description, Temperament, Befriend;
            public Vector2 Spot;
            public int Nerve, Power, Kind;
            public BattleCore.Move[] Moves;
            public string[] Start, CreatureWon, CreatureLost;
            public object Art;
        }

        static List<Person> people;
        static List<Creature> creatures;
        static readonly List<Creature> companions = new List<Creature>();
        public static List<Person> People { get { Load(); return people; } }
        public static List<Creature> Creatures { get { Load(); return creatures; } }
        /// <summary>Friends who came from other worlds, so they aren't standing about on the island. Only Id, Name, Description, Befriend and Art are set.</summary>
        public static List<Creature> Companions { get { Load(); return companions; } }
        public static Person FindPerson(string id) => People.Find(p => p.Id == id);
        public static Creature FindCreature(string id) => Creatures.Find(c => c.Id == id);

        /// <summary>A befriended creature by id, from the island or anywhere else.</summary>
        public static Creature FindFriend(string id) => FindCreature(id) ?? Companions.Find(c => c.Id == id);
        /// <summary>Whoever answers "Call a friend": the last creature befriended, or null.</summary>
        public static Creature LastFriend { get { var id = Journal.LastFriend; return id == null ? null : FindFriend(id); } }

        static Vector2 V2(object o) { var l = Json.List(o); return new Vector2(Json.Num(l[0]), Json.Num(l[1])); }

        static Dictionary<string, string[]> Lines(object o)
        {
            var d = new Dictionary<string, string[]>();
            foreach (var kv in Json.Obj(o)) d[kv.Key] = Json.Strings(kv.Value);
            return d;
        }

        static void Load()
        {
            if (people != null) return;
            people = new List<Person>();
            creatures = new List<Creature>();
            var asset = Resources.Load<TextAsset>("Haven/haven");
            if (!asset) { Debug.LogError("Elsewhere: Resources/Haven/haven.json is missing, so there are no islanders."); return; }
            Read(asset.text, people, creatures);
            companions.Clear();
            foreach (var o in Json.List(Json.Get(Json.Parse(asset.text), "companions")))
                companions.Add(new Creature { Id = Json.Text(o, "id"), Name = Json.Text(o, "name"), Description = Json.Text(o, "description"), Befriend = Json.Text(o, "befriend"), Art = Json.Get(o, "art") });
        }

        public static void Read(string json, List<Person> people, List<Creature> creatures)
        {
            var root = Json.Parse(json);
            foreach (var o in Json.List(Json.Get(root, "people")))
            {
                var p = new Person
                {
                    Id = Json.Text(o, "id"), Name = Json.Text(o, "name"), Role = Json.Text(o, "role"),
                    Spot = V2(Json.Get(o, "spot")), Face = V2(Json.Get(o, "face")),
                    Barks = Json.Strings(Json.Get(o, "barks")),
                    Reactions = Lines(Json.Get(o, "reactions")), Monologues = Lines(Json.Get(o, "monologues")),
                    Art = Json.Get(o, "art"),
                };
                foreach (var r in Json.List(Json.Get(o, "rumours")))
                    p.Rumours.Add(new Rumour { Text = Json.Text(r, "text"), About = Json.Text(r, "about"), Truth = Json.Text(r, "truth") });
                var f = Json.Get(o, "favour");
                p.Favour = new Favour { Title = Json.Text(f, "title"), Ask = Json.Text(f, "ask"), Keepsake = Json.Text(f, "keepsake"), About = Json.Text(f, "about") };
                foreach (var s in Json.List(Json.Get(f, "steps")))
                {
                    var spots = Json.List(Json.Get(s, "spots"));
                    var step = new Step
                    {
                        Do = Json.Text(s, "do"), Text = Json.Text(s, "text"), Take = Json.Text(s, "take"), What = Json.Text(s, "what"),
                        To = Json.Text(s, "to"), Creature = Json.Text(s, "creature"), Secs = Json.Num(s, "secs"),
                        Say = Json.Strings(Json.Get(s, "say")), Spots = new Vector2[spots.Count],
                    };
                    for (int k = 0; k < spots.Count; k++) step.Spots[k] = V2(spots[k]);
                    p.Favour.Steps.Add(step);
                }
                people.Add(p);
            }
            foreach (var o in Json.List(Json.Get(root, "creatures")))
            {
                var moves = Json.List(Json.Get(o, "moves"));
                var c = new Creature
                {
                    Id = Json.Text(o, "id"), Name = Json.Text(o, "name"), Area = Json.Text(o, "area"), Description = Json.Text(o, "description"),
                    Temperament = Json.Text(o, "temperament"), Befriend = Json.Text(o, "befriend"), Spot = V2(Json.Get(o, "spot")),
                    Nerve = (int)Json.Num(o, "nerve"), Power = (int)Json.Num(o, "power"), Kind = (int)Json.Num(o, "kind"),
                    Start = Json.Strings(Json.Get(o, "start")), CreatureWon = Json.Strings(Json.Get(o, "creature_won")),
                    CreatureLost = Json.Strings(Json.Get(o, "creature_lost")), Art = Json.Get(o, "art"),
                    Moves = new BattleCore.Move[moves.Count],
                };
                for (int k = 0; k < moves.Count; k++)
                    c.Moves[k] = new BattleCore.Move { Name = Json.Text(moves[k], "name"), Effect = Json.Text(moves[k], "effect"), Does = Json.Text(moves[k], "does") };
                creatures.Add(c);
            }
        }
    }
}
