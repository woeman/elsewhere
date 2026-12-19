using System.Collections.Generic;

namespace Elsewhere.Fray
{
    /// <summary>Every word the player reads in the Fray (preview/fray-ride/words.js). Names are proposals.</summary>
    public static class FrayWords
    {
        public const string Activity = "a ride on the Fray";
        public static readonly string[] Rotations = { "a ride on the Fray", "a foray on the Marches", "a charge on the Fells" };
        public const string World = "the Fray";
        public const string Tagline = "Somewhere, always, two hosts are meeting. Ride among them, or ride on.";
        public const string Portal = "the Hoofstone";
        public const string Horse = "Brannoch";

        public class Field { public string place, battle, blurb, opening; public string[] hosts; }
        public static readonly Dictionary<string, Field> Fields = new Dictionary<string, Field>
        {
            { "ford", new Field { place = "Glen of Corrach Bàn", battle = "The Clash at the Ford", blurb = "Highland glen, heather and a cold loch. Two hosts meet in the river.",
                hosts = new[] { "the Thistle Host", "the Ironwold Legion" }, opening = "Pipes in the glen. The lines have met at the ford." } },
            { "longbow", new Field { place = "Hollowmere Wood", battle = "The Mud and the Longbows", blurb = "A ploughed field between two autumn woods. Bowmen behind stakes; knights in the mud.",
                hosts = new[] { "the Greenmantle Bowmen", "the Gilded Chivalry" }, opening = "The Gilded Chivalry wade into the mud. The bowmen draw." } },
            { "steppe", new Field { place = "the Sea of Grass at Khorvan", battle = "The Ring of Wagons", blurb = "Endless steppe at golden hour. Wind riders circle a wagon fort.",
                hosts = new[] { "the Wind Riders", "the Brass Concord" }, opening = "Hoofbeats like rolling thunder. The riders circle the wagons." } },
            { "pass", new Field { place = "Skarnhold Pass", battle = "The Night of Ladders", blurb = "A wall across a mountain pass at dusk. A torchlit horde against the wardens.",
                hosts = new[] { "the Wardens of the Pass", "the Ashen Throng" }, opening = "Ten thousand torches in the pass. The ladders go up." } },
        };

        public const string HomePlace = "Haven Isle · the Hoofstone by the jetty";
        public const string HomeBlurb = "Ride back through the Hoofstone to Haven Isle.";

        public static readonly (string id, string name, string blurb)[] Spells =
        {
            ("fireball", "Fireball", "A bolt of fire that bursts among a rank."),
            ("thunder", "Thunderstroke", "Call lightning down where you look."),
            ("gale", "Gale", "A wall of wind that throws a line back."),
            ("hearten", "Hearten", "Bless the nearest host: they fight on, unafraid."),
        };

        public static readonly string[] Paces = { "Standing", "Walk", "Trot", "Canter", "Gallop", "Flat out" };

        public static string DrawEye(string host) => "You have drawn the eye of " + host + ". Their archers turn.";
        public static string HeartenLine(string host) => host + " take heart.";
        public static string Rout(string host) => host + " break and run!";
        public static string Reinforce(string host) => "Fresh ranks join " + host + ".";
        public static string Victory(string host) => host + " hold the field.";
        public const string Renew = "The horns sound again. Fresh hosts take the field.";
        public const string PortalHint = "Ride into the Hoofstone to choose another battle.";
        public const string Photo = "Photo mode: right stick / I J K L to look, left stick / W A S D to drift, View or P to leave.";

        public static readonly (string k, string v)[] HelpPad =
        {
            ("Left stick", "Ride (where the camera looks)"), ("RT", "Gallop · tap twice to go flat out"), ("LT", "Rein in"), ("A", "Jump"),
            ("Right stick", "Camera"), ("X", "Fireball"), ("Y", "Thunderstroke"), ("B", "Gale"), ("LB", "Hearten"),
            ("RB", "Hold to aim further"), ("View", "Photo mode"), ("Start (tap)", "Battles, music, settings"), ("Hold Start", "Back to the Wander cards"),
        };
        public static readonly (string k, string v)[] HelpKeys =
        {
            ("W A S D", "Ride (where the camera looks)"), ("Shift", "Gallop · tap twice to go flat out"), ("C", "Rein in"), ("Space", "Jump"),
            ("I J K L", "Camera"), ("Q", "Fireball"), ("E", "Thunderstroke"), ("R", "Gale"), ("F", "Hearten"),
            ("Hold O", "Aim further"), ("P", "Photo mode"), ("Enter / Esc", "Battles, music, settings"), ("N", "Brannoch neighs"), ("M", "Back to the Wander cards"),
        };

        public static string Cap(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpper(s[0]) + s.Substring(1);
    }
}
