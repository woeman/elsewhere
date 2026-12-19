using UnityEngine;

namespace Elsewhere
{
    /// <summary>
    /// The seven Wander cards as they stand today. Each world's own thread replaces its card by calling
    /// Wander.Register with the same id from its own code (see docs/wander/HOW-TO-REGISTER.md);
    /// a registration there wins over these because these run first (SubsystemRegistration, the earliest
    /// load step), so register yours at BeforeSceneLoad.
    /// Two cards already work on Haven Isle: the Wend puts you aboard the longship, and space flight
    /// puts you in the Rebethan ship lifting off the launch pad.
    /// Names marked "working name" are stand-ins until Will picks.
    /// </summary>
    public static class WanderWorlds
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Defaults()
        {
            Wander.Register(new WanderWorld
            {
                Id = "wend", Activity = "a rove on the Wend",
                Blurb = "Sail the longship, surf the swell, portal to another sea.",
                Scene = Wander.IslandScene, Card = "Wander/Cards/wend",
                TintTop = new Color(0.35f, 0.55f, 0.7f), TintBottom = new Color(0.04f, 0.16f, 0.24f),
                Arrive = BoardLongship,
            });
            Wander.Register(new WanderWorld
            {
                Id = "pale", Activity = "a drop on the Pale",
                Blurb = "Fall from the saucer, ski the white slope to the bottom of the world.",
                Card = "Wander/Cards/pale",
                TintTop = new Color(0.85f, 0.88f, 0.95f), TintBottom = new Color(0.35f, 0.4f, 0.55f),
            });
            Wander.Register(new WanderWorld
            {
                Id = "skate", Activity = "a sesh on the Orrery",
                Blurb = "Skate parks on planets orbiting a black hole. (Working name.)",
                Card = "Wander/Cards/skate",
                TintTop = new Color(0.35f, 0.12f, 0.5f), TintBottom = new Color(0.02f, 0.02f, 0.06f),
            });
            Wander.Register(new WanderWorld
            {
                Id = "car", Activity = "a spin on the Long Road",
                Blurb = "Drive. (Working name.)",
                Card = "Wander/Cards/car",
                TintTop = new Color(0.95f, 0.55f, 0.3f), TintBottom = new Color(0.2f, 0.12f, 0.1f),
            });
            Wander.Register(new WanderWorld
            {
                Id = "horse", Activity = "a charge on the Field",
                Blurb = "Battle on horseback. (Working name.)",
                Card = "Wander/Cards/horse",
                TintTop = new Color(0.7f, 0.45f, 0.35f), TintBottom = new Color(0.18f, 0.2f, 0.1f),
            });
            Wander.Register(new WanderWorld
            {
                Id = "dragon", Activity = "a soar on the Cloudreach",
                Blurb = "Fly a dragon through the clouds. (Working name.)",
                Card = "Wander/Cards/dragon",
                TintTop = new Color(0.55f, 0.75f, 0.95f), TintBottom = new Color(0.75f, 0.8f, 0.88f),
            });
            Wander.Register(new WanderWorld
            {
                Id = "space", Activity = "a voyage on the Dark",
                Blurb = "Lift off in the Rebethan ship and roam the stars. (Working name.)",
                Scene = Wander.IslandScene, Card = "Wander/Cards/space",
                TintTop = new Color(0.08f, 0.06f, 0.2f), TintBottom = new Color(0.01f, 0.01f, 0.03f),
                Arrive = BoardSpaceship,
            });
        }

        static WarlockController Warlock() => Object.FindFirstObjectByType<WarlockController>();

        /// <summary>Space flight: the warlock is already in his seat as the ship lifts off the pad.</summary>
        static void BoardSpaceship()
        {
            var body = Warlock();
            if (body == null) return;
            var ship = Spaceship.Nearest(body.transform.position, 100000f);
            if (ship != null && body.Riding == null) body.Board(ship);
        }

        /// <summary>The Wend: aboard the longship, pushing off from the jetty.</summary>
        static void BoardLongship()
        {
            var body = Warlock();
            if (body == null) return;
            var boat = Longship.Nearest(body.transform.position, 100000f);
            if (boat != null && body.Riding == null) body.Board(boat);
        }
    }
}
