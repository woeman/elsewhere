using System.Collections.Generic;
using UnityEngine;

namespace Elsewhere
{
    /// <summary>
    /// Glowing fairy sprites that live among the island's trees, ferns and mushroom rings.
    /// Cheap on purpose: one tiny shared mesh, a handful of glowing materials, no lights of their own,
    /// and only the ones near the camera are moved each frame.
    /// They drift round their plant until the warlock comes near: run at them and they scatter upwards,
    /// stand still and the curious ones come and circle his head, then drift home when he leaves.
    /// They are passable (light, not things), so they carry no colliders.
    /// </summary>
    public class Fairies : MonoBehaviour
    {
        static readonly string[] Colours = { "fairygold", "fairyteal", "fairyrose", "fairylime" };

        struct Sprite
        {
            public Transform t;
            public Renderer r;
            public Vector3 home, pos, vel;
            public float phase, orbit, lift, excite, baseSize;
            public bool curious;
        }

        Sprite[] sprites;
        Vector3 lastPlayer;
        float playerSpeed;

        public static void Make(Transform parent)
        {
            var root = Build.Group(parent, "Fairies");
            root.gameObject.AddComponent<Passable>().why = "fairy sprites are light, not solid";
            var mb = new MeshBuilder();
            mb.Sphere(Vector3.zero, 1f, 6, 4);
            var mesh = mb.ToMesh("Fairy");
            var mats = new Material[Colours.Length];
            for (int i = 0; i < mats.Length; i++) mats[i] = Mats.Get(Colours[i]);

            var rnd = new System.Random(77);
            float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            var list = new List<Sprite>();
            foreach (var (at, size, fae) in Flora.Anchors)
            {
                int n = fae ? rnd.Next(6, 10) : rnd.Next(1, 4);
                for (int i = 0; i < n && list.Count < 420; i++)
                {
                    var go = new GameObject("Fairy");
                    go.layer = 2;
                    go.transform.SetParent(root, false);
                    go.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var r = go.AddComponent<MeshRenderer>();
                    r.sharedMaterial = mats[rnd.Next(mats.Length)];
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    r.receiveShadows = false;
                    float a = R(0f, 6.28f), d = R(0.6f, 1.6f + size * 0.3f);
                    var home = at + new Vector3(Mathf.Cos(a) * d, R(0.4f, Mathf.Max(1.2f, size * 0.7f)), Mathf.Sin(a) * d);
                    float sz = R(0.045f, 0.075f);
                    go.transform.position = home;
                    go.transform.localScale = Vector3.one * sz;
                    list.Add(new Sprite
                    {
                        t = go.transform, r = r, home = home, pos = home, phase = R(0f, 100f),
                        orbit = R(0.4f, 1.1f), lift = R(0.2f, 0.6f), baseSize = sz, curious = rnd.NextDouble() < 0.3
                    });
                }
            }
            var f = root.gameObject.AddComponent<Fairies>();
            f.sprites = list.ToArray();
        }

        void Update()
        {
            if (sprites == null) return;
            float dt = Mathf.Min(Time.deltaTime, 0.05f), time = Time.time;
            var cam = Camera.main;
            Vector3 camPos = cam ? cam.transform.position : Vector3.zero;
            var w = WarlockController.Current;
            bool hasPlayer = w != null;
            Vector3 player = hasPlayer ? w.transform.position + Vector3.up * 1.4f : new Vector3(0, -9999, 0);
            if (hasPlayer && dt > 0f)
            {
                float sp = (player - lastPlayer).magnitude / dt;
                playerSpeed = Mathf.Lerp(playerSpeed, sp > 60f ? 0f : sp, 6f * dt);
                lastPlayer = player;
            }
            bool running = playerSpeed > 7f;
            int circling = 0;

            for (int i = 0; i < sprites.Length; i++)
            {
                ref var s = ref sprites[i];
                float toCam = (s.pos - camPos).sqrMagnitude;
                bool near = toCam < 75f * 75f;
                // Hide a sprite that drifts right up against the lens: at that range a glowing
                // low-poly sphere fills the screen as a huge flat polygon and bloom smears it.
                bool show = near && toCam > 1.6f * 1.6f;
                if (s.r.enabled != show) s.r.enabled = show;
                if (!near) continue;

                float ph = s.phase + time;
                var wander = s.home + new Vector3(Mathf.Sin(ph * s.orbit) * 0.9f, Mathf.Sin(ph * 1.7f) * s.lift, Mathf.Cos(ph * s.orbit * 0.8f) * 0.9f);
                var target = wander;
                var fromPlayer = s.pos - player;
                float dp = fromPlayer.magnitude;

                if (dp < 7f && running)
                {
                    // Startled: dart away and up.
                    target = s.pos + fromPlayer.normalized * 4f + Vector3.up * 2.5f;
                    s.excite = Mathf.Min(1f, s.excite + 3f * dt);
                }
                else if (dp < 6f && s.curious && circling < 24)
                {
                    // Curious: circle the warlock's head.
                    circling++;
                    float a = ph * 1.6f + i;
                    target = player + new Vector3(Mathf.Cos(a) * 1.1f, 0.4f + Mathf.Sin(ph * 2.3f) * 0.35f, Mathf.Sin(a) * 1.1f);
                    s.excite = Mathf.Min(1f, s.excite + dt);
                }
                else s.excite = Mathf.Max(0f, s.excite - 0.5f * dt);

                float pull = running && dp < 7f ? 9f : 2.2f;
                s.vel += (target - s.pos) * pull * dt;
                s.vel *= 1f - Mathf.Min(1f, 2.5f * dt);
                s.pos += s.vel * dt;
                // Keep them off the ground.
                float ground = HavenIsle.HeightUnity(s.pos.x, s.pos.z) + 0.15f;
                if (s.pos.y < ground) { s.pos.y = ground; s.vel.y = Mathf.Abs(s.vel.y); }

                float twinkle = 0.75f + 0.25f * Mathf.Sin(ph * 9f);
                s.t.position = s.pos;
                s.t.localScale = Vector3.one * s.baseSize * twinkle * (1f + s.excite * 0.8f);
            }
        }
    }
}
