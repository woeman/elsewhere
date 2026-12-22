using System.Collections.Generic;
using UnityEngine;

namespace Elsewhere.Realms.DrownedCathedral
{
    /// <summary>
    /// Automatic Idle RPG loop for The Drowned Cathedral: "Resonance of the Drowned Choir".
    /// While the player watches (or explores freely), the Warlock's orbiting Astral Resonance Familiar
    /// automatically siphons drifting Choir Echoes rising from the underwater bells, banishes creeping
    /// Abyssal Barnacle Shades with arcing violet-gold resonance beams, and charges the submerged bells.
    /// Toggleable with O; never hijacks player movement or camera controls.
    /// </summary>
    public class DrownedIdleChoirLoop : MonoBehaviour
    {
        public Mesh orbMesh;
        public Mesh shadeMesh;
        public Material orbMaterial;
        public Material shadeMaterial;
        public Material echoMaterial;
        public DrownedBell[] naveBells;
        public DrownedAudio drownedAudio;

        public bool AutoLoopEnabled { get; private set; } = true;
        public int EchoesGathered { get; private set; }
        public int ShadesBanished { get; private set; }
        public int ChoirLevel => 1 + (EchoesGathered + ShadesBanished * 3) / 12;
        public float YieldMultiplier { get; set; } = 1f;
        public string LastActionText { get; private set; } = "Resonance Familiar awakening...";

        class ChoirEcho
        {
            public GameObject Go;
            public Vector3 Origin;
            public float Phase;
            public float Height;
            public bool Active;
        }

        class AbyssalShade
        {
            public GameObject Go;
            public Vector3 Anchor;
            public float OrbitRadius;
            public float OrbitSpeed;
            public float Angle;
            public float Hp;
            public float RespawnTimer;
            public bool Alive;
        }

        Transform player;
        Transform familiarTr;
        Light familiarLight;
        LineRenderer beamLine;
        float beamTimer;
        Vector3 beamTargetPos;

        readonly List<ChoirEcho> echoes = new List<ChoirEcho>();
        readonly List<AbyssalShade> shades = new List<AbyssalShade>();

        float actionTimer = 1.4f;
        float echoSpawnTimer = 2.0f;
        int bellCycleIndex;

        public event System.Action<DrownedBell> OnBellAttunedByLoop;

        public void Initialize(Transform warlockTransform)
        {
            player = warlockTransform;
            BuildFamiliar();
            BuildBeamRenderer();
            SpawnInitialEntities();
        }

        public void ToggleAutoLoop()
        {
            AutoLoopEnabled = !AutoLoopEnabled;
            LastActionText = AutoLoopEnabled ? "Idle Choir Resonance resumed" : "Idle Choir Resonance paused (press O)";
        }

        void BuildFamiliar()
        {
            if (familiarTr != null) return;

            var go = new GameObject("WarlockResonanceFamiliar");
            go.transform.SetParent(transform, false);
            var pass = go.AddComponent<Passable>();
            pass.why = "orbiting warlock idle resonance familiar";

            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = orbMesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = orbMaterial;
            go.transform.localScale = Vector3.one * 0.42f;

            familiarLight = go.AddComponent<Light>();
            familiarLight.type = LightType.Point;
            familiarLight.color = DrownedPalette.BiolumeTeal;
            familiarLight.range = 6.5f;
            familiarLight.intensity = 2.2f;
            familiarLight.shadows = LightShadows.None;

            familiarTr = go.transform;
            if (player != null)
                familiarTr.position = player.position + new Vector3(1.1f, 2.0f, 0.4f);
        }

