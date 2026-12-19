using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Elsewhere
{
    public enum WarlockKind { Commuter, Committee }

    /// <summary>What the warlock's body is doing this frame; WarlockController fills it in.</summary>
    public struct WarlockMotion
    {
        public Vector3 velocity;          // world, as actually moved
        public bool grounded, gliding, flying, swimming, riding, firstPerson;
        public int jumpsUsed;
        public bool airJumped;            // an air jump happened this frame
        public float landedSpeed;         // > 0 on the frame he lands: how fast he was falling
    }

    /// <summary>
    /// One of ChatGPT's rigged warlocks (The Commuter, The Committee) as glTFast imported it, played
    /// from its four clips (Idle, Walk, Run, Cast; 24 fps; root stationary) with:
    /// - idle, walk and run blended by the actual ground speed, the walk and run kept in step, and
    ///   playback rate and stride stretched together so the feet plant instead of sliding,
    /// - a masked upper-body layer for Cast, so he can cast while running, retimed to release the
    ///   gameplay spell at frame 34 of 72 (about half a second after the button),
    /// - airborne poses made from the Run clip (no clips exist for jump, fall, glide or flight), flips
    ///   on the third to fifth jumps, a squash on hard landings, leans into turns,
    /// - The Commuter: his detached feet stride on their own (Foot.L/R sit under Root, not the hips),
    ///   the light tethers (Current.L/R) are re-aimed at the hip gateways every frame, and his upper
    ///   body is steadied so he reads calmly at any speed,
    /// - The Committee: three gnomes in one robe wobble and counterbalance on springs and get crosser
    ///   the longer they're made to run.
    /// Works whether glTFast made legacy clips (Animation component) or Mecanim clips (Animator).
    /// </summary>
    public class GltfWarlock : MonoBehaviour
    {
        public WarlockKind Kind;
        public Transform Pivot;          // the model swings round this for flips and leans
        public WarlockWings Wings;

        // Clip facts from the Readme (24 fps, durations 1.167 / 0.667 / 3.0 / 3.0 s).
        public const float CastReleaseFrame = 34f, CastFrames = 72f, Fps = 24f;

        Transform model, animRoot;
        AnimationClip idle, walk, run, cast;

        // Legacy backend.
        Animation legacy;
        AnimationState sIdle, sWalk, sRun, sAir, sCast;
        // Playables backend.
        PlayableGraph graph;
        AnimationMixerPlayable loco;
        AnimationLayerMixerPlayable layers;
        AnimationClipPlayable pIdle, pWalk, pRun, pAir, pCast;
        bool usePlayables, ready;

        // Bones.
        Transform hips, spine, treasurer, chest, footL, footR, curL, curR, gateL, gateR, thighL, thighR, kneeL, kneeR;
        Transform topHead, midHead, botHead;
        readonly List<Transform> brows = new List<Transform>();
        Vector3 footRestL, footRestR, curRestL, curRestR, hipsRest;
        Quaternion thighRestL, thighRestR, kneeRestL, kneeRestR;
        readonly List<Transform> fxBones = new List<Transform>();
        readonly List<Renderer> fxRenderers = new List<Renderer>();

        // Locomotion tuning per character: natural speed of each clip at 1x (m/s, measured from the
        // feet in stance), the most the stride may stretch, and the fastest the clip may play.
        float walkBase, runBase, walkToRunFrom, walkToRunTo, strideMax, rateMax;

        // State.
        float phase, idleT, runW, idleW, airW, stride = 1f, castT = -1f, castW;
        bool released;
        System.Action<GltfWarlock> onRelease;
        float spinT = -1f, flipT = -1f, squash, squashVel, lean, leanVel, roll, pitch;
        float lastYaw, frustration, jerkT, jerkClock;
        Vector3 lastVel, wobble, wobbleVel, localAccel;
        float stepClock;
        WarlockMotion m;

        /// <summary>The spell pieces (koi and water, or the stellar lance) baked from the Cast clip at full size.</summary>
        public SpellModel SpellPieces { get; private set; }
        public bool Casting => castT >= 0f;
        public bool Ready => ready;
        public float CastProgress => castT < 0 ? 0f : castT / (CastFrames / Fps);

        // ------------------------------------------------------------------ loading

        /// <summary>Loads the model from Resources and builds the character under <paramref name="parent"/>.
        /// Returns null (and logs why) if the model isn't in the project.</summary>
        public static GltfWarlock Load(Transform parent, string resourcePath, WarlockKind kind, string name)
        {
            GameObject prefab = null;
            try { prefab = Resources.Load<GameObject>(resourcePath); } catch { }
            if (!prefab) { Debug.LogWarning("Elsewhere: no model at Resources/" + resourcePath + "; " + name + " can't be shown."); return null; }

            var holder = new GameObject(name);
            holder.transform.SetParent(parent, false);
            holder.AddComponent<Passable>().why = "the warlock's look (the CharacterController is the body)";
            var pivot = new GameObject("Pivot").transform;
            pivot.SetParent(holder.transform, false);
            pivot.localPosition = new Vector3(0f, 0.9f, 0f);

            var inst = Instantiate(prefab, pivot);
            inst.name = name + " model";
            inst.transform.localPosition = new Vector3(0f, -0.9f, 0f);
            inst.transform.localRotation = Quaternion.identity;
            foreach (var t in inst.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 2;
            foreach (var r in inst.GetComponentsInChildren<SkinnedMeshRenderer>(true)) r.updateWhenOffscreen = false;

            var w = holder.AddComponent<GltfWarlock>();
            w.Kind = kind;
            w.Pivot = pivot;
            w.model = inst.transform;
            var clips = new List<AnimationClip>();
            try { clips.AddRange(Resources.LoadAll<AnimationClip>(resourcePath)); } catch { }
            if (!w.Setup(clips)) { Debug.LogWarning("Elsewhere: " + name + " loaded but its clips didn't (found " + clips.Count + ")."); }
            return w;
        }

        bool Setup(List<AnimationClip> clips)
        {
            foreach (var c in clips)
            {
                string n = c.name.ToLowerInvariant();
                if (n.EndsWith("idle")) idle = c;
                else if (n.EndsWith("walk")) walk = c;
                else if (n.EndsWith("run")) run = c;
                else if (n.EndsWith("cast")) cast = c;
            }
            legacy = model.GetComponentInChildren<Animation>(true);
            var animator = model.GetComponentInChildren<Animator>(true);
            if (legacy && legacy.GetClipCount() > 0 && !idle)
                foreach (AnimationState s in legacy) { if (s.clip) clips.Add(s.clip); }
            foreach (var c in clips)
            {
                string n = c.name.ToLowerInvariant();
                if (!idle && n.EndsWith("idle")) idle = c;
                if (!walk && n.EndsWith("walk")) walk = c;
                if (!run && n.EndsWith("run")) run = c;
                if (!cast && n.EndsWith("cast")) cast = c;
            }
            animRoot = legacy ? legacy.transform : animator ? animator.transform : model;
            FindBones();
            Tune();
            BakeSpell();
            if (!idle || !walk || !run || !cast) return false;

            usePlayables = !idle.legacy;
            if (usePlayables) SetupPlayables(animator);
            else SetupLegacy();
            ready = true;
            return true;
        }

        Transform Bone(string n)
        {
            foreach (var t in model.GetComponentsInChildren<Transform>(true)) if (t.name == n) return t;
            return null;
        }

        void FindBones()
        {
            hips = Bone("Hips"); spine = Bone("Spine"); chest = Bone("Chest"); treasurer = Bone("Treasurer");
            footL = Bone("Foot.L"); footR = Bone("Foot.R");
            curL = Bone("Current.L"); curR = Bone("Current.R");
            gateL = Bone("Gateway.L"); gateR = Bone("Gateway.R");
            thighL = Bone("Thigh.L"); thighR = Bone("Thigh.R"); kneeL = Bone("Knee.L"); kneeR = Bone("Knee.R");
            topHead = Bone("top.Head"); midHead = Bone("middle.Head"); botHead = Bone("bottom.Head");
            foreach (var t in model.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.StartsWith("FX_")) fxBones.Add(t);
                if (t.name.EndsWith(".brow.L") || t.name.EndsWith(".brow.R")) brows.Add(t);
            }
            foreach (var r in model.GetComponentsInChildren<Renderer>(true))
                if (r.name.Contains("FX_")) fxRenderers.Add(r);
            // Rest values for the procedural layers come from the Idle pose (the stance the clips share).
            if (idle) idle.SampleAnimation(animRoot.gameObject, 0f);
            if (footL) footRestL = footL.localPosition;
            if (footR) footRestR = footR.localPosition;
            if (curL) curRestL = curL.localPosition;
            if (curR) curRestR = curR.localPosition;
            if (hips) hipsRest = hips.localPosition;
            if (thighL) { thighRestL = thighL.localRotation; thighRestR = thighR.localRotation; }
            if (kneeL) { kneeRestL = kneeL.localRotation; kneeRestR = kneeR.localRotation; }
        }

        void Tune()
        {
            // Measured from the GLB clips (world foot speed while planted): see unity/README.md.
            if (Kind == WarlockKind.Commuter)
            {
                walkBase = 0.85f; runBase = 2.96f; walkToRunFrom = 2.6f; walkToRunTo = 6.0f;
                strideMax = 2.6f; rateMax = 2.4f;
            }
            else
            {
                walkBase = 0.44f; runBase = 1.76f; walkToRunFrom = 1.6f; walkToRunTo = 5.0f;
                strideMax = 1.7f; rateMax = 3.6f;
            }
        }

        /// <summary>Upper-body transforms for the Cast layer: everything from the hips up (The Commuter)
        /// or the spine up (The Committee), plus the teacup or planet and the spell bones.</summary>
        List<Transform> UpperBody()
        {
            var list = new List<Transform>();
            var top = Kind == WarlockKind.Commuter ? hips : spine;
            if (top) list.AddRange(top.GetComponentsInChildren<Transform>(true));
            foreach (var n in new[] { "Tea", "Planet" }) { var t = Bone(n); if (t) list.Add(t); }
            list.AddRange(fxBones);
            return list;
        }

        void SetupLegacy()
        {
            if (!legacy) legacy = animRoot.gameObject.AddComponent<Animation>();
            legacy.playAutomatically = false;
            legacy.animatePhysics = false;
            legacy.cullingType = AnimationCullingType.AlwaysAnimate;
            AnimationState Add(AnimationClip c, string n, int layer)
            {
                if (legacy[n] == null) legacy.AddClip(c, n);
                var s = legacy[n];
                s.layer = layer; s.wrapMode = WrapMode.Loop; s.speed = 0f; s.weight = 0f; s.enabled = true;
                return s;
            }
            sIdle = Add(idle, "EW Idle", 0); sWalk = Add(walk, "EW Walk", 0); sRun = Add(run, "EW Run", 0); sAir = Add(run, "EW Air", 0);
            sCast = Add(cast, "EW Cast", 1);
            sCast.wrapMode = WrapMode.ClampForever;
            foreach (var t in UpperBody()) sCast.AddMixingTransform(t, false);
            sIdle.weight = 1f;
        }

        void SetupPlayables(Animator animator)
        {
            if (!animator) animator = animRoot.gameObject.AddComponent<Animator>();
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.runtimeAnimatorController = null;
            graph = PlayableGraph.Create(name + " animation");
            graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            var output = AnimationPlayableOutput.Create(graph, "Body", animator);
            loco = AnimationMixerPlayable.Create(graph, 4);
            pIdle = AnimationClipPlayable.Create(graph, idle); pWalk = AnimationClipPlayable.Create(graph, walk);
            pRun = AnimationClipPlayable.Create(graph, run); pAir = AnimationClipPlayable.Create(graph, run);
            pCast = AnimationClipPlayable.Create(graph, cast);
            foreach (var p in new[] { pIdle, pWalk, pRun, pAir, pCast }) { p.SetSpeed(0); p.SetApplyFootIK(false); }
            graph.Connect(pIdle, 0, loco, 0); graph.Connect(pWalk, 0, loco, 1);
            graph.Connect(pRun, 0, loco, 2); graph.Connect(pAir, 0, loco, 3);
            layers = AnimationLayerMixerPlayable.Create(graph, 2);
            graph.Connect(loco, 0, layers, 0);
            graph.Connect(pCast, 0, layers, 1);
            layers.SetInputWeight(0, 1f);
            layers.SetInputWeight(1, 0f);
            var mask = new AvatarMask();
            var all = animRoot.GetComponentsInChildren<Transform>(true);
            var upper = new HashSet<Transform>(UpperBody());
            mask.transformCount = all.Length;
            for (int i = 0; i < all.Length; i++)
            {
                mask.SetTransformPath(i, PathFrom(animRoot, all[i]));
                mask.SetTransformActive(i, upper.Contains(all[i]));
            }
            layers.SetLayerMaskFromAvatarMask(1, mask);
            output.SetSourcePlayable(layers);
            graph.Play();
        }

        static string PathFrom(Transform root, Transform t)
        {
            if (t == root) return "";
            var parts = new List<string>();
            while (t && t != root) { parts.Add(t.name); t = t.parent; }
            parts.Reverse();
            return string.Join("/", parts);
        }

        void OnDestroy() { if (graph.IsValid()) graph.Destroy(); }

        void OnEnable()
        {
            if (graph.IsValid()) graph.Play();
            lastYaw = transform.eulerAngles.y;
        }

        void OnDisable()
        {
            if (graph.IsValid()) graph.Stop();
            castT = -1f; castW = 0f; released = false;
            foreach (var r in fxRenderers) if (r) r.enabled = true;
        }

        // ------------------------------------------------------------------ the spell model

        /// <summary>Samples Cast where its effect is biggest and bakes those meshes, so the gameplay
        /// projectile is the same koi (or lance) the animation grows, handed over at the release frame.</summary>
        void BakeSpell()
        {
            if (!cast || fxRenderers.Count == 0) return;
            string head = Kind == WarlockKind.Commuter ? "FX_C_Koi" : "FX_S_Corona";
            cast.SampleAnimation(animRoot.gameObject, 47f / Fps);
            SpellPieces = SpellModel.Bake(model, fxRenderers, head);
            if (idle) idle.SampleAnimation(animRoot.gameObject, 0f);
        }

        /// <summary>World position of the spell's head bone now (where the projectile takes over).</summary>
        public Vector3 SpellHead()
        {
            var b = Bone(Kind == WarlockKind.Commuter ? "FX_C_Koi" : "FX_S_Corona");
            if (b) return b.position;
            return transform.position + Vector3.up * 1.5f + transform.forward * 0.6f;
        }

        /// <summary>The arrival after a switch: a springy stretch and a quick pirouette.</summary>
        public void Pop() { squash = -0.2f; squashVel = 7f; spinT = 0f; lastYaw = transform.eulerAngles.y; }

        // ------------------------------------------------------------------ casting

        /// <summary>Starts Cast; <paramref name="release"/> runs at the release frame. False while casting.</summary>
        public bool TryCast(System.Action<GltfWarlock> release)
        {
            if (!ready || castT >= 0f) return false;
            castT = 0f;
            released = false;
            onRelease = release;
            foreach (var r in fxRenderers) if (r) r.enabled = true;
            Sfx.Play(Kind == WarlockKind.Commuter ? "koi" : "charge", transform.position + Vector3.up * 1.4f, 0.8f);
            return true;
        }

        // ------------------------------------------------------------------ per frame

        /// <summary>Called by WarlockController after it has moved, every frame.</summary>
        public void Drive(WarlockMotion motion)
        {
            m = motion;
            if (!ready) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            Vector3 flat = new Vector3(m.velocity.x, 0f, m.velocity.z);
            float v = (m.grounded || m.swimming) ? flat.magnitude : 0f;
            bool air = !m.grounded && !m.swimming && !m.riding;

            // Idle / walk / run weights from the real speed.
            float wantRun = Smooth(walkToRunFrom, walkToRunTo, v);
            runW = Mathf.MoveTowards(runW, wantRun, dt * 4f);
            float wantIdle = 1f - Smooth(0.05f, 0.7f, v);
            idleW = Mathf.MoveTowards(idleW, wantIdle, dt * 6f);
            airW = Mathf.MoveTowards(airW, air ? 1f : 0f, dt * (air ? 6f : 10f));

            // Rate and stride for each clip so the planted foot moves as fast as the ground goes by.
            Gait(v, walkBase, out float kW, out float rW);
            Gait(v, runBase, out float kR, out float rR);
            if (m.swimming) { kW = kR = 1f; rW = rR = 0.8f; }
            stride = Mathf.Lerp(kW, kR, runW);
            float cyclesPerSec = Mathf.Lerp(rW / walk.length, rR / run.length, runW);
            float prev = phase;
            phase = Mathf.Repeat(phase + cyclesPerSec * dt, 1f);
            idleT = Mathf.Repeat(idleT + dt, idle.length);

            // Footfalls: twice a cycle, a soft slap of bare foot (louder when sprinting).
            if (m.grounded && v > 0.6f && (Crossed(prev, phase, 0.02f) || Crossed(prev, phase, 0.52f)))
                Sfx.Play("step", transform.position, Mathf.Lerp(0.15f, 0.5f, v / 15f), Kind == WarlockKind.Commuter ? 0.9f : 1.15f);

            // Cast timing: quick to the release, quick follow-through.
            if (castT >= 0f)
            {
                float rel = CastReleaseFrame / Fps;
                castT += dt * (castT < rel ? 3.0f : 2.1f);
                castW = Mathf.MoveTowards(castW, castT > cast.length - 0.35f ? 0f : 1f, dt * (castT > cast.length - 0.35f ? 3f : 12f));
                if (!released && castT >= rel)
                {
                    released = true;
                    onRelease?.Invoke(this);
                    foreach (var r in fxRenderers) if (r) r.enabled = false;   // the projectile is the effect now
                }
                if (castT >= cast.length) { castT = -1f; castW = 0f; }
            }
            else castW = Mathf.MoveTowards(castW, 0f, dt * 4f);

            // The weights, with the airborne pose taking over in the air.
            float ground = 1f - airW;
            float wIdle = idleW * ground, wMove = (1f - idleW) * ground;
            float wWalk = wMove * (1f - runW), wRun = wMove * runW, wAir = airW;
            float airPhase = m.velocity.y > 0f ? 0.22f : 0.72f;   // mid-stride leap up, the other foot on the way down
            if (m.gliding || m.flying) airPhase = 0.4f;

            if (usePlayables)
            {
                loco.SetInputWeight(0, wIdle); loco.SetInputWeight(1, wWalk); loco.SetInputWeight(2, wRun); loco.SetInputWeight(3, wAir);
                pIdle.SetTime(idleT); pWalk.SetTime(phase * walk.length); pRun.SetTime(phase * run.length);
                pAir.SetTime(airPhase * run.length);
                pCast.SetTime(Mathf.Max(0f, castT));
                layers.SetInputWeight(1, castW);
            }
            else
            {
                sIdle.weight = wIdle; sWalk.weight = wWalk; sRun.weight = wRun; sAir.weight = wAir;
                sIdle.time = idleT; sWalk.normalizedTime = phase; sRun.normalizedTime = phase; sAir.normalizedTime = airPhase;
                sCast.time = Mathf.Max(0f, castT); sCast.weight = castW; sCast.enabled = castW > 0.001f;
            }

            // Body: flips on the third to fifth jumps, a squash on hard landings, leans.
            if (m.airJumped && m.jumpsUsed >= 3) { flipT = 0f; Sfx.Play("flip", transform.position + Vector3.up, 0.5f, 1f + m.jumpsUsed * 0.08f); }
            if (m.landedSpeed > 7f)
            {
                squashVel -= Mathf.Min(m.landedSpeed, 30f) * 0.35f;
                Sfx.Play("land", transform.position, Mathf.Clamp01(m.landedSpeed / 25f));
                MagicFx.Emit(transform.position + Vector3.up * 0.1f, new MagicFx.Burst
                {
                    count = 18, speed = 3f, speedJitter = 1.5f, size = 0.6f, life = 0.8f, gravity = -0.05f, drag = 2f,
                    a = new Color(0.85f, 0.78f, 0.62f, 0.5f), b = new Color(0.7f, 0.64f, 0.5f, 0.35f), radius = 0.4f
                });
            }
        }

        static float Smooth(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3f - 2f * t); }
        static bool Crossed(float a, float b, float mark) => a <= b ? (a < mark && b >= mark) : (a < mark || b >= mark);

        void Gait(float v, float baseSpeed, out float k, out float rate)
        {
            float f = Mathf.Max(0.0001f, v / baseSpeed);
            k = Mathf.Clamp(Mathf.Sqrt(f), 1f, strideMax);
            rate = Mathf.Clamp(f / k, 0.6f, rateMax);
            if (v < 0.05f) { k = 1f; rate = 1f; }
        }

        void LateUpdate()
        {
            if (!ready) return;
            float dt = Mathf.Max(Time.deltaTime, 0.0001f);
            float ground = 1f - airW;

            if (Kind == WarlockKind.Commuter) CommuterFeet(ground);
            else CommitteeLegs(ground, dt);

            // Spell bones: once the projectile has taken over, keep the baked effect hidden.
            if (released && castT >= 0f) foreach (var b in fxBones) b.localScale = Vector3.zero;

            BodyMotion(dt);
            if (Kind == WarlockKind.Committee) Committee(dt);
        }

        // The Commuter's feet are their own creatures: stretch their stride, drop and dangle them in
        // the air, trail them when gliding, then re-aim the light tethers at the hip gateways.
        void CommuterFeet(float ground)
        {
            if (!footL || !footR) return;
            float lift = Mathf.Min(stride, 1.7f);
            StretchFoot(footL, footRestL, ground, lift);
            StretchFoot(footR, footRestR, ground, lift);
            if (curL) StretchFoot(curL, curRestL, ground, lift);
            if (curR) StretchFoot(curR, curRestR, ground, lift);

            if (airW > 0.01f)
            {
                float t = Time.time;
                Vector3 dangle;
                if (m.flying || m.gliding) dangle = new Vector3(0f, -0.05f, -0.75f - Mathf.Sin(t * 3f) * 0.1f);   // trailing behind
                else if (m.velocity.y < 0f) dangle = new Vector3(0f, -0.35f + Mathf.Sin(t * 9f) * 0.05f, Mathf.Sin(t * 7f) * 0.12f);   // dangling, pedalling
                else dangle = new Vector3(0f, -0.15f, 0.05f);
                foreach (var (f, c, side) in new[] { (footL, curL, 1f), (footR, curR, -1f) })
                {
                    var d = dangle; d.x = side * (m.velocity.y < 0f && !m.gliding && !m.flying ? 0.12f : 0f);
                    if (!m.flying && !m.gliding && m.velocity.y < 0f) d.z *= side;
                    f.localPosition += d * airW;
                    if (c) c.localPosition += d * airW;
                }
            }

            // Steady the newspaper at a sprint: half the hip bob goes, so he reads in comfort.
            if (hips) hips.localPosition = Vector3.Lerp(hips.localPosition, new Vector3(hips.localPosition.x, hipsRest.y + 0.04f, hips.localPosition.z), 0.55f * runW * ground);

            AimTether(curL, gateL);
            AimTether(curR, gateR);
        }

        void StretchFoot(Transform f, Vector3 rest, float ground, float lift)
        {
            Vector3 p = f.localPosition;
            float k = Mathf.Lerp(1f, stride, ground);
            float l = Mathf.Lerp(1f, lift, ground);
            p.z = rest.z + (p.z - rest.z) * k;
            p.y = rest.y + (p.y - rest.y) * l;
            f.localPosition = p;
        }

        // Current.L/R carry a strand mesh 1 unit long up their Y axis, scaled to reach the gateway.
        static void AimTether(Transform cur, Transform gate)
        {
            if (!cur || !gate || !cur.parent) return;
            Vector3 d = cur.parent.InverseTransformPoint(gate.position) - cur.localPosition;
            float len = d.magnitude;
            if (len < 0.001f) return;
            cur.localRotation = Quaternion.FromToRotation(Vector3.up, d / len);
            var s = cur.localScale; s.y = len; cur.localScale = s;
        }

        // The Committee's legs swing wider at speed (a bigger stride from the same clip).
        void CommitteeLegs(float ground, float dt)
        {
            if (!thighL || !thighR) return;
            float k = Mathf.Lerp(1f, stride, ground);
            if (k > 1.001f)
            {
                thighL.localRotation = Quaternion.SlerpUnclamped(thighRestL, thighL.localRotation, k);
                thighR.localRotation = Quaternion.SlerpUnclamped(thighRestR, thighR.localRotation, k);
                if (kneeL) kneeL.localRotation = Quaternion.SlerpUnclamped(kneeRestL, kneeL.localRotation, Mathf.Lerp(1f, k, 0.6f));
                if (kneeR) kneeR.localRotation = Quaternion.SlerpUnclamped(kneeRestR, kneeR.localRotation, Mathf.Lerp(1f, k, 0.6f));
            }
            if (airW > 0.01f && m.velocity.y < 0f && !m.gliding && !m.flying)
            {
                // Kicking in the air like three people falling down the stairs at once.
                float t = Time.time * 14f;
                thighL.localRotation *= Quaternion.Euler(Mathf.Sin(t) * 35f * airW, 0f, 0f);
                thighR.localRotation *= Quaternion.Euler(-Mathf.Sin(t) * 35f * airW, 0f, 0f);
            }
        }

        // Leans into turns and speed changes, flips, squash on landing, glide and flight attitude.
        void BodyMotion(float dt)
        {
            float yaw = transform.eulerAngles.y;
            float yawRate = Mathf.DeltaAngle(lastYaw, yaw) / dt;
            lastYaw = yaw;
            Vector3 flatV = new Vector3(m.velocity.x, 0f, m.velocity.z);
            Vector3 accel = (m.velocity - lastVel) / dt;
            lastVel = m.velocity;
            localAccel = Vector3.Lerp(localAccel, transform.InverseTransformDirection(accel), 1f - Mathf.Exp(-dt * 12f));
            float fwdAccel = Vector3.Dot(accel, transform.forward);

            float wantRoll = Mathf.Clamp(-yawRate * flatV.magnitude * 0.0025f, -18f, 18f);
            float wantPitch = Mathf.Clamp(flatV.magnitude * 0.45f + fwdAccel * 0.25f, -10f, 14f) * (m.grounded ? 1f : 0.5f);
            if (m.gliding) wantPitch = 22f;
            if (m.flying) wantPitch = 12f + Mathf.Clamp(flatV.magnitude * 0.9f, 0f, 30f);
            if (m.swimming) wantPitch = 28f;
            roll = Mathf.Lerp(roll, wantRoll, 1f - Mathf.Exp(-dt * 6f));
            pitch = Mathf.Lerp(pitch, wantPitch, 1f - Mathf.Exp(-dt * 5f));

            float flip = 0f;
            if (flipT >= 0f)
            {
                flipT += dt / 0.48f;
                float e = flipT < 1f ? flipT * flipT * (3f - 2f * flipT) : 1f;
                flip = e * 360f;
                if (flipT >= 1f) flipT = -1f;
            }

            float spin = 0f;
            if (spinT >= 0f)
            {
                spinT += dt / 0.4f;
                float e = Mathf.Clamp01(spinT);
                spin = (1f - (1f - e) * (1f - e) * (1f - e)) * 360f;
                if (spinT >= 1f) spinT = -1f;
            }

            squashVel += (-squash * 220f - squashVel * 14f) * dt;
            squash += squashVel * dt;
            float sq = Mathf.Clamp(squash, -0.35f, 0.25f);

            if (Pivot)
            {
                Pivot.localRotation = Quaternion.Euler(pitch + flip, spin, roll);
                Pivot.localScale = new Vector3(1f - sq * 0.6f, 1f + sq, 1f - sq * 0.6f);
                Pivot.localPosition = new Vector3(0f, 0.9f + (m.swimming ? -0.55f : 0f) + sq * 0.9f, 0f);
            }
        }

        // Three gnomes, one robe: each section springs and lags behind the one below, overcorrects,
        // and the gnomes grow crosser the longer they're made to run (brows down, heads snapping round).
        void Committee(float dt)
        {
            Vector3 target = new Vector3(Mathf.Clamp(-localAccel.z * 0.6f, -14f, 14f), 0f, Mathf.Clamp(localAccel.x * 0.6f, -14f, 14f));
            float speed = new Vector2(m.velocity.x, m.velocity.z).magnitude;
            float t = Time.time;
            // An ever-present argument about which way to lean.
            target += new Vector3(Mathf.Sin(t * 2.3f) * 2f, 0f, Mathf.Sin(t * 1.7f + 1f) * 3f) * (0.5f + Mathf.Min(speed, 10f) * 0.15f);
            wobbleVel += ((target - wobble) * 40f - wobbleVel * 5.5f) * dt;
            wobble += wobbleVel * dt;

            if (spine) spine.localRotation *= Quaternion.Euler(wobble.x * 0.6f, 0f, wobble.z * 0.6f);
            if (treasurer) treasurer.localRotation *= Quaternion.Euler(-wobble.x * 0.9f, 0f, -wobble.z * 1.1f);   // the middle gnome counters
            if (chest) chest.localRotation *= Quaternion.Euler(wobble.x * 1.2f, Mathf.Sin(t * 3.1f) * 3f * frustration, wobble.z * 1.3f);

            bool moving = speed > 1f && m.grounded;
            frustration = Mathf.Clamp01(frustration + dt * (moving ? 0.08f + speed * 0.01f : -0.05f));
            foreach (var b in brows) b.localRotation *= Quaternion.Euler(frustration * 25f, 0f, (b.name.EndsWith(".L") ? 1f : -1f) * frustration * 18f);

            // Now and then one gnome glares at another.
            jerkClock -= dt;
            if (jerkClock <= 0f) { jerkClock = Mathf.Lerp(5f, 1.2f, frustration) * Random.Range(0.7f, 1.3f); jerkT = 0f; }
            if (jerkT >= 0f)
            {
                jerkT += dt / 0.7f;
                float j = Mathf.Sin(Mathf.Clamp01(jerkT) * Mathf.PI) * (0.4f + frustration);
                if (topHead) topHead.localRotation *= Quaternion.Euler(28f * j, 0f, 10f * j);      // looks down at the others
                if (midHead) midHead.localRotation *= Quaternion.Euler(-24f * j, 18f * j, 0f);     // looks up, aggrieved
                if (botHead) botHead.localRotation *= Quaternion.Euler(0f, -20f * j, 12f * j);
                if (jerkT >= 1f) jerkT = -1f;
            }
        }
    }

    /// <summary>The spell's look, baked from the Cast clip's effect meshes at their biggest: each piece
    /// as a plain mesh, placed relative to the head piece, in the model's own frame (+z forward).</summary>
    public class SpellModel
    {
        public struct Piece { public string name; public Mesh mesh; public Material[] mats; public Vector3 offset; public bool head; }
        public readonly List<Piece> Pieces = new List<Piece>();

        public static SpellModel Bake(Transform modelRoot, List<Renderer> renderers, string headBone)
        {
            var sm = new SpellModel();
            Vector3 headCentre = Vector3.zero; bool haveHead = false;
            var baked = new List<(string, Mesh, Material[], Vector3)>();
            foreach (var r in renderers)
            {
                if (!(r is SkinnedMeshRenderer smr) || !smr.sharedMesh) continue;
                var mesh = new Mesh { name = r.name + " (baked)" };
                smr.BakeMesh(mesh, true);
                var verts = mesh.vertices;
                if (verts.Length == 0) continue;
                // Into the model's frame, then centred on the piece.
                var b = new Bounds(modelRoot.InverseTransformPoint(smr.transform.TransformPoint(verts[0])), Vector3.zero);
                for (int i = 0; i < verts.Length; i++) { verts[i] = modelRoot.InverseTransformPoint(smr.transform.TransformPoint(verts[i])); b.Encapsulate(verts[i]); }
                if (b.size.sqrMagnitude < 1e-6f) continue;   // this piece is shrunk away at that frame
                for (int i = 0; i < verts.Length; i++) verts[i] -= b.center;
                mesh.vertices = verts;
                var n = mesh.normals;
                if (n != null && n.Length == verts.Length)
                {
                    for (int i = 0; i < n.Length; i++) n[i] = modelRoot.InverseTransformDirection(smr.transform.TransformDirection(n[i]));
                    mesh.normals = n;
                }
                mesh.RecalculateBounds();
                bool head = r.name.Contains(headBone);
                if (head) { headCentre = b.center; haveHead = true; }
                baked.Add((r.name, mesh, smr.sharedMaterials, b.center));
            }
            foreach (var (n, mesh, mats, c) in baked)
                sm.Pieces.Add(new Piece { name = n, mesh = mesh, mats = mats, offset = haveHead ? c - headCentre : Vector3.zero, head = n.Contains(headBone) });
            return sm;
        }
    }
}
