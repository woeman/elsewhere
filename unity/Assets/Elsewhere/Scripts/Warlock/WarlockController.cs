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
        /// <summary>Jumps taken since last on the ground (0 to maxJumps).</summary>
        public int JumpsUsed => jumpsUsed;

        void Awake()
        {
            cc = GetComponent<CharacterController>();
            cc.height = 1.8f; cc.radius = 0.35f; cc.center = new Vector3(0, 0.9f, 0);
            cc.slopeLimit = 55f; cc.stepOffset = 0.5f; cc.skinWidth = 0.04f;
            gameObject.layer = 2; // Ignore Raycast: the camera and fireballs look past the warlock
            model = PlaceholderWarlock.Make(transform);
        }

        public void SetFirstPerson(bool on) { if (model) model.SetActive(!on); }

        public void Teleport(Vector3 p)
        {
            cc.enabled = false;
            transform.position = p;
            cc.enabled = true;
            velocity = Vector3.zero;
            Gliding = false;
        }

        void Update()
        {
            WarlockInput.Poll();
            if (WarlockInput.ClickedGame) Cursor.lockState = CursorLockMode.Locked;
            if (WarlockInput.UnlockMouse) Cursor.lockState = CursorLockMode.None;
            if (WarlockInput.CycleTheme) Look.Next();
            if (WarlockInput.Home || transform.position.y < -30f) Teleport(home);

            float yaw = cam ? cam.yaw : 0f;
            var fwd = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
            var right = Quaternion.Euler(0, yaw, 0) * Vector3.right;
            var wish = fwd * WarlockInput.Move.y + right * WarlockInput.Move.x;
            float speed = WarlockInput.Run ? run : walk;
            Vector3 horizontal = wish * speed;

            Swimming = transform.position.y < HavenIsle.SeaLevel - 1.05f;
            bool grounded = cc.isGrounded;
            if (grounded || Swimming) jumpsUsed = 0;
            bool wasGliding = Gliding;
            Gliding = false;

            if (Swimming)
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

            var move = horizontal + Vector3.up * velocity.y;
            cc.Move(move * Time.deltaTime);
            var facing = new Vector3(horizontal.x, 0f, horizontal.z);
            if (facing.sqrMagnitude > 0.01f && (!cam || cam.view != View.FirstPerson))
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(facing), 12f * Time.deltaTime);
            else if (cam && cam.view == View.FirstPerson)
                transform.rotation = Quaternion.Euler(0, yaw, 0);

            if (WarlockInput.Fire) CastFireball();
        }

        void CastFireball()
        {
            Vector3 dir = cam ? cam.transform.forward : transform.forward;
            Vector3 start = transform.position + Vector3.up * 1.4f + transform.forward * 0.6f;
            Fireball.Cast(start, dir);
        }
    }
}
