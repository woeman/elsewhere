using System.Collections.Generic;

namespace Elsewhere
{
    public enum Spell { Fireball, Signature, Ward, Kindness, Chicken, CallFriend, SlipAway, Undertow, Starfall }
    public enum BattleEnd { None, CreatureGivesIn, Befriended, WarlockGivesIn, SlippedAway }

    /// <summary>
    /// The rules of a creature battle, with no Unity in them, so they can be tested on their own.
    /// preview/haven-isle/battle.js is the same rules in JavaScript: change both together, then run
    /// tools/haven-data/test.sh, which plays thousands of seeded battles through each and compares them.
    ///
    /// Each turn the creature shows what it is about to do. The warlock answers with one spell, then the
    /// creature acts. Two ways to finish: wear its nerve down to nothing, or win its trust (100).
    /// All whole numbers.
    /// </summary>
    public class BattleCore
    {
        public class Move { public string Name, Effect, Does; }

        /// <summary>One thing that happened, for the screen to show in order.</summary>
        public struct Event { public string Who, What; public int Amount; }

        public readonly Move[] Moves;
        public readonly int FoeMax, Power, Kind, NerveMax;
        public int Foe, Nerve, Trust, Turn, SignatureWait, ChickenTurns, Intent;
        public bool Hindered, Staggered, ChickenUsed, FriendUsed, UndertowUsed, StarfallUsed;
        public readonly bool HasFriend, HasUndertow, HasStarfall;   // the last two are gifts from the Wend and the Veil
        public BattleEnd End = BattleEnd.None;
        public readonly List<Event> Log = new List<Event>();
        uint rng;

        public BattleCore(Move[] moves, int foeNerve, int power, int kind, int nerve, int nerveMax, bool hasFriend, uint seed, bool undertow = false, bool starfall = false)
        {
            Moves = moves; Foe = FoeMax = foeNerve; Power = power; Kind = kind;
            Nerve = nerve; NerveMax = nerveMax; HasFriend = hasFriend; HasUndertow = undertow; HasStarfall = starfall; rng = seed;
            Intent = Next(4);
        }

        int Next(int n) { unchecked { rng = rng * 1664525u + 1013904223u; } return (int)((rng >> 16) % (uint)n); }

        /// <summary>What the creature is about to do: strike, heavy, drain, hinder, guard, or cluck / dazed.</summary>
        public string Intends => ChickenTurns > 0 ? "cluck" : Staggered ? "dazed" : Moves[Intent].Does;

        public bool Can(Spell s)
        {
            if (End != BattleEnd.None) return false;
            if (s == Spell.Signature) return SignatureWait == 0;
            if (s == Spell.Chicken) return !ChickenUsed;
            if (s == Spell.CallFriend) return HasFriend && !FriendUsed;
            if (s == Spell.Undertow) return HasUndertow && !UndertowUsed;
            if (s == Spell.Starfall) return HasStarfall && !StarfallUsed;
            return true;
        }

        void Say(string who, string what, int amount = 0) => Log.Add(new Event { Who = who, What = what, Amount = amount });

        void Hurt(int d, string how)
        {
            if (Intends == "guard" || ChickenTurns > 0) d = (d + 1) / 2;
            if (Hindered) d = (d + 1) / 2;
            Foe = Foe - d < 0 ? 0 : Foe - d;
            Say("warlock", how, d);
        }

        void Upset(int t) { Trust = Trust - t < 0 ? 0 : Trust - t; }

        /// <summary>One whole turn: the warlock's spell, then the creature's answer. Log holds what happened.</summary>
        public void Play(Spell s)
        {
            Log.Clear();
            if (!Can(s)) return;
            Turn++;
            string intends = Intends;
            bool ward = false, spent = true;
            switch (s)
            {
                case Spell.Fireball: Hurt(5 + Next(4), "fireball"); Upset(8); break;
                case Spell.Signature: Hurt(11 + Next(5), "signature"); Upset(16); SignatureWait = 4; break;
                case Spell.Ward: ward = true; spent = false; Say("warlock", "ward"); break;
                case Spell.Kindness:
                {
                    int t = Kind;
                    if (intends == "guard" || intends == "hinder" || intends == "cluck") t = t * 3 / 2;
                    else if (intends == "dazed") t *= 2;
                    else if (intends == "heavy") t /= 2;
                    if (Foe * 2 <= FoeMax) t += 6;
                    if (Hindered) t = (t + 1) / 2;
                    Trust = Trust + t > 100 ? 100 : Trust + t;
                    Say("warlock", "kindness", t);
                    break;
                }
                case Spell.Chicken: ChickenUsed = true; ChickenTurns = 2; Staggered = false; intends = "cluck"; spent = false; Say("warlock", "chicken"); break;
                case Spell.CallFriend:
                {
                    FriendUsed = true;
                    Hurt(6, "friend");
                    int h = NerveMax - Nerve < 8 ? NerveMax - Nerve : 8;
                    Nerve += h;
                    Say("friend", "heal", h);
                    break;
                }
                case Spell.Undertow:   // hurts a little, and carries off whatever the creature had in mind
                    UndertowUsed = true;
                    Hurt(7 + Next(3), "undertow"); Upset(4);
                    if (ChickenTurns == 0) intends = "swept";
                    break;
                case Spell.Starfall:   // guarding is no help against it
                {
                    StarfallUsed = true;
                    int d = 16 + Next(7);
                    if (Hindered) d = (d + 1) / 2;
                    Foe = Foe - d < 0 ? 0 : Foe - d;
                    Say("warlock", "starfall", d); Upset(20);
                    break;
                }
                case Spell.SlipAway: End = BattleEnd.SlippedAway; Say("warlock", "slip"); return;
            }
            if (spent) Hindered = false;
            if (SignatureWait > 0) SignatureWait--;
            if (Foe == 0) { End = BattleEnd.CreatureGivesIn; return; }
            if (Trust >= 100) { End = BattleEnd.Befriended; return; }

            bool wasStaggered = Staggered;
            Staggered = false;
            int hit = 0;
            switch (intends)
            {
                case "cluck": ChickenTurns--; Say("creature", "cluck"); break;
                case "dazed": Say("creature", "dazed"); break;
                case "swept": Say("creature", "swept"); break;
                case "strike": hit = Power + Next(3); break;
                case "heavy": hit = Power * 2 + Next(4); break;
                case "drain": hit = Power; break;
                case "hinder": if (ward) Say("creature", "warded"); else { Hindered = true; Say("creature", "hinder"); } break;
                case "guard": Say("creature", "guard"); break;
            }
            if (hit > 0)
            {
                if (ward) hit /= 5;
                Nerve = Nerve - hit < 0 ? 0 : Nerve - hit;
                Say("creature", intends, hit);
                if (intends == "drain" && !ward) { int h = FoeMax - Foe < hit ? FoeMax - Foe : hit; Foe += h; Say("creature", "heal", h); }
                if (intends == "heavy" && ward) { Staggered = true; Say("creature", "staggered"); }
            }
            if (Nerve == 0) { End = BattleEnd.WarlockGivesIn; return; }
            if (intends == "cluck" && ChickenTurns > 0) return;      // still a chicken: keep the move it had in mind
            if (wasStaggered) return;                                // it does what it meant to do, a turn late
            int next = Next(4);
            Intent = next == Intent ? (next + 1) % 4 : next;
        }
    }
}
