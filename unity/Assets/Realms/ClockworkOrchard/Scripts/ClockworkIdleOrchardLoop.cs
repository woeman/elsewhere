using System.Collections.Generic;
using UnityEngine;

namespace Elsewhere.Realms.ClockworkOrchard
{
    /// <summary>
    /// Automatic Idle RPG loop for The Clockwork Orchard: "Chronos-Nectar Harvest &amp; Rust-Moth Ward".
    /// While the player stands watching or strolls through the brass grove, the Warlock's orbiting
    /// Brass Astrolabe Familiar automatically zaps fluttering Rust-Moths trying to tarnish the trees
    /// and siphons glowing Chronos-Nectar from pocket-watch fruits whenever their hinged lids spring open.
    /// Toggleable with O; never overrides player controls or camera.
    /// </summary>
    public class ClockworkIdleOrchardLoop : MonoBehaviour
    {
        public Mesh astrolabeMesh;
        public Mesh rustMothMesh;
        public Material astrolabeMaterial;
        public Material rustMothMaterial;

        public ClockworkWatchFruit[] orchardFruits;
        public ClockworkAudio clockworkAudio;

        public bool AutoLoopEnabled { get; private set; } = true;
        public int NectarGathered { get; private set; }
        public int FruitsHarvested { get; private set; }
        public int MothsCleared { get; private set; }
        public int EscapementLevel => 1 + (NectarGathered + MothsCleared * 2) / 12;
        public float YieldMultiplier { get; set; } = 1f;
        public string LastActionText { get; private set; } = "Astrolabe Familiar synchronising...";

        public event System.Action<ClockworkWatchFruit> OnQuestMainspringAutoHarvested;

        class RustMoth
        {
            public GameObject Go;
            public Vector3 Anchor;
            public float Radius;
            public float Speed;
            public float Angle;
            public float Hp;
            public float RespawnTimer;
            public bool Alive;
        }

        Transform player;
        Transform familiarTr;
        Light familiarLight;
        LineRenderer arcLine;
        float arcTimer;
        Vector3 arcTarget;

        readonly List<RustMoth> moths = new List<RustMoth>();
        float actionTimer = 1.2f;

        public void Initialize(Transform warlockTransform)
        {
            player = warlockTransform;
            BuildAstrolabeFamiliar();
            BuildArcRenderer();
            SpawnRustMoths();
        }

        public void ToggleAutoLoop()
        {
            AutoLoopEnabled = !AutoLoopEnabled;
            LastActionText = AutoLoopEnabled ? "Idle Chronos-Nectar Harvest resumed" : "Idle Chronos-Nectar Harvest paused (press O)";
        }

        void BuildAstrolabeFamiliar()
        {
            if (familiarTr != null) return;
            var go = new GameObject("WarlockAstrolabeFamiliar");
            go.transform.SetParent(transform, false);
            go.AddComponent<Passable>().why = "orbiting warlock brass astrolabe familiar";
            go.AddComponent<MeshFilter>().sharedMesh = astrolabeMesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = astrolabeMaterial;
            go.transform.localScale = Vector3.one * 0.44f;

            familiarLight = go.AddComponent<Light>();
            familiarLight.type = LightType.Point;
            familiarLight.color = ClockworkPalette.SunsetGold;
            familiarLight.range = 6.5f;
            familiarLight.intensity = 2.0f;
            familiarLight.shadows = LightShadows.None;

            familiarTr = go.transform;
            if (player != null)
                familiarTr.position = player.position + new Vector3(-1.2f, 2.05f, 0.4f);
        }

