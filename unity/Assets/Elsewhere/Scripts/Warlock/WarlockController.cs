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
        /// <summary>Jumps before landing again: the one off the ground plus four in the air (a quintuple jump). The Orrery's ember adds two.</summary>
        public int maxJumps = 5;
        /// <summary>Gliding: how fast the warlock sinks and how fast they fly forward while jump is held.</summary>
        public float glideSink = 2.2f, glideSpeed = 13f, glideTurn = 2.5f;

        CharacterController cc;
        Vector3 velocity;
        Vector3 glideDir;
        int jumpsUsed;
        /// <summary>The visible character (The Commuter, The Committee, ...), swapped independently of the body.</summary>
        public WarlockAppearance Appearance { get; private set; }
        Vector3 lastPos, actualVelocity;
        bool wasGrounded = true;
        float lastVy, signatureCooldown, faceAim;
        bool airJumpedThisFrame;
        /// <summary>How fast he is really moving over the ground (m/s), for things that react to him.</summary>
        public float Speed => new Vector2(actualVelocity.x, actualVelocity.z).magnitude;

        public bool Swimming { get; private set; }
        public bool Gliding { get; private set; }
        /// <summary>Flying with the wings (F / B toggles).</summary>
        public bool Flying { get; private set; }
        /// <summary>The spaceship or longship he is aboard, or null.</summary>
        public IRide Riding { get; private set; }
        public float flySpeed = 16f, flyBoost = 38f, flyClimb = 10f;

        float flyTime;
        /// <summary>Jumps taken since last on the ground (0 to maxJumps).</summary>
        public int JumpsUsed => jumpsUsed;

        /// <summary>The warlock in play, for things that react to him (fairies, folk).</summary>
        public static WarlockController Current;

        void Awake()
        {
            Current = this;
            cc = GetComponent<CharacterController>();
            // One shared capsule for every look: the giant feet, robes and planets are visual only,
            // so nothing snags on scenery and every character handles the same.
            cc.height = 1.8f; cc.radius = 0.4f; cc.center = new Vector3(0, 0.9f, 0);
            cc.slopeLimit = 55f; cc.stepOffset = 0.5f; cc.skinWidth = 0.04f;
            gameObject.layer = 2; // Ignore Raycast: the camera and fireballs look past the warlock
            Appearance = gameObject.AddComponent<WarlockAppearance>();
            Appearance.Init();
            lastPos = transform.position;
            TakeGifts();
        }

        /// <summary>Wing upgrades from the embers he has found (Embers.cs). Called again when he finds one.</summary>
        public void TakeGifts()
        {
            maxJumps = Embers.Jumps;
            glideSink = Embers.GlideSink; glideSpeed = Embers.GlideSpeed;
            flyBoost = Embers.FlyBoost; flyClimb = Embers.FlyClimb;
        }

        WarlockWings wings => Appearance ? Appearance.Wings : null;

        public void SetFirstPerson(bool on) { if (Appearance) Appearance.SetVisible(!on); }

        public void Teleport(Vector3 p)
        {
            cc.enabled = false;
            transform.position = p;
            lastPos = p;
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
            if (Appearance) Appearance.SetVisible(ship.Seat != null && (!cam || cam.view != View.FirstPerson));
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
            if (Appearance) Appearance.SetVisible(!cam || cam.view != View.FirstPerson);
            if (cam) cam.Follow(transform, 6f, 1.6f);
        }

        void Update()
        {
            WarlockInput.Poll();
            if (WarlockInput.ClickedGame) Cursor.lockState = CursorLockMode.Locked;
            if (WarlockInput.UnlockMouse) Cursor.lockState = CursorLockMode.None;
            if (WarlockInput.CycleTheme) Look.Next();
            if (Appearance)
            {
                if (WarlockInput.NextCharacter) Appearance.Cycle(1);
                if (WarlockInput.PrevCharacter) Appearance.Cycle(-1);
                if (WarlockInput.ToggleDetail) Appearance.ToggleDetail();
            }
            signatureCooldown -= Time.deltaTime;
            faceAim -= Time.deltaTime;
            airJumpedThisFrame = false;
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
                Animate(true);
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
                velocity.y = Mathf.MoveTowards(velocity.y, up, 2f * flyClimb * Time.deltaTime);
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
                // Walking off a ledge spends the ground jump, so maxJumps is always the most.
                if (jumpsUsed == 0) jumpsUsed = 1;
                if (WarlockInput.JumpPressed && jumpsUsed < maxJumps)
                {
                    jumpsUsed++;
                    velocity.y = airJump;
                    AirJumpPuff.Make(transform.position, jumpsUsed);
                    airJumpedThisFrame = true;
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
            // While a spell is being cast he turns to face where the camera aims.
            if (faceAim > 0f && cam && cam.view != View.FirstPerson)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0, yaw, 0), 18f * Time.deltaTime);
            else if (facing.sqrMagnitude > 0.01f && (!cam || cam.view != View.FirstPerson))
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(facing), 12f * Time.deltaTime);
            else if (cam && cam.view == View.FirstPerson)
                transform.rotation = Quaternion.Euler(0, yaw, 0);

            if (WarlockInput.Fire) { if (PracticeRange.HasBow) ShootArrow(); else CastFireball(); }
            if (WarlockInput.Signature) CastSignature();
            Animate(false);
        }

        /// <summary>Right click / RB: the character's own spell, released on the Cast clip's frame 34.</summary>
        void CastSignature()
        {
            if (signatureCooldown > 0f) return;
            var look = Appearance ? Appearance.Active : null;
            if (look == null) { CastFireball(); signatureCooldown = 0.3f; return; }   // the frog stand-in has no signature spell
            if (look.TryCast(w => SignatureSpells.Release(w, AimDirection(w.SpellHead()))))
            {
                signatureCooldown = SignatureSpells.Cooldown;
                faceAim = 0.75f;
            }
        }

        /// <summary>Where spells go: to whatever is in the middle of the view (the camera's crosshair),
        /// from where the spell starts. Aiming from the hand along the camera's own forward would send
        /// spells into the ground a few metres ahead, because the camera sits above and behind him.</summary>
        public Vector3 AimDirection(Vector3 from)
        {
            if (DemoAutopilot.AimAt.HasValue)
            {
                Vector3 a = (DemoAutopilot.AimAt.Value - from).normalized;
                if (!cam || Vector3.Dot(a, cam.transform.forward) > 0.1f) return a;   // never back past the camera
            }
            if (!cam) return transform.forward;
            // In the top-down and isometric views, aim level along the warlock's facing instead.
            if (cam.view == View.TopDown || cam.view == View.Isometric) { var f = transform.forward; f.y = 0.03f; return f.normalized; }
            Vector3 o = cam.transform.position, fwd = cam.transform.forward;
            // The third-person camera looks AT the warlock, so the middle of the screen is mostly him and
            // the ground at his feet. Take what the crosshair sees only when it is well past him; otherwise
            // throw out along the view, a little higher than the camera looks (it sits above him).
            float skip = Mathf.Max(0f, Vector3.Dot(transform.position + Vector3.up * 1.2f - o, fwd));
            if (Physics.Raycast(o + fwd * (skip + 1f), fwd, out var hit, 250f, ~(1 << 2), QueryTriggerInteraction.Ignore))
            {
                Vector3 d = hit.point - from;
                Vector3 off = hit.point - transform.position; off.y = 0f;
                // Anything the crosshair finds a few metres beyond him (a dummy, a barrel, the far bank) is the target.
                if (off.magnitude > 4f && Vector3.Dot(d, fwd) > 0f && d.y > -0.6f * d.magnitude) return d.normalized;
            }
            else if (fwd.y > -0.1f) return ((o + fwd * 250f) - from).normalized;
            Vector3 flat = new Vector3(fwd.x, 0f, fwd.z);
            if (flat.sqrMagnitude < 0.0001f) flat = transform.forward;
            flat.Normalize();
            float pitch = Mathf.Asin(Mathf.Clamp(fwd.y, -1f, 1f)) * Mathf.Rad2Deg;   // negative = looking down
            float elev = Mathf.Clamp(pitch + 6f, -12f, 50f);
            return (flat * Mathf.Cos(elev * Mathf.Deg2Rad) + Vector3.up * Mathf.Sin(elev * Mathf.Deg2Rad)).normalized;
        }

        public Vector3 AimDirection() => AimDirection(transform.position + Vector3.up * 1.4f + transform.forward * 0.6f);

        /// <summary>Tells the visible character what the body did this frame.</summary>
        void Animate(bool riding)
        {
            float dt = Mathf.Max(Time.deltaTime, 0.0001f);
            actualVelocity = riding ? Vector3.zero : (transform.position - lastPos) / dt;
            if (actualVelocity.sqrMagnitude > 3600f) actualVelocity = Vector3.zero;   // a teleport, not a sprint
            lastPos = transform.position;
            bool grounded = !riding && cc.enabled && cc.isGrounded;
            var m = new WarlockMotion
            {
                velocity = new Vector3(actualVelocity.x, velocity.y, actualVelocity.z),
                grounded = grounded || riding,
                gliding = Gliding, flying = Flying, swimming = Swimming, riding = riding,
                firstPerson = cam && cam.view == View.FirstPerson,
                jumpsUsed = jumpsUsed, airJumped = airJumpedThisFrame,
                landedSpeed = grounded && !wasGrounded ? Mathf.Max(0f, -lastVy) : 0f,
            };
            wasGrounded = grounded || Swimming;
            lastVy = velocity.y;
            if (Appearance && Appearance.Active) Appearance.Active.Drive(m);
        }

        /// <summary>Running into loose things (buckets, bales, barrels) knocks them flying.</summary>
        void OnControllerColliderHit(ControllerColliderHit hit)
        {
            var rb = hit.collider.attachedRigidbody;
            if (rb == null || rb.isKinematic) return;
            Vector3 push = hit.moveDirection; push.y = Mathf.Max(push.y, 0.25f);
            float speed = Mathf.Max(Speed, 2f);
            rb.AddForceAtPosition(push.normalized * speed * Mathf.Clamp(30f / rb.mass, 0.3f, 4f), hit.point, ForceMode.VelocityChange);
        }

        void CastFireball()
        {
            Vector3 dir = cam ? cam.transform.forward : transform.forward;
            Vector3 start = transform.position + Vector3.up * 1.4f + transform.forward * 0.6f;
            PracticeRange.SpellCast(transform.position);
            Fireball.Cast(start, AimDirection());
        }

        void ShootArrow()
        {
            Vector3 dir = cam ? cam.transform.forward : transform.forward;
            Vector3 start = transform.position + Vector3.up * 1.45f + transform.forward * 0.5f;
            PracticeRange.Shoot(start, dir + Vector3.up * 0.015f);
        }
    }
}
