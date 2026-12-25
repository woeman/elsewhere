using UnityEngine;

namespace Elsewhere
{
    /// <summary>
    /// The fire in the feasting hall. It burns low until the warlock brings its embers back: each one laid makes it
    /// a little bigger, and all seven make it roar. The stonework and logs are CastleBuilder's; this is the flames,
    /// the embers on the logs and the light. HavenLife handles the button.
    /// </summary>
    public class Hearth : MonoBehaviour
    {
        public static Hearth Current;
        const float X = -5f, Z = -132.7f;                 // island coordinates, on the logs
        /// <summary>Where he stands to reach the fire.</summary>
        public static Vector3 Front => Build.U(X, HavenIsle.CastleFloor, -131.2f);

        Transform flames;
        readonly GameObject[] coals = new GameObject[Embers.All.Length];
        Light glow;
        float size, flare;

        public static void Make(Transform parent)
        {
            var root = Build.Group(parent, "Hearth fire");
            root.position = Build.U(X, HavenIsle.CastleFloor + 0.2f, Z);
            var h = root.gameObject.AddComponent<Hearth>();
            h.flames = Build.Group(root, "Flames");
            var fire = new MeshBuilder();
            fire.Cone(new Vector3(-0.4f, 0f, 0f), 0.35f, 1.0f, 6);
            fire.Cone(new Vector3(0.4f, 0f, -0.1f), 0.3f, 0.8f, 6);
            fire.Cone(new Vector3(0f, 0f, 0.1f), 0.25f, 1.2f, 6);
            Build.Soft(h.flames, "Flame", fire, "flame", "fire");
            for (int i = 0; i < h.coals.Length; i++)
            {
                var coal = new MeshBuilder();
                coal.Sphere(new Vector3(-0.9f + i * 0.3f, 0.12f, -0.22f - 0.1f * (i % 2)), new Vector3(0.09f, 0.07f, 0.08f), 8, 5);
                h.coals[i] = Build.Soft(root, "Ember " + Embers.All[i].World, coal, "fairygold", "an ember in the fire");
            }
            h.glow = Build.PointLight(root, "Hearth light", Build.U(X, HavenIsle.CastleFloor + 1f, -132f), new Color(1f, 0.55f, 0.25f), 13f, 1f, false);
            h.size = h.Want;
            h.Show();
        }

        void Awake() { Current = this; }
        void OnDestroy() { if (Current == this) Current = null; }

        float Want => Embers.Relit ? 1.5f : 0.3f + 0.1f * Journal.LaidCount;

        /// <summary>Embers have just gone in.</summary>
        public void Fed()
        {
            flare = 1f;
            Show();
            Sfx.Play(Embers.Relit ? "boom" : "whoosh", transform.position, 0.7f);
            MagicFx.Emit(transform.position + Vector3.up * 0.5f, new MagicFx.Burst { count = Embers.Relit ? 120 : 40, speed = 4f, speedJitter = 2f, size = 0.12f, life = 1.6f,
                gravity = -0.25f, a = new Color(1f, 0.6f, 0.2f), b = HavenUi.Gold, glow = true, radius = 0.6f });
        }

        void Show() { for (int i = 0; i < coals.Length; i++) if (coals[i]) coals[i].SetActive(Journal.Laid(Embers.All[i].World)); }

        void Update()
        {
            size = Mathf.MoveTowards(size, Want, Time.deltaTime * 0.6f);
            flare = Mathf.MoveTowards(flare, 0f, Time.deltaTime * 0.7f);
            float t = Time.time * 7f, n = Mathf.PerlinNoise(t, 3f) * 0.6f + Mathf.PerlinNoise(t * 2.7f, 8f) * 0.4f, k = size + flare * 0.5f;
            flames.localScale = new Vector3(Mathf.Min(1.5f, 0.6f + k * 0.6f), k * (0.85f + 0.3f * n), 1f);
            glow.intensity = 3f * k * (0.65f + 0.7f * n);
            glow.range = 9f + 5f * k;
        }
    }
}