        void BuildArcRenderer()
        {
            if (arcLine != null) return;
            var go = new GameObject("ChronosPendulumArc");
            go.transform.SetParent(transform, false);
            go.AddComponent<Passable>().why = "idle harvest & ward spell arc";

            arcLine = go.AddComponent<LineRenderer>();
            arcLine.positionCount = 12;
            arcLine.startWidth = 0.13f;
            arcLine.endWidth = 0.05f;
            arcLine.useWorldSpace = true;
            arcLine.enabled = false;

            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            var mat = new Material(shader != null ? shader : Shader.Find("Sprites/Default"));
            mat.color = ClockworkPalette.SunsetGold;
            arcLine.sharedMaterial = mat;

            var grad = new Gradient();
            grad.SetKeys(
                new[]
                {
                    new GradientColorKey(ClockworkPalette.SunsetGold, 0f),
                    new GradientColorKey(ClockworkPalette.SunsetCrimson, 0.5f),
                    new GradientColorKey(ClockworkPalette.OpalCyan, 1f)
                },
                new[]
                {
                    new GradientAlphaKey(0.95f, 0f),
                    new GradientAlphaKey(0.85f, 0.7f),
                    new GradientAlphaKey(0.15f, 1f)
                });
            arcLine.colorGradient = grad;
        }

        void SpawnRustMoths()
        {
            if (moths.Count > 0) return;

            Vector3[] anchors =
            {
                new Vector3(-9.5f, 2.8f, -9.0f),
                new Vector3(11.0f, 3.0f, -6.5f),
                new Vector3(-13.5f, 3.4f, 6.5f),
                new Vector3(14.5f, 3.2f, 15.0f),
                new Vector3(-5.0f, 3.1f, 21.5f),
                new Vector3(6.5f, 3.3f, 26.0f)
            };

            for (int i = 0; i < anchors.Length; i++)
            {
                var go = new GameObject("RustMoth_" + i);
                go.transform.SetParent(transform, false);
                go.transform.position = anchors[i];
                go.transform.localScale = Vector3.one * 0.78f;
                go.AddComponent<Passable>().why = "fluttering clockwork rust-moth pest";
                go.AddComponent<MeshFilter>().sharedMesh = rustMothMesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = rustMothMaterial;

                moths.Add(new RustMoth
                {
                    Go = go,
                    Anchor = anchors[i],
                    Radius = 2.8f + (i % 3) * 0.9f,
                    Speed = (i % 2 == 0 ? 0.72f : -0.64f),
                    Angle = i * 1.1f,
                    Hp = 2f,
                    Alive = true
                });
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            UpdateMoths(dt);
            UpdateFamiliar(dt);
            UpdateArc(dt);

            if (!AutoLoopEnabled || player == null) return;

            actionTimer -= dt;
            if (actionTimer <= 0f)
            {
                actionTimer = Mathf.Max(1.3f, 2.55f - EscapementLevel * 0.11f);
                PerformIdleStep();
            }
        }

        void UpdateMoths(float dt)
        {
            for (int i = 0; i < moths.Count; i++)
            {
                var m = moths[i];
                if (m.Go == null) continue;
                if (!m.Alive)
                {
                    m.RespawnTimer -= dt;
                    if (m.RespawnTimer <= 0f)
                    {
                        m.Alive = true;
                        m.Hp = 2f;
                        m.Go.SetActive(true);
                    }
                    continue;
                }

                m.Angle += m.Speed * dt;
                Vector3 pos = m.Anchor + new Vector3(
                    Mathf.Cos(m.Angle) * m.Radius,
                    Mathf.Sin(Time.time * 2.8f + i) * 0.55f,
                    Mathf.Sin(m.Angle) * m.Radius);
                m.Go.transform.position = pos;
                Vector3 tangent = new Vector3(-Mathf.Sin(m.Angle) * m.Speed, 0f, Mathf.Cos(m.Angle) * m.Speed);
                if (tangent.sqrMagnitude > 0.001f)
                    m.Go.transform.rotation = Quaternion.LookRotation(tangent.normalized, Vector3.up)
                        * Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 16f + i) * 14f);
            }
        }

        void UpdateFamiliar(float dt)
        {
            if (familiarTr == null || player == null) return;
            float orbit = -Time.time * 1.15f;
            Vector3 desired = player.position + new Vector3(
                Mathf.Cos(orbit) * 1.32f,
                2.08f + Mathf.Sin(orbit * 1.8f) * 0.16f,
                Mathf.Sin(orbit) * 1.32f);
            familiarTr.position = Vector3.Lerp(familiarTr.position, desired, 1f - Mathf.Exp(-5.5f * dt));
            familiarTr.Rotate(new Vector3(32f, 58f, 20f) * dt, Space.Self);
        }

