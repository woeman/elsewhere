using System.Collections.Generic;
using UnityEngine;

namespace Elsewhere
{
    /// <summary>
    /// The warlock's spaceship on the launch pad (Will, 18 Dec 2026: "that's the one we go off in").
    /// A stand-in built in code until the Rebethan (Bitslayer, on Meshy) arrives: a long hull, a glowing
    /// canopy, swept wings, two engine pods and landing legs. Walk up, press E (pad X) to board; it lifts
    /// straight up off the pad, then flies freely. Keep climbing and the sky turns to space (SpaceSky).
    /// Fly back over the pad and press E to land; Home (R / Y) puts it straight back on the pad.
    /// </summary>
    public class Spaceship : MonoBehaviour, IRide
    {
        static readonly List<Spaceship> all = new List<Spaceship>();
        enum Mode { Parked, Lifting, Flying, Landing }

        Vector3 padPos;
        float padYaw;
        Mode mode = Mode.Parked;
        float speed, yaw, pitch, roll, t;
        Vector3 landFrom;
        Transform flames;
        Light glow;

        public const float Cruise = 45f, Boost = 220f, Climb = 25f;
        public bool Parked => mode == Mode.Parked;
        public string Label => "in the spaceship";
        public float FollowDistance => 15f;
        public float FollowHeight => 2.2f;
        public Transform Seat => null;
        public void ReturnHome(WarlockController ctl) => ReturnToPad(ctl);

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        public static Spaceship Make(Transform parent, Vector3 padTop, float yawDeg)
        {
            var root = new GameObject("Spaceship (stand-in Rebethan)");
            root.transform.SetParent(parent, false);
            root.transform.position = padTop;
            root.transform.rotation = Quaternion.Euler(0, yawDeg, 0);
            root.layer = 2;
            var ship = root.AddComponent<Spaceship>();
            ship.padPos = padTop;
            ship.padYaw = yawDeg;

            const float lift = 1.9f; // hull centre above the pad, on its legs
            // Hull: a long lathe laid along +z (nose forward).
            var hull = new MeshBuilder();
            hull.Lathe(V(0, lift, -5.2f), Quaternion.Euler(90, 0, 0), Vector3.one, new[]
            {
                new Vector2(0.0f, 0f), new Vector2(0.9f, 0.2f), new Vector2(1.25f, 1.6f), new Vector2(1.3f, 4.5f),
                new Vector2(1.05f, 7.2f), new Vector2(0.55f, 9.2f), new Vector2(0.0f, 10.4f)
            }, 18);
            // Swept wings and a tail fin.
            foreach (float s in new[] { -1f, 1f })
            {
                hull.TriBoth(V(s * 1.1f, lift - 0.1f, 1.2f), V(s * 6.2f, lift - 0.5f, -3.6f), V(s * 1.1f, lift - 0.1f, -3.8f));
                hull.TriBoth(V(s * 6.2f, lift - 0.5f, -3.6f), V(s * 6.4f, lift + 0.4f, -4.4f), V(s * 5.8f, lift - 0.5f, -2.6f));
            }
            hull.TriBoth(V(0, lift + 1.1f, -1.6f), V(0, lift + 3.4f, -4.8f), V(0, lift + 1.0f, -4.6f));
            // Legs.
            foreach (var p in new[] { V(-1.6f, 0, 2.6f), V(1.6f, 0, 2.6f), V(-2.2f, 0, -3f), V(2.2f, 0, -3f) })
            {
                hull.Beam(p + V(0, 0.15f, 0), V(p.x * 0.5f, lift - 0.4f, p.z * 0.8f), 0.16f, 0.16f);
                hull.Cylinder(p, 0.45f, 0.15f, 8);
            }
            Part(root.transform, "Hull", hull, "trim", true);

            var pods = new MeshBuilder();
            foreach (float s in new[] { -1f, 1f })
                pods.Lathe(V(s * 2.4f, lift - 0.3f, -5.4f), Quaternion.Euler(90, 0, 0), Vector3.one, new[]
                {
                    new Vector2(0.5f, 0f), new Vector2(0.75f, 0.4f), new Vector2(0.7f, 4.2f), new Vector2(0.3f, 5f), new Vector2(0f, 5.2f)
                }, 12);
            Part(root.transform, "Engine pods", pods, "iron", true);

            var canopy = new MeshBuilder();
            canopy.Sphere(V(0, lift + 0.8f, 2.0f), new Vector3(0.85f, 0.6f, 1.9f), 14, 8);
            Part(root.transform, "Canopy", canopy, "window", false);

            var trimLine = new MeshBuilder();
            trimLine.Beam(V(-1.31f, lift, 3.5f), V(-1.31f, lift, -4.5f), 0.12f, 0.12f);
            trimLine.Beam(V(1.31f, lift, 3.5f), V(1.31f, lift, -4.5f), 0.12f, 0.12f);
            Part(root.transform, "Trim", trimLine, "arcane", false);

            // Engine flames, shown only in flight.
            var fl = new GameObject("Engine flames");
            fl.transform.SetParent(root.transform, false);
            fl.layer = 2;
            var flame = new MeshBuilder();
            foreach (float s in new[] { -1f, 1f })
                flame.Lathe(V(s * 2.4f, lift - 0.3f, -5.4f), Quaternion.Euler(-90, 0, 0), Vector3.one, new[]
                {
                    new Vector2(0f, 0f), new Vector2(0.55f, 0.1f), new Vector2(0.35f, 1.6f), new Vector2(0f, 3.4f)
                }, 10);
            Part(fl.transform, "Flame", flame, "arcane", false);
            ship.flames = fl.transform;
            fl.SetActive(false);
            ship.glow = Build.PointLight(root.transform, "Engine glow", root.transform.TransformPoint(V(0, lift, -7f)),
                new Color(0.4f, 0.9f, 1f), 14f, 0f, false);
            if (LoadRebethan(root.transform)) root.name = "Spaceship (Rebethan)";
            return ship;
        }

