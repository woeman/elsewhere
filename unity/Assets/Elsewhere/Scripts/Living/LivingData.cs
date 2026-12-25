using System.Collections.Generic;
using UnityEngine;

namespace Elsewhere.Living
{
    /// <summary>
    /// The creatures and characters of the roaming worlds, read from Resources/Living/living.json, which
    /// tools/living-data/build.py makes (edit that and run it, not the JSON). The web preview reads the same list.
    /// </summary>
    public static class LivingData
    {
        public class Creature
        {
            public string Id, World, Name, Says, Gait, Sound;
            public Swarm.Rule Rule;
            public int Count;
            public float Scale, Low, High, Range, Leave, Near, Beat, Swing;
            public bool Escort, Sky, Shadows;
            public object Parts;
        }
        public class Person { public string Id, World, Name; public string[] Lines; public object Art; }

        static List<Creature> creatures;
        static List<Person> folk;
        public static List<Creature> Creatures { get { Load(); return creatures; } }
        public static List<Person> Folk { get { Load(); return folk; } }

        static void Load()
        {
            if (creatures != null) return;
            creatures = new List<Creature>(); folk = new List<Person>();
            var asset = Resources.Load<TextAsset>("Living/living");
            if (!asset) { Debug.LogError("Elsewhere: Resources/Living/living.json is missing, so the worlds have no creatures."); return; }
            var root = Json.Parse(asset.text);
            foreach (var o in Json.List(Json.Get(root, "creatures")))
            {
                var c = new Creature
                {
                    Id = Json.Text(o, "id"), World = Json.Text(o, "world"), Name = Json.Text(o, "name"), Says = Json.Text(o, "says"),
                    Gait = Json.Text(o, "gait"), Sound = Json.Text(o, "sound"), Rule = Swarm.Kinds[Json.Text(o, "swarm")].Copy(),
                    Count = (int)Json.Num(o, "count"), Scale = Json.Num(o, "scale"), Low = Json.Num(o, "low"), High = Json.Num(o, "high"),
                    Range = Json.Num(o, "range"), Leave = Json.Num(o, "leave"), Near = Json.Num(o, "near"), Beat = Json.Num(o, "beat"),
                    Swing = Json.Num(o, "amp") * Mathf.Deg2Rad, Escort = Json.Text(o, "way") == "escort", Sky = Yes(o, "sky"), Shadows = Yes(o, "shadows"),
                    Parts = Json.Get(o, "parts"),
                };
                foreach (var kv in Json.Obj(Json.Get(o, "tune"))) c.Rule.Set(kv.Key, (double)kv.Value);
                creatures.Add(c);
            }
            foreach (var o in Json.List(Json.Get(root, "folk")))
                folk.Add(new Person { Id = Json.Text(o, "id"), World = Json.Text(o, "world"), Name = Json.Text(o, "name"), Lines = Json.Strings(Json.Get(o, "lines")), Art = Json.Get(o, "art") });
        }

        static bool Yes(object o, string key) => Json.Get(o, key) is bool b && b;
    }
}