        void UpdateArc(float dt)
        {
            if (arcLine == null) return;
            if (arcTimer > 0f && familiarTr != null)
            {
                arcTimer -= dt;
                arcLine.enabled = true;
                Vector3 a = familiarTr.position;
                Vector3 b = arcTarget;
                Vector3 mid = (a + b) * 0.5f + Vector3.up * 1.3f;
                for (int i = 0; i < arcLine.positionCount; i++)
                {
                    float t = i / (float)(arcLine.positionCount - 1);
                    Vector3 pt = (1f - t) * (1f - t) * a + 2f * (1f - t) * t * mid + t * t * b;
                    arcLine.SetPosition(i, pt);
                }
            }
            else
            {
                arcLine.enabled = false;
            }
        }

        void PerformIdleStep()
        {
            Vector3 refPos = player.position;

            // Priority 1: Siphon an open Pocket-Watch Fruit within sight (46 m)
            if (orchardFruits != null)
            {
                ClockworkWatchFruit bestFruit = null;
                float bestDist = 48f;
                for (int i = 0; i < orchardFruits.Length; i++)
                {
                    var f = orchardFruits[i];
                    if (f == null || !f.ReadyToHarvest) continue;
                    float d = Vector3.Distance(refPos, f.transform.position);
                    if (d < bestDist)
                    {
                        bestDist = d;
                        bestFruit = f;
                    }
                }

                if (bestFruit != null)
                {
                    FireArc(bestFruit.transform.position);
                    if (bestFruit.isQuestMainspring && !bestFruit.IsQuestCollected && bestDist < 16f)
                    {
                        if (bestFruit.CollectQuestMainspring(clockworkAudio))
                        {
                            int gain = Mathf.RoundToInt(3 * YieldMultiplier);
                            NectarGathered += gain;
                            FruitsHarvested++;
                            LastActionText = $"Astrolabe harvested quest mainspring: {bestFruit.mainspringName} (+{gain} Nectar)";
                            OnQuestMainspringAutoHarvested?.Invoke(bestFruit);
                            return;
                        }
                    }

                    if (bestFruit.HarvestNectar(clockworkAudio))
                    {
                        int gain = Mathf.RoundToInt(1 * YieldMultiplier);
                        NectarGathered += gain;
                        FruitsHarvested++;
                        if (clockworkAudio != null) clockworkAudio.PlayNectarHarvest();
                        LastActionText = $"Siphoned Chronos-Nectar from an open {bestFruit.fruitTitle} (+{gain})";
                        return;
                    }
                }
            }

            // Priority 2: Zap nearest fluttering Rust-Moth trying to jam the brass trees
            RustMoth bestMoth = null;
            float bestMothDist = 52f;
            for (int i = 0; i < moths.Count; i++)
            {
                var m = moths[i];
                if (!m.Alive || m.Go == null) continue;
                float d = Vector3.Distance(refPos, m.Go.transform.position);
                if (d < bestMothDist)
                {
                    bestMothDist = d;
                    bestMoth = m;
                }
            }

            if (bestMoth != null)
            {
                FireArc(bestMoth.Go.transform.position);
                bestMoth.Hp -= 1f;
                if (bestMoth.Hp <= 0f)
                {
                    bestMoth.Alive = false;
                    bestMoth.RespawnTimer = 10f;
                    bestMoth.Go.SetActive(false);
                    int gain = Mathf.RoundToInt(2 * YieldMultiplier);
                    MothsCleared++;
                    NectarGathered += gain;
                    if (clockworkAudio != null) clockworkAudio.PlayMothZap();
                    LastActionText = $"Cleared an iron Rust-Moth from the brass boughs (+{gain} Chronos-Nectar)";
                }
                else
                {
                    if (clockworkAudio != null) clockworkAudio.PlayMothZap();
                    LastActionText = "Astrolabe struck a Rust-Moth with a golden pendulum arc";
                }
            }
        }

        void FireArc(Vector3 pos)
        {
            arcTarget = pos;
            arcTimer = 0.56f;
        }
    }
}
