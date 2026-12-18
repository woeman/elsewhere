using System.Collections.Generic;
using UnityEngine;

namespace Elsewhere.Realms.GardenOfSleepingGods
{
    /// <summary>
    /// Lightweight mobile-friendly ambient life: circling velvet moths, turning shrine astrolabes,
    /// swinging Vesperhaven censers, and gently breathing accent lights.
    /// </summary>
    public class GardenAmbientMotion : MonoBehaviour
    {
        [System.Serializable]
        public struct MothOrbiter
        {
            public Transform root;
            public Transform leftWing;
            public Transform rightWing;
            public Vector3 center;
            public float radius;
            public float speed;
            public float phase;
            public float bobAmp;
        }

        [System.Serializable]
        public struct ShrineSpinner
        {
            public Transform outerRing;
            public Transform innerRing;
            public Transform core;
            public float speed;
        }

        [System.Serializable]
        public struct SwingingCenser
        {
            public Transform pivot;
            public float maxAngle;
            public float speed;
            public float phase;
        }

        public List<MothOrbiter> moths = new List<MothOrbiter>();
        public List<ShrineSpinner> shrines = new List<ShrineSpinner>();
        public List<SwingingCenser> censers = new List<SwingingCenser>();
        public List<Light> pulsingLights = new List<Light>();

        float[] baseIntensities;

        void Start()
        {
            baseIntensities = new float[pulsingLights.Count];
            for (int i = 0; i < pulsingLights.Count; i++)
                baseIntensities[i] = pulsingLights[i] != null ? pulsingLights[i].intensity : 1f;
        }

        void Update()
        {
            float t = Time.time;
            float dt = Time.deltaTime;

            for (int i = 0; i < moths.Count; i++)
            {
                var m = moths[i];
                if (m.root == null) continue;
                float a = m.phase + t * m.speed;
                float aNext = a + (m.speed >= 0f ? 0.08f : -0.08f);
                Vector3 pos = m.center + new Vector3(
                    Mathf.Cos(a) * m.radius,
                    Mathf.Sin(t * 0.7f + m.phase) * m.bobAmp,
                    Mathf.Sin(a) * m.radius);
                Vector3 nextPos = m.center + new Vector3(
                    Mathf.Cos(aNext) * m.radius,
                    Mathf.Sin((t + 0.08f) * 0.7f + m.phase) * m.bobAmp,
                    Mathf.Sin(aNext) * m.radius);
                m.root.position = pos;
                Vector3 dir = nextPos - pos;
                if (dir.sqrMagnitude > 1e-5f) m.root.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);

                float flap = Mathf.Sin(t * 5.2f + m.phase) * 34f;
                if (m.leftWing != null) m.leftWing.localRotation = Quaternion.Euler(0f, 0f, flap);
                if (m.rightWing != null) m.rightWing.localRotation = Quaternion.Euler(0f, 0f, -flap);
            }

            for (int i = 0; i < shrines.Count; i++)
            {
                var s = shrines[i];
                if (s.outerRing != null) s.outerRing.Rotate(Vector3.up, s.speed * dt, Space.Self);
                if (s.innerRing != null) s.innerRing.Rotate(new Vector3(0.7f, 0.5f, 0.2f), -s.speed * 1.45f * dt, Space.Self);
                if (s.core != null)
                {
                    var p = s.core.localPosition;
                    p.y = Mathf.Sin(t * 1.5f + i * 2.1f) * 0.22f;
                    s.core.localPosition = p;
                }
            }

            for (int i = 0; i < censers.Count; i++)
            {
                var c = censers[i];
                if (c.pivot == null) continue;
                float ang = Mathf.Sin(t * c.speed + c.phase) * c.maxAngle;
                c.pivot.localRotation = Quaternion.Euler(ang * 0.45f, 0f, ang);
            }

            if (baseIntensities != null)
            {
                for (int i = 0; i < pulsingLights.Count && i < baseIntensities.Length; i++)
                {
                    var l = pulsingLights[i];
                    if (l == null) continue;
                    float wave = 0.88f + 0.12f * Mathf.Sin(t * 1.15f + i * 1.7f);
                    l.intensity = baseIntensities[i] * wave;
                }
            }
        }
    }
}
