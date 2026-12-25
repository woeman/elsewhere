// Plays the hearth quest (Embers.cs, Journal.cs) with stand-ins for the few Unity calls they make:
// embers in every kind of order, saving and loading between each step, old journals, and gifts.
using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Elsewhere;

string repo = args[0], scripts = repo + "/unity/Assets/Elsewhere/Scripts/";
int checks = 0;
void Is(bool ok, string what) { checks++; if (!ok) { Console.WriteLine("FAILED: " + what); Environment.Exit(1); } }
void Reload() => typeof(Journal).GetField("s", BindingFlags.NonPublic | BindingFlags.Static).SetValue(null, null);   // as if the game had been closed
void Fresh(string save = null) { UnityEngine.PlayerPrefs.All.Clear(); if (save != null) UnityEngine.PlayerPrefs.SetString("elsewhere.journal", save); Reload(); }

// The words and the data agree.
var root = Json.Parse(File.ReadAllText(repo + "/unity/Assets/Elsewhere/Resources/Haven/haven.json"));
var people = Json.List(Json.Get(root, "people")).Select(p => Json.Text(p, "id")).ToList();
Is(Embers.All.Length == 7 && Embers.All.Select(e => e.World).Distinct().Count() == 7, "seven different worlds");
Is(Embers.All.Select(e => e.Giver).Distinct().Count() == 7 && Embers.All.All(e => people.Contains(e.Giver) && e.Giver != Embers.Keeper), "seven different islanders");
Is(people.All(p => Embers.Feast.ContainsKey(p)), "everyone has something to say at the feast");
Is(Json.List(Json.Get(root, "companions")).Any(c => Json.Text(c, "id") == Embers.Rook), "the rook is in haven.json");
var code = string.Concat(Directory.GetFiles(scripts, "*Game.cs", SearchOption.AllDirectories).Append(scripts + "Wend/WendRove.cs").Select(File.ReadAllText));
foreach (var e in Embers.All) Is(code.Contains("Embers.Find(\"" + e.World + "\")"), e.World + " gives its ember");

// An old journal, from before the quest, keeps everything and starts at the beginning.
Fresh("{\"version\":1,\"met\":[\"moth-wren\"],\"done\":[\"moth-wren\"],\"asked\":[\"moth-wren\"],\"stage\":[2],\"friends\":[\"hive-drone\"],\"nerve\":31.5}");
Is(Journal.Met("moth-wren") && Journal.Befriended("hive-drone") && Journal.NerveMax == 33 && !Embers.Begun && Journal.EmberCount == 0, "an old journal loads");
Is(Embers.Find("wend") && Journal.Befriended("hive-drone"), "and takes an ember"); Reload();
Is(Embers.Has("wend") && Journal.Done("moth-wren"), "and keeps both");

var rng = new Random(7);
for (int run = 0; run < 400; run++)
{
    Fresh();
    int raised = 0; Action<Embers.Ember> count = _ => raised++; Embers.Found += count;
    Is(Embers.Jumps == 5 && Embers.GlideSink == 2.2f && Embers.GlideSpeed == 13f && Embers.FlyBoost == 38f && Embers.FlyClimb == 10f && !Embers.Undertow && !Embers.Starfall, "no gifts to start with");
    var order = Embers.All.OrderBy(_ => rng.Next()).ToList();
    int beginAt = rng.Next(9);                       // 8: never talks to Vesper at all
    for (int i = 0; i < 7; i++)
    {
        if (i == beginAt) Embers.Begin();
        if (rng.Next(3) == 0) Journal.AddLead(order[i].World);
        Is(Embers.Find(order[i].World), "found once"); Is(!Embers.Find(order[i].World), "not twice");
        if (rng.Next(2) == 0) Reload();
        Is(Embers.Has(order[i].World) && Journal.EmberCount == i + 1, "saved"); Is(Embers.Next.Length > 0, "always says what's next");
        if (i < 6 && rng.Next(2) == 0) { Is(!Embers.Lay() && Embers.Carrying == 0 && Embers.Begun && !Embers.Relit, "laying some doesn't finish it"); if (rng.Next(2) == 0) Reload(); }
    }
    Is(raised == 7, "announced once each"); Embers.Found -= count;
    int before = Journal.NerveMax;
    Is(Embers.Lay() && Embers.Relit && Journal.LaidCount == 7 && Journal.NerveMax == before + 10 && Journal.Nerve == Journal.NerveMax, "seven relight it");
    Is(!Embers.Lay(), "only once"); Reload(); Is(Embers.Relit, "and it stays lit");
    Is(Embers.Jumps == 7 && Embers.GlideSink < 2.2f && Embers.FlyBoost > 38f && Embers.FlyClimb > 10f && Embers.Undertow && Embers.Starfall && Journal.Befriended(Embers.Rook), "every gift");
}
Is(!Embers.Find("nowhere") && !Embers.Find(""), "other worlds are ignored");
Is(Journal.Spot("wend", "Sea serpent") && !Journal.Spot("wend", "Sea serpent"), "spotted once"); Reload(); Is(Journal.Spotted.Single() == "wend|Sea serpent", "and remembered");
string mine = UnityEngine.PlayerPrefs.GetString("elsewhere.journal", "");
Journal.UseTestCopy(); Is(Journal.EmberCount == 0, "a test journal is empty"); Embers.Find("pale");
Is(UnityEngine.PlayerPrefs.GetString("elsewhere.journal", "") == mine, "and leaves the player's alone");
Console.WriteLine("Hearth quest: " + checks + " checks passed.");

namespace UnityEngine
{
    public static class PlayerPrefs
    {
        public static readonly Dictionary<string, string> All = new Dictionary<string, string>();
        public static string GetString(string k, string otherwise) => All.TryGetValue(k, out var v) ? v : otherwise;
        public static void SetString(string k, string v) => All[k] = v;
        public static void DeleteKey(string k) => All.Remove(k);
        public static void Save() { }
    }
    public static class JsonUtility
    {
        static readonly System.Text.Json.JsonSerializerOptions O = new System.Text.Json.JsonSerializerOptions { IncludeFields = true };
        public static T FromJson<T>(string s) => System.Text.Json.JsonSerializer.Deserialize<T>(s, O);
        public static string ToJson(object o) => System.Text.Json.JsonSerializer.Serialize(o, o.GetType(), O);
    }
    public static class Mathf { public static float Clamp(float v, float a, float b) => Math.Max(a, Math.Min(b, v)); }
    public static class Debug { public static void LogWarning(object o) => Console.WriteLine(o); public static void Log(object o) { } }
}