        void BuildBeamRenderer()
        {
            if (beamLine != null) return;
            var beamGo = new GameObject("ResonanceArcBeam");
            beamGo.transform.SetParent(transform, false);
            var pass = beamGo.AddComponent<Passable>();
            pass.why = "idle resonance spell arc";

            beamLine = beamGo.AddComponent<LineRenderer>();
            beamLine.positionCount = 12;
            beamLine.startWidth = 0.14f;
            beamLine.endWidth = 0.05f;
            beamLine.useWorldSpace = true;
            beamLine.enabled = false;

            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            var mat = new Material(shader != null ? shader : Shader.Find("Sprites/Default"));
            mat.color = DrownedPalette.BiolumeTeal;
            beamLine.sharedMaterial = mat;

            var grad = new Gradient();
            grad.SetKeys(
                new[]
                {
                    new GradientColorKey(DrownedPalette.ChimeGold, 0f),
                    new GradientColorKey(DrownedPalette.VioletKey, 0.5f),
                    new GradientColorKey(DrownedPalette.BiolumeTeal, 1f)
                },
                new[]
                {
                    new GradientAlphaKey(0.95f, 0f),
                    new GradientAlphaKey(0.85f, 0.7f),
                    new GradientAlphaKey(0.15f, 1f)
                });
            beamLine.colorGradient = grad;
        }

