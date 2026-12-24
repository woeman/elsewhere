using UnityEngine;

namespace Elsewhere
{
    /// <summary>
    /// Builds Haven Isle when Play starts: light, ground, castle, farm, coast, the warlock and
    /// the camera. Then it runs the collider check and shows the result on screen.
    /// Nothing is saved into the scene, so the scene file stays tiny and every run is the same.
    /// </summary>
    public class IslandBootstrap : MonoBehaviour
    {
        public Theme startTheme = Theme.GothicNight;
        TerrainBuilder terrain;

        void Start()
        {
            var world = Build.Group(null, "Haven Isle");

            var sunGo = new GameObject("Moon and sun");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            Look.Sun = sun;

            var camGo = new GameObject("Camera");
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.08f;
            cam.farClipPlane = 1400f;
            camGo.tag = "MainCamera";
            camGo.AddComponent<AudioListener>();
            Look.Cam = cam;

            terrain = new TerrainBuilder();
            terrain.Build(world);
            CastleBuilder.Make(world);
            CastleLibrary.Make(world);
            RealmGate.Make(world);
            IslandBuilder.Make(world);
            Fairies.Make(world);
            Dragon.Make(world);
            LaunchPad.Make(world);
            Rooster.Make(world);
            Cows.Make(world);
            ChickenGuards.Make(world);
            FeastHall.Make(world);
            SeaRealms.Make(world);
            Longship.Make(world);
            Nouveau.Make(world);   // ChatGPT's fairy and Art Nouveau props (after the jetty: the vesper bell hangs by it)
            PracticeRange.Make(world);
            Folk.Make(world);
            FarmHen.Make(world);
            LooseProp.Make(world);
            HavenLife.Make(world);   // the islanders, the creatures and the journal (last: they look for clear ground)

            // The warlock starts on the front lane, facing the homestead.
            float x = -10.55f, z = 5.8f;
            var home = Build.U(x, HavenIsle.Height(x, z) + 0.2f, z);
            var player = new GameObject("Warlock");
            player.transform.position = home;
            player.AddComponent<CharacterController>();
            var body = player.AddComponent<WarlockController>();
            body.home = home;

            camGo.AddComponent<SpaceSky>();
            camGo.AddComponent<SeaSky>();
            var rig = camGo.AddComponent<WarlockCamera>();
            rig.target = player.transform;
            rig.body = body;
            rig.yaw = 180f; // the island file's north is -z, so this faces the house
            body.cam = rig;

            Glow.Setup(cam);
            Look.Set(startTheme);
            ColliderAudit.Run(world);

            var hud = gameObject.AddComponent<PlaceHud>();
            hud.player = player.transform;
            hud.rig = rig;
            hud.body = body;
            DemoAutopilot.MaybeStart(gameObject);
        }

        void OnDestroy() { terrain?.Unhook(); }
    }
}