        /// <summary>How long the Rebethan is, nose to tail, in metres (the stand-in is about 13 m).</summary>
        const float RebethanLength = 14f;
        /// <summary>Turn the model if its nose points the wrong way once it is in the game (0, 90, 180 or -90).</summary>
        const float RebethanYaw = 0f;

        /// <summary>
        /// Swaps in Meshy's "Rustwave Courier" (the Rebethan, by Bitslayer, CC0) when the file is in the project at
        /// Assets/Elsewhere/Resources/Models/Rebethan/Rebethan.glb. glTFast imports it. The file is about 100 MB,
        /// over GitHub's limit, so it is kept out of git (.gitignore) and copied in by hand. Without it the
        /// stand-in stays. The stand-in's hull and pods stay as the ship's colliders, hidden under the model.
        /// </summary>
        static bool LoadRebethan(Transform root)
        {
            GameObject prefab = null;
            try { prefab = Resources.Load<GameObject>("Models/Rebethan/Rebethan"); } catch { }
            if (prefab == null) return false;
            var go = Object.Instantiate(prefab);
            go.name = "Rustwave Courier (Bitslayer, CC0)";
            var rends = go.GetComponentsInChildren<Renderer>();
            if (rends.Length == 0) { Object.Destroy(go); return false; }

            var holder = new GameObject("Model");
            holder.transform.SetParent(root, false);
            holder.layer = 2;
            holder.AddComponent<Passable>().why = "the Rebethan model; the hidden stand-in hull is its collider";
            go.transform.SetParent(holder.transform, false);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            foreach (var t in go.GetComponentsInChildren<Transform>()) t.gameObject.layer = 2;

            // Lay it nose-forward along the ship's +z, size it, and sit it on the pad.
            Bounds b = Measure(rends);
            if (b.size.y > Mathf.Max(b.size.x, b.size.z)) { go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f); b = Measure(rends); }
            Vector3 local = root.InverseTransformVector(b.size);
            if (Mathf.Abs(local.x) > Mathf.Abs(local.z)) go.transform.localRotation = Quaternion.Euler(0f, 90f, 0f) * go.transform.localRotation;
            go.transform.localRotation = Quaternion.Euler(0f, RebethanYaw, 0f) * go.transform.localRotation;
            b = Measure(rends);
            float longest = Mathf.Max(b.size.x, b.size.z);
            holder.transform.localScale = Vector3.one * (longest > 0.01f ? RebethanLength / longest : 1f);
            b = Measure(rends);
            holder.transform.position += new Vector3(root.position.x - b.center.x, root.position.y + 0.05f - b.min.y, root.position.z - b.center.z);

            foreach (var name in new[] { "Hull", "Engine pods", "Canopy", "Trim" })
            {
                var part = root.Find(name);
                if (part && part.GetComponent<Renderer>()) part.GetComponent<Renderer>().enabled = false;
            }
            return true;
        }

        static Bounds Measure(Renderer[] rends)
        {
            Bounds b = rends[0].bounds;
            foreach (var rd in rends) b.Encapsulate(rd.bounds);
            return b;
        }

