using UnityEngine;

namespace Elsewhere
{
    /// <summary>Something the warlock can climb into and drive: the spaceship, the longship.</summary>
    public interface IRide
    {
        Transform transform { get; }
        /// <summary>Shown after the place name, e.g. "in the spaceship".</summary>
        string Label { get; }
        float FollowDistance { get; }
        float FollowHeight { get; }
        /// <summary>Where the warlock stands while aboard, or null to hide him inside.</summary>
        Transform Seat { get; }
        void Launch();
        void Drive(float camYaw, float camPitch, WarlockController ctl);
        /// <summary>Home (H / Start): straight back to the pad or the jetty, warlock beside it.</summary>
        void ReturnHome(WarlockController ctl);
    }
}
