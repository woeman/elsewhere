using System;
using System.Collections.Generic;

namespace Elsewhere
{
    /// <summary>
    /// The main quest, "The hearth": the fire in the castle's feasting hall has burned low because its embers blew
    /// out through the portals, one into each world. Vesper Grange tells the warlock, seven islanders each know
    /// where one fell, and he brings them back in any order and lays them in the hearth. Nothing is locked behind it,
    /// and an ember found before anyone has mentioned it still counts.
    ///
    /// All the words and rules are here (PROPOSED, not canon); Journal remembers, EmberHud shows it in every world,
    /// HavenLife and Hearth run the island's end of it. A world calls Embers.Find("its Wander id") when its deed is done.
    /// </summary>
    public static class Embers
    {
        public class Ember
        {
            /// <summary>World is the Wander id; Place its name; Giver the islander who saw it fall.</summary>
            public string World, Place, Giver;
            /// <summary>What to do there, and how to get there on foot.</summary>
            public string Deed, Way;
            /// <summary>What the islander says about it, and what they say once it's found.</summary>
            public string[] Lead; public string Thanks;
            public string Gift, GiftAbout;
        }

        public static readonly Ember[] All =
        {
            new Ember { World = "wend", Place = "the Wend", Giver = "elowen-shore",
                Deed = "Sail close to one of the giants of the Wend", Way = "Board the longship at the stone jetty, then open the portal with F",
                Lead = new[] { "Vesper's ember? It went out over the water. It didn't go out in the water. There's a difference.",
                    "Something very large has been swimming beside it ever since. For the warmth, I think.",
                    "Take the longship to the Wend. When one of the giants comes up, don't steer away. Steer close." },
                Thanks = "You went close. The water is telling everyone.",
                Gift = "Undertow", GiftAbout = "A new battle spell. It washes away whatever a creature was about to do." },
            new Ember { World = "pale", Place = "the Pale", Giver = "moth-wren",
                Deed = "Ride down the Pale until the world turns over", Way = "Take the little saucer from the floating pad by the water",
                Lead = new[] { "The moths went after it. Moths do. They came back with frost on them.",
                    "It fell on the Pale and rolled all the way down, to where the world turns over.",
                    "Follow the slope to the Turn. It will be at the bottom. Or the top. It depends when you ask." },
                Thanks = "The moths have stopped facing north. That's you, I think.",
                Gift = "Frost-light wings", GiftAbout = "You sink far more slowly in a glide, and sail further." },
            new Ember { World = "skate", Place = "the Orrery", Giver = "torren-plank",
                Deed = "Leap from one planet to another", Way = "Go in by the portal in the board shed, near the stone jetty",
                Lead = new[] { "It came through my workshop. Took a perfectly good board with it.",
                    "It's going round and round out there now, with the planets. Never lands on the same one twice.",
                    "Pick a board off the shed wall. Wait for a planet to swing close, then hit a ramp fast. And bring the board back." },
                Thanks = "Good. And the board? No. I didn't think so.",
                Gift = "Two more wingbeats", GiftAbout = "Seven jumps in a row now, where there were five." },
            new Ember { World = "car", Place = "the Braes", Giver = "bram-hiveward",
                Deed = "Pass a speed trap at 80 mph or more", Way = "Drive out of the garage beside the board shed",
                Lead = new[] { "My bees go to the Braes for the heather. Last week they came home fast. Too fast.",
                    "The ember's on the road there, and it won't be caught by anyone slow.",
                    "There are speed traps on the map. Go through one at eighty. Keep the windows up." },
                Thanks = "The bees say you were nearly quick enough to be interesting.",
                Gift = "Tailwind", GiftAbout = "Hold run while flying and your wings go half as fast again." },
            new Ember { World = "horse", Place = "the Fray", Giver = "captain-biddy",
                Deed = "Hearten both hosts in one battle", Way = "Ride through the Hoofstone, behind the stone jetty",
                Lead = new[] { "Intelligence report. One ember, last seen in the Fray, between two armies. Both of them want it. Neither may have it.",
                    "It goes to whoever gives heart to both sides. That is not strategy. That is the ember's opinion.",
                    "Use Hearten on one host, then on the other. Same battle. Dismissed." },
                Thanks = "Both sides. Unorthodox. The guards have asked me to say well done. I have declined.",
                Gift = "The Fray rook", GiftAbout = "A standard-bearer's rook has decided you're its army. It follows you about and comes when you call a friend." },
            new Ember { World = "dragon", Place = "the Welkin", Giver = "redmorn",
                Deed = "Ride the dragon up to the thin sky", Way = "Blow the dragon horn at the twin peak lookout, past the castle",
                Lead = new[] { "It went UP. Over MY yard. Without asking.",
                    "I crowed at it. It kept going. Nothing keeps going.",
                    "Take the dragon. Climb past the clouds until the sky runs thin. Tell it I am not finished." },
                Thanks = "Hm. It came down. As I ordered.",
                Gift = "Warm air", GiftAbout = "Your wings climb nearly twice as fast." },
            new Ember { World = "space", Place = "the Veil", Giver = "quill-drift",
                Deed = "Fly the Rebethan up through the Veil", Way = "Use the flight console beside the launch pad",
                Lead = new[] { "The tide has been reaching for something. Not the moon. I checked.",
                    "One of the embers never came down. It's sitting past the Veil, very bright, pretending to be a star.",
                    "Take the Rebethan straight up. Through the cloud, through the ozone, through the Veil. The tide would like its evening back." },
                Thanks = "The tide let go at dusk. It said nothing, but gratefully.",
                Gift = "Starfall", GiftAbout = "A new battle spell. The strongest you have, and guarding doesn't help against it." },
        };

