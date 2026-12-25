// Plays the same seeded battles as preview/haven-isle/tests/battle-run.js, with the game's own C# rules and JSON reader.
using System; using System.IO; using System.Linq; using System.Text; using Elsewhere;
var root = Json.Parse(File.ReadAllText(args[0]));
var o = new StringBuilder(); int ci = 0;
foreach (var c in Json.List(Json.Get(root, "creatures")))
{
    var moves = Json.List(Json.Get(c, "moves")).Select(m => new BattleCore.Move { Name = Json.Text(m, "name"), Does = Json.Text(m, "does") }).ToArray();
    for (int g = 0; g < 200; g++)
    {
        var b = new BattleCore(moves, (int)Json.Num(c, "nerve"), (int)Json.Num(c, "power"), (int)Json.Num(c, "kind"), 30, 30 + (g % 11) * 3, g % 2 == 1, (uint)(1000 * ci + g), g % 3 > 0, g % 5 > 1);
        uint r = (uint)(g * 7919 + ci); int n = 0;
        while (b.End == BattleEnd.None && n++ < 80)
        {
            unchecked { r = r * 69069u + 12345u; }
            int k = (int)((r >> 16) % 60); int s = k == 0 ? 6 : k > 50 ? 7 + k % 2 : k % 6; b.Play((Spell)s);
            o.Append($"{ci} {g} {s} {b.Foe} {b.Nerve} {b.Trust} {b.Intent} {b.Intends} {b.SignatureWait} {(b.End == BattleEnd.None ? 0 : 1)} ").Append(string.Join(",", b.Log.Select(e => e.Who[0] + e.What + e.Amount))).Append('\n');
        }
    }
    ci++;
}
Console.Write(o);
