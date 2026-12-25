using System;
using UnityEngine;

namespace Elsewhere.Living
{
    /// <summary>
    /// The patch of ground a group lives on, as flat x and z with y up. On a round world (the Orrery's planets, the Veil)
    /// it is a flat map pressed onto the ball round Turn's up direction, good to about half a radius out.
    /// </summary>
    public class LivingPlace
    {
        /// <summary>The ball's centre and radius; null for flat worlds.</summary>
        public Func<Vector3> Centre; public Func<float> Radius;
        public Quaternion Turn = Quaternion.identity;
        public bool Round => Centre != null;

        public LivingPlace Copy() => (LivingPlace)MemberwiseClone();

        public Vector3 ToWorld(Vector3 p)
        {
            if (!Round) return p;
            float r = Radius();
            return Centre() + Turn * (new Vector3(p.x, r, p.z).normalized * (r + p.y));
        }

        /// <summary>False when the point is too far round the ball for this map.</summary>
        public bool ToLocal(Vector3 w, out Vector3 p)
        {
            p = w;
            if (!Round) return true;
            float r = Radius();
            Vector3 q = Quaternion.Inverse(Turn) * (w - Centre());
            float m = q.magnitude;
            if (q.y < m * .5f) { p = Vector3.zero; return false; }
            p = new Vector3(q.x / q.y * r, m - r, q.z / q.y * r);
            return true;
        }

        /// <summary>The direction (a unit vector from the centre) under a map point.</summary>
        public Vector3 Under(float x, float z) => Turn * new Vector3(x, Radius(), z).normalized;
        public Vector3 Up(Vector3 world) => Round ? (world - Centre()).normalized : Vector3.up;
        public Vector3 Way(Vector3 local, Vector3 d) => Round ? ToWorld(local + d * .1f) - ToWorld(local) : d;

        /// <summary>Move the middle of the map to be under a world point.</summary>
        public void CentreOn(Vector3 w) { if (Round) Turn = Quaternion.FromToRotation(Turn * Vector3.up, (w - Centre()).normalized) * Turn; }
    }
}