        public const string Keeper = "vesper-grange";
        public const string Title = "The hearth";
        public const string FirstHint = "The windows of the feasting hall are dark tonight. Vesper Grange, outside the castle gate, may know why.";

        public static readonly string[] Opening =
        {
            "You've noticed the cold, then. The hearth in the feasting hall has never gone out. It is thinking about it now.",
            "The night the portals opened, a wind came down the chimney and went out by all of them at once. It took the embers with it. Seven.",
            "One in each world, as far as I can tell. Seven people on this island each saw one go. Ask them. They'll say it wasn't their fault.",
            "Bring them back in whatever order you like, and lay them in the hearth. I'll keep what's left of it lit. I would rather not say how.",
        };
        public static readonly string[] Ending =
        {
            "The last ember settles. The fire takes one long breath in.",
            "Then every candle in the hall lights itself, a little embarrassed to be late.",
            "Down on the island, ten doors open. Well, nine. Redmorn doesn't use a door.",
        };

        /// <summary>What each of them says when the warlock speaks to them at the feast.</summary>
        public static readonly Dictionary<string, string> Feast = new Dictionary<string, string>
        {
            { "elowen-shore", "I tied the ferry up with two knots. The water can manage by itself for one evening. It has promised." },
            { "torren-plank", "Good table, this. Whoever made it counted the legs. Sit down. Mind my mallet." },
            { "lira-net", "I brought the fish. The ones that look back stayed home." },
            { "quill-drift", "It's dry in here. Properly dry. I keep checking the floor for marks." },
            { "bram-hiveward", "One jar for every place at the table. The bees insisted. They're outside. They're not upset about it." },
            { "moth-wren", "They're all round the candles, look. They're so pleased. They're terrible at hiding it." },
            { "nessa-low", "The cows wanted to come. I said next time. They remembered that." },
            { "captain-biddy", "The perimeter is a pie. The guards have it surrounded. At ease, warlock. That is an order." },
            { "redmorn", "I can see the hall from MY yard. It is adequately lit. You may tell them I allowed it." },
            { "vesper-grange", "Warm to the back wall. I had forgotten the back wall. Thank you. Nobody say anything to the ivy." },
        };

        public static Ember Of(string world) => Array.Find(All, e => e.World == world);
        public static Ember From(string person) => Array.Find(All, e => e.Giver == person);

        public static bool Begun => Journal.Hearth >= 1;
        public static bool Relit => Journal.Hearth >= 2;
        /// <summary>Embers found but not yet laid in the hearth.</summary>
        public static int Carrying => Journal.EmberCount - Journal.LaidCount;
        public static bool Has(string world) => Journal.HasEmber(world);

        /// <summary>Raised the first time each ember is found.</summary>
        public static event Action<Ember> Found;

        public static void Begin() { if (!Begun) Journal.Hearth = 1; }

        /// <summary>A world's deed is done: the ember is his, and its gift with it. True only the first time; safe to call again.</summary>
        public static bool Find(string world)
        {
            var e = Of(world);
            if (e == null || !Journal.AddEmber(world)) return false;
            if (world == "horse") Journal.Befriend(Rook);
            Found?.Invoke(e);
            return true;
        }

        /// <summary>Lays every ember he is carrying in the hearth. True if that relit it.</summary>
        public static bool Lay()
        {
            Begin();
            foreach (var e in All) if (Has(e.World)) Journal.LayEmber(e.World);
            if (Relit || Journal.LaidCount < All.Length) return false;
            Journal.Hearth = 2;
            Journal.Nerve = Journal.NerveMax;
            return true;
        }

        /// <summary>The journal's one-line answer to "what now?".</summary>
        public static string Next =>
            Relit ? "Relit. The hall is warm, and so are you: your nerve goes up by 10."
            : !Begun && Journal.EmberCount == 0 ? "Vesper Grange, outside the castle gate, may know why the feasting hall is so cold."
            : Journal.EmberCount == All.Length ? "You have all seven embers. Lay them in the hearth in the feasting hall."
            : Journal.EmberCount + " of " + All.Length + " embers found" + (Carrying > 0 ? ", " + Carrying + " still to lay in the hearth." : ".") + " Any order will do.";

        // ---- What the embers give him -------------------------------------------------------------------
        public const string Rook = "fray-rook";
        public static bool Undertow => Has("wend");
        public static bool Starfall => Has("space");
        public static int Jumps => Has("skate") ? 7 : 5;
        public static float GlideSink => Has("pale") ? 1.2f : 2.2f;
        public static float GlideSpeed => Has("pale") ? 16f : 13f;
        public static float FlyBoost => Has("car") ? 57f : 38f;
        public static float FlyClimb => Has("dragon") ? 18f : 10f;
    }
}