        static void Part(Transform parent, string name, MeshBuilder mb, string mat, bool solid)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.layer = 2;
            var mesh = mb.ToMesh(name);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = Mats.Get(mat);
            if (solid) go.AddComponent<MeshCollider>().sharedMesh = mesh;
            else go.AddComponent<Passable>().why = "part of the spaceship";
        }

        void OnEnable() { all.Add(this); }
        void OnDisable() { all.Remove(this); }

        /// <summary>The nearest parked ship within r metres, if any.</summary>
        public static Spaceship Nearest(Vector3 p, float r)
        {
            Spaceship best = null; float bd = r * r;
            foreach (var s in all)
            {
                if (!s.Parked) continue;
                Vector3 d = s.transform.position - p; d.y *= 0.3f;
                if (d.sqrMagnitude < bd) { bd = d.sqrMagnitude; best = s; }
            }
            return best;
        }

        public void Launch()
        {
            mode = Mode.Lifting; t = 0f; speed = 0f;
            yaw = transform.eulerAngles.y; pitch = 0f; roll = 0f;
            if (flames) flames.gameObject.SetActive(true);
        }

        /// <summary>Called every frame while the warlock is aboard.</summary>
        public void Drive(float camYaw, float camPitch, WarlockController ctl)
        {
            float dt = Time.deltaTime;
            t += dt;
            if (glow) glow.intensity = mode == Mode.Parked ? 0f : 2.5f + Mathf.Sin(Time.time * 30f) * 0.4f;
            if (flames) flames.localScale = new Vector3(1, 1, 0.8f + speed / Boost * 1.6f + Mathf.Sin(Time.time * 40f) * 0.08f);

            switch (mode)
            {
                case Mode.Lifting:
                {
                    // Straight up off the pad, about 14 m, then hand over the controls.
                    float k = Mathf.SmoothStep(0f, 1f, t / 2.5f);
                    transform.position = padPos + Vector3.up * 14f * k;
                    transform.rotation = Quaternion.Euler(-4f * k, yaw, Mathf.Sin(t * 3f) * 1.5f);
                    PlaceHud.Prompt = "Lifting off...";
                    if (t >= 2.5f) { mode = Mode.Flying; t = 0f; }
                    return;
                }
                case Mode.Landing:
                {
                    float k = Mathf.SmoothStep(0f, 1f, t / 4f);
                    transform.position = Vector3.Lerp(landFrom, padPos, k);
                    float y = Mathf.LerpAngle(yaw, padYaw, k);
                    transform.rotation = Quaternion.Euler(0, y, 0);
                    speed = Mathf.Lerp(speed, 0f, k);
                    PlaceHud.Prompt = "Landing...";
                    if (t >= 4f) Park(ctl);
                    return;
                }
                case Mode.Flying:
                    Fly(camYaw, camPitch, dt);
                    Vector3 flat = transform.position - padPos; flat.y = 0f;
                    bool overPad = flat.magnitude < 25f && transform.position.y < padPos.y + 40f;
                    if (overPad)
                    {
                        PlaceHud.Prompt = "E / X: land on the pad";
                        if (WarlockInput.Interact) { mode = Mode.Landing; t = 0f; landFrom = transform.position; yaw = transform.eulerAngles.y; }
                    }
                    else PlaceHud.Prompt = transform.position.y > 600f ? "Space. Fly back down to the launch pad to land (Home snaps back)" :
                        "Fly back to the launch pad to land";
                    return;
            }
        }

        void Fly(float camYaw, float camPitch, float dt)
        {
            Vector2 m = WarlockInput.Move;
            float target = m.y * (WarlockInput.Run ? Boost : Cruise);
            if (m.y < 0f) target = m.y * Cruise * 0.4f; // gentle reverse
            speed = Mathf.MoveTowards(speed, target, (WarlockInput.Run ? 90f : 40f) * dt);
            // Steer where the camera looks.
            yaw = Mathf.MoveTowardsAngle(yaw, camYaw, 120f * dt);
            pitch = Mathf.MoveTowards(pitch, Mathf.Clamp(camPitch - 12f, -60f, 60f), 90f * dt);
            roll = Mathf.Lerp(roll, -m.x * 30f + Mathf.DeltaAngle(yaw, camYaw) * -0.4f, dt * 3f);
            var rot = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 move = rot * Vector3.forward * speed + rot * Vector3.right * m.x * Cruise * 0.6f;
            if (WarlockInput.JumpHeld) move.y += Climb;
            if (WarlockInput.DownHeld) move.y -= Climb;
            Vector3 p = transform.position + move * dt;
            // Never into the ground or the sea.
            float floor = Mathf.Max(HavenIsle.HeightUnity(p.x, p.z), 0f) + 2.5f;
            if (p.y < floor) p.y = floor;
            if (p.y > 9000f) p.y = 9000f;
            transform.position = p;
            transform.rotation = rot * Quaternion.Euler(0, 0, roll);
        }

        void Park(WarlockController ctl)
        {
            mode = Mode.Parked;
            transform.position = padPos;
            transform.rotation = Quaternion.Euler(0, padYaw, 0);
            speed = 0f;
            if (flames) flames.gameObject.SetActive(false);
            if (glow) glow.intensity = 0f;
            if (ctl) ctl.Alight(padPos + transform.right * 4.5f + Vector3.up * 0.2f);
        }

        /// <summary>Home while flying: straight back on the pad, warlock beside it.</summary>
        public void ReturnToPad(WarlockController ctl) => Park(ctl);
    }
}