        void SpawnInitialEntities()
        {
            if (echoes.Count > 0 || shades.Count > 0) return;

            // 6 drifting Choir Echo motes hovering over the flooded nave & underwater bells
            Vector3[] echoSpots =
            {
                new Vector3(-4.2f, 1.4f, -8.5f),
                new Vector3(4.5f, 1.5f, -4.0f),
                new Vector3(-5.8f, 1.7f, 6.5f),
                new Vector3(5.6f, 1.6f, 11.5f),
                new Vector3(-2.4f, 1.8f, 18.0f),
                new Vector3(2.8f, 1.7f, 24.0f)
            };

            for (int i = 0; i < echoSpots.Length; i++)
            {
                var go = new GameObject("ChoirEcho_" + i);
                go.transform.SetParent(transform, false);
                go.transform.position = echoSpots[i];
                go.transform.localScale = Vector3.one * 0.36f;
                go.AddComponent<Passable>().why = "floating choir echo collectible";
                go.AddComponent<MeshFilter>().sharedMesh = orbMesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = echoMaterial;

                echoes.Add(new ChoirEcho
                {
                    Go = go,
                    Origin = echoSpots[i],
                    Phase = i * 1.15f,
                    Height = 0.45f,
                    Active = true
                });
            }

            // 5 Abyssal Barnacle Shades circling the sunken bells and broken stained-glass bays
            Vector3[] shadeAnchors =
            {
                new Vector3(-7.2f, 2.2f, -2.0f),
                new Vector3(7.4f, 2.3f, 4.5f),
                new Vector3(0.0f, 2.5f, 10.5f),
                new Vector3(-6.8f, 2.2f, 17.5f),
                new Vector3(6.6f, 2.4f, 22.0f)
            };

            for (int i = 0; i < shadeAnchors.Length; i++)
            {
                var go = new GameObject("AbyssalShade_" + i);
                go.transform.SetParent(transform, false);
                go.transform.position = shadeAnchors[i];
                go.transform.localScale = Vector3.one * 0.92f;
                go.AddComponent<Passable>().why = "floating spectral abyssal shade";
                go.AddComponent<MeshFilter>().sharedMesh = shadeMesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = shadeMaterial;

                shades.Add(new AbyssalShade
                {
                    Go = go,
                    Anchor = shadeAnchors[i],
                    OrbitRadius = 2.6f + (i % 3) * 0.8f,
                    OrbitSpeed = (i % 2 == 0 ? 0.55f : -0.48f),
                    Angle = i * 1.4f,
                    Hp = 2f,
                    Alive = true
                });
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            UpdateEchoes(dt);
            UpdateShades(dt);
            UpdateFamiliarMotion(dt);
            UpdateBeamVisual(dt);

            if (!AutoLoopEnabled || player == null) return;

            echoSpawnTimer -= dt;
            if (echoSpawnTimer <= 0f)
            {
                echoSpawnTimer = 5.5f;
                RespawnOneEcho();
            }

            actionTimer -= dt;
            if (actionTimer <= 0f)
            {
                // Faster cadence as Choir Level rises
                actionTimer = Mathf.Max(1.35f, 2.65f - ChoirLevel * 0.12f);
                PerformIdleAction();
            }
        }

        void UpdateEchoes(float dt)
        {
            for (int i = 0; i < echoes.Count; i++)
            {
                var e = echoes[i];
                if (!e.Active || e.Go == null) continue;
                e.Phase += dt * 1.7f;
                e.Go.transform.position = e.Origin + new Vector3(
                    Mathf.Sin(e.Phase * 0.6f) * 0.45f,
                    Mathf.Sin(e.Phase) * e.Height,
                    Mathf.Cos(e.Phase * 0.5f) * 0.45f);
                e.Go.transform.Rotate(Vector3.up, 52f * dt, Space.World);
            }
        }

        void UpdateShades(float dt)
        {
            for (int i = 0; i < shades.Count; i++)
            {
                var s = shades[i];
                if (s.Go == null) continue;
                if (!s.Alive)
                {
                    s.RespawnTimer -= dt;
                    if (s.RespawnTimer <= 0f)
                    {
                        s.Alive = true;
                        s.Hp = 2f;
                        s.Go.SetActive(true);
                    }
                    continue;
                }

                s.Angle += s.OrbitSpeed * dt;
                Vector3 pos = s.Anchor + new Vector3(
                    Mathf.Cos(s.Angle) * s.OrbitRadius,
                    Mathf.Sin(Time.time * 1.8f + i) * 0.55f,
                    Mathf.Sin(s.Angle) * s.OrbitRadius);
                s.Go.transform.position = pos;
                s.Go.transform.Rotate(new Vector3(18f, 44f, 12f) * dt, Space.Self);
            }
        }

        void UpdateFamiliarMotion(float dt)
        {
            if (familiarTr == null || player == null) return;
            float orbit = Time.time * 1.25f;
            Vector3 desired = player.position
                + new Vector3(Mathf.Cos(orbit) * 1.25f, 2.05f + Mathf.Sin(orbit * 1.7f) * 0.18f, Mathf.Sin(orbit) * 1.25f);
            familiarTr.position = Vector3.Lerp(familiarTr.position, desired, 1f - Mathf.Exp(-5.5f * dt));
            familiarTr.Rotate(new Vector3(24f, 68f, 18f) * dt, Space.Self);
        }

        void UpdateBeamVisual(float dt)
        {
            if (beamLine == null) return;
            if (beamTimer > 0f && familiarTr != null)
            {
                beamTimer -= dt;
                beamLine.enabled = true;
                Vector3 start = familiarTr.position;
                Vector3 end = beamTargetPos;
                Vector3 mid = (start + end) * 0.5f + Vector3.up * 1.4f;
                for (int i = 0; i < beamLine.positionCount; i++)
                {
                    float t = i / (float)(beamLine.positionCount - 1);
                    Vector3 p = (1f - t) * (1f - t) * start + 2f * (1f - t) * t * mid + t * t * end;
                    float jitter = Mathf.Sin(t * 18f + Time.time * 28f) * 0.08f * Mathf.Sin(t * Mathf.PI);
                    p += Vector3.right * jitter;
                    beamLine.SetPosition(i, p);
                }
            }
            else
            {
                beamLine.enabled = false;
            }
        }

        void RespawnOneEcho()
        {
            for (int i = 0; i < echoes.Count; i++)
            {
                if (!echoes[i].Active && echoes[i].Go != null)
                {
                    echoes[i].Active = true;
                    echoes[i].Go.SetActive(true);
                    return;
                }
            }
        }

        void PerformIdleAction()
        {
            Vector3 refPos = player.position;

            // Priority 1: Banish nearest alive Abyssal Shade within cathedral sight (45 m)
            AbyssalShade bestShade = null;
            float bestShadeDist = 48f;
            for (int i = 0; i < shades.Count; i++)
            {
                var s = shades[i];
                if (!s.Alive || s.Go == null) continue;
                float d = Vector3.Distance(refPos, s.Go.transform.position);
                if (d < bestShadeDist)
                {
                    bestShadeDist = d;
                    bestShade = s;
                }
            }

            if (bestShade != null)
            {
                FireArcAt(bestShade.Go.transform.position);
                bestShade.Hp -= 1f;
                if (bestShade.Hp <= 0f)
                {
                    bestShade.Alive = false;
                    bestShade.RespawnTimer = 11f;
                    bestShade.Go.SetActive(false);
                    int gain = Mathf.RoundToInt(2 * YieldMultiplier);
                    ShadesBanished++;
                    EchoesGathered += gain;
                    if (drownedAudio != null) drownedAudio.PlayShadeBanish();
                    LastActionText = $"Familiar banished an Abyssal Shade (+{gain} Drowned Echoes)";
                }
                else
                {
                    if (drownedAudio != null) drownedAudio.PlayEchoHarvest();
                    LastActionText = "Familiar struck an Abyssal Shade with violet resonance";
                }
                return;
            }

            // Priority 2: Siphon nearest drifting Choir Echo
            ChoirEcho bestEcho = null;
            float bestEchoDist = 52f;
            for (int i = 0; i < echoes.Count; i++)
            {
                var e = echoes[i];
                if (!e.Active || e.Go == null) continue;
                float d = Vector3.Distance(refPos, e.Go.transform.position);
                if (d < bestEchoDist)
                {
                    bestEchoDist = d;
                    bestEcho = e;
                }
            }

            if (bestEcho != null)
            {
                FireArcAt(bestEcho.Go.transform.position);
                bestEcho.Active = false;
                bestEcho.Go.SetActive(false);
                int gain = Mathf.RoundToInt(1 * YieldMultiplier);
                EchoesGathered += gain;
                if (drownedAudio != null) drownedAudio.PlayEchoHarvest();
                LastActionText = $"Siphoned a Choir Echo from the nave (+{gain} Echo)";
                return;
            }

            // Priority 3: Resonate one of the submerged nave bells automatically
            if (naveBells != null && naveBells.Length > 0)
            {
                DrownedBell targetBell = null;
                for (int k = 0; k < naveBells.Length; k++)
                {
                    var candidate = naveBells[(bellCycleIndex + k) % naveBells.Length];
                    if (candidate != null && !candidate.isGreatBourdon && !candidate.IsAttuned)
                    {
                        targetBell = candidate;
                        bellCycleIndex = (bellCycleIndex + k + 1) % naveBells.Length;
                        break;
                    }
                }
                if (targetBell == null)
                {
                    targetBell = naveBells[bellCycleIndex % naveBells.Length];
                    bellCycleIndex = (bellCycleIndex + 1) % naveBells.Length;
                }

                if (targetBell != null)
                {
                    FireArcAt(targetBell.transform.position + Vector3.up * 0.8f);
                    bool justAttuned;
                    targetBell.AddResonance(0.35f, drownedAudio, out justAttuned);
                    int gain = Mathf.RoundToInt(1 * YieldMultiplier);
                    EchoesGathered += gain;
                    if (justAttuned)
                    {
                        LastActionText = $"{targetBell.bellName} attuned by Choir Resonance!";
                        OnBellAttunedByLoop?.Invoke(targetBell);
                    }
                    else
                    {
                        LastActionText = $"Tolled submerged {targetBell.bellName} (+{gain} Echo)";
                    }
                }
            }
        }

        void FireArcAt(Vector3 target)
        {
            beamTargetPos = target;
            beamTimer = 0.58f;
        }
    }
}
