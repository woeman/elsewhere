using UnityEngine;

namespace Elsewhere
{
    /// <summary>
    /// The warlock's body: a CharacterController, so the warlock can never pass through
    /// anything with a collider. Walk, run, jump up to five times, glide, swim, a respawn
    /// if they fall off the world, and a fireball.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class WarlockController : MonoBehaviour
    {
        public WarlockCamera cam;
        public Vector3 home;
        public float walk = 6.5f, run = 15f, jump = 9.5f, airJump = 8.5f, gravity = -18f;
        /// <summary>Jumps before landing again: the one off the ground plus four in the air (a quintuple jump).</summary>
        public int maxJumps = 5;
        /// <summary>Gliding: how fast the warlock sinks and how fast they fly forward while jump is held.</summary>
        public float glideSink = 2.2f, glideSpeed = 13f, glideTurn = 2.5f;

        CharacterController cc;
        Vector3 velocity;
        Vector3 glideDir;
        int jumpsUsed;
        GameObject model;

        public bool Swimming { get; private set; }
        public bool Gliding { get; private set; }
        /// <summary>Flying with the wings (F / B toggles).</summary>
        public bool Flying { get; private set; }
        /// <summary>The spaceship or longship he is aboard, or null.</summary>
        public IRide Riding { get; private set; }
        public float flySpeed = 16f, flyBoost = 38f, flyClimb = 10f;
        WarlockWings wings;
        float flyTime;
        /// <summary>Jumps taken since last on the ground (0 to maxJumps).</summary>
        public int JumpsUsed => jumpsUsed;

        /// <summary>The warlock in play, for things that react to him (fairies, folk).</summary>
        public static WarlockController Current;

        void Awake()
        {
            Current = this;
            cc = GetComponent<CharacterController>();
            cc.height = 1.8f; cc.radius = 0.35f; cc.center = new Vector3(0, 0.9f, 0);
            cc.slopeLimit = 55f; cc.stepOffset = 0.5f; cc.skinWidth = 0.04f;
            gameObject.layer = 2; // Ignore Raycast: the camera and fireballs look past the warlock
            model = MushroomWarlock.Make(transform, out wings);
        }

        public void SetFirstPerson(bool on) { if (model) model.SetActive(!on); }

        public void Teleport(Vector3 p)
        {
            cc.enabled = false;
            transform.position = p;
            cc.enabled = true;
            velocity = Vector3.zero;
            Gliding = false;
            Flying = false;
        }

        /// <summary>Climb aboard: the warlock rides inside (spaceship) or stands at his post (longship),
        /// and the camera follows the vessel.</summary>
        public void Board(IRide ship)
        {
            Riding = ship;
            Flying = Gliding = false;
            cc.enabled = false;
            if (model) model.SetActive(ship.Seat != null && (!cam || cam.view != View.FirstPerson));
            if (cam) cam.Follow(ship.transform, ship.FollowDistance, ship.FollowHeight);
            ship.Launch();
        }

        /// <summary>Step out beside the ship (it has landed on its pad).</summary>
        public void Alight(Vector3 at)
        {
            var ship = Riding;
            Riding = null;
            transform.position = at;
            cc.enabled = true;
            velocity = Vector3.zero;
            if (model) model.SetActive(!cam || cam.view != View.FirstPerson);
            if (cam) cam.Follow(transform, 6f, 1.6f);
        }

        void Update()
        {
            WarlockInput.Poll();
            if (WarlockInput.ClickedGame) Cursor.lockState = CursorLockMode.Locked;
            if (WarlockInput.UnlockMouse) Cursor.lockState = CursorLockMode.None;
            if (WarlockInput.CycleTheme) Look.Next();
            PlaceHud.Prompt = "";
            if (Riding != null)
            {
                // Aboard: the vessel does the moving; the warlock rides along inside or at his post.
                if (WarlockInput.Home) Riding.ReturnHome(this);
                else
                {
                    Riding.Drive(cam ? cam.yaw : 0f, cam ? cam.pitch : 0f, this);
                    if (Riding != null)
                    {
                        var seat = Riding.Seat;
                        if (seat) { transform.position = seat.position; transform.rotation = seat.rotation; }
                        else transform.position = Riding.transform.position;
                    }
                }
                if (wings) wings.target = 0f;
                return;
            }
            if (WarlockInput.Home || transform.position.y < -30f) Teleport(home);
            var near = Spaceship.Nearest(transform.position, 6f);
            if (near != null)
            {
                PlaceHud.Prompt = "E / X: board the spaceship";
                if (WarlockInput.Interact) { Board(near); return; }
            }
            var boat = Longship.Nearest(transform.position, 5f);
            if (boat != null)
            {
                PlaceHud.Prompt = "E / X: board the longship";
                if (WarlockInput.Interact) { Board(boat); return; }
            }
            if (PracticeRange.NearRack(transform.position))
            {
                PlaceHud.Prompt = PracticeRange.HasBow ? "E / X: put the bow back on the rack" : "E / X: take the bow";
                if (WarlockInput.Interact) PracticeRange.ToggleBow(transform);
            }

            float yaw = cam ? cam.yaw : 0f;
            var fwd = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
            var right = Quaternion.Euler(0, yaw, 0) * Vector3.right;
            var wish = fwd * WarlockInput.Move.y + right * WarlockInput.Move.x;
            float speed = WarlockInput.Run ? run : walk;
            Vector3 horizontal = wish * speed;

            Swimming = transform.position.y < HavenIsle.SeaLevel - 1.05f;
            bool grounded = cc.isGrounded;
            if (WarlockInput.FlyToggle)
            {
                Flying = !Flying;
                flyTime = 0f;
                if (Flying) velocity.y = Mathf.Max(velocity.y, 7f);
            }
            if (grounded || Swimming) jumpsUsed = 0;
            bool wasGliding = Gliding;
            Gliding = false;

            if (Flying)
            {
                // Wing flight: no gravity, WASD to fly, Space to climb, Q or Ctrl to drop, Shift for speed.
                flyTime += Time.deltaTime;
                horizontal = wish * (WarlockInput.Run ? flyBoost : flySpeed);
                float up = WarlockInput.JumpHeld ? flyClimb : WarlockInput.DownHeld ? -flyClimb : 0f;
                velocity.y = Mathf.MoveTowards(velocity.y, up, 20f * Time.deltaTime);
                // Touching down while not climbing folds the wings again.
                if (grounded && flyTime > 0.4f && !WarlockInput.JumpHeld) { Flying = false; velocity.y = -2f; }
            }
            else if (Swimming)
            {
                horizontal *= 0.55f;
                velocity.y = Mathf.MoveTowards(velocity.y, WarlockInput.JumpHeld ? 2.5f : 1.2f, 6f * Time.deltaTime);
            }
            else if (grounded)
            {
                velocity.y = -2f;
                if (WarlockInput.JumpPressed) { velocity.y = jump; jumpsUsed = 1; }
            }
            else
            {
                // Walking off a ledge spends the ground jump, so five is always the most.
                if (jumpsUsed == 0) jumpsUsed = 1;
                if (WarlockInput.JumpPressed && jumpsUsed < maxJumps)
                {
                    jumpsUsed++;
                    velocity.y = airJump;
                    AirJumpPuff.Make(transform.position, jumpsUsed);
                }

                // Glide: hold jump on the way down (or press it with no jumps left) to sink slowly
                // and sail forward, steered with the stick or WASD.
                Gliding = WarlockInput.JumpHeld && velocity.y < 0.5f;
                if (Gliding)
                {
                    if (!wasGliding)
                    {
                        var face = transform.forward; face.y = 0f;
                        glideDir = wish.sqrMagnitude > 0.01f ? wish.normalized : (face.sqrMagnitude > 0.01f ? face.normalized : fwd);
                    }
                    else if (wish.sqrMagnitude > 0.01f)
                        glideDir = Vector3.RotateTowards(glideDir, wish.normalized, glideTurn * Time.deltaTime, 0f);
                    // Pulling back on the stick slows the glide; pushing forward keeps full speed.
                    float push = wish.sqrMagnitude > 0.01f ? Mathf.Clamp01(0.4f + Vector3.Dot(glideDir, wish.normalized) * 0.6f) : 0.85f;
                    horizontal = glideDir * glideSpeed * push;
                    velocity.y = Mathf.MoveTowards(velocity.y, -glideSink, 25f * Time.deltaTime);
                }
                else velocity.y += gravity * Time.deltaTime;
            }

            if (wings) wings.target = Flying ? 1f : Gliding ? 0.8f : 0f;

            var move = horizontal + Vector3.up * velocity.y;
            cc.Move(move * Time.deltaTime);
            var facing = new Vector3(horizontal.x, 0f, horizontal.z);
            if (facing.sqrMagnitude > 0.01f && (!cam || cam.view != View.FirstPerson))
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(facing), 12f * Time.deltaTime);
            else if (cam && cam.view == View.FirstPerson)
                transform.rotation = Quaternion.Euler(0, yaw, 0);

            if (WarlockInput.Fire) { if (PracticeRange.HasBow) ShootArrow(); else CastFireball(); }
        }

        void CastFireball()
        {
            Vector3 dir = cam ? cam.transform.forward : transform.forward;
            Vector3 start = transform.position + Vector3.up * 1.4f + transform.forward * 0.6f;
            PracticeRange.SpellCast(transform.position);
            Fireball.Cast(start, dir);
        }

        void ShootArrow()
        {
            Vector3 dir = cam ? cam.transform.forward : transform.forward;
            Vector3 start = transform.position + Vector3.up * 1.45f + transform.forward * 0.5f;
            PracticeRange.Shoot(start, dir + Vector3.up * 0.015f);
        }
    }
}
