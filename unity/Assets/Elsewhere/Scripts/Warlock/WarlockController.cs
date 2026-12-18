using UnityEngine;

namespace Elsewhere
{
    /// <summary>
    /// The warlock's body: a CharacterController, so the warlock can never pass through
    /// anything with a collider. Walk, run, jump, a short levitation, swimming, a respawn
    /// if they fall off the world, and a fireball.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class WarlockController : MonoBehaviour
    {
        public WarlockCamera cam;
        public Vector3 home;
        public float walk = 4.2f, run = 8.5f, jump = 6.2f, gravity = -18f, levitateFor = 1.5f;

        CharacterController cc;
        Vector3 velocity;
        float levitateLeft;
        GameObject model;

        public bool Swimming { get; private set; }
        public bool Levitating { get; private set; }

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

            Swimming = transform.position.y < HavenIsle.SeaLevel - 1.05f;
            bool grounded = cc.isGrounded;
            if (grounded) levitateLeft = levitateFor;

            if (Swimming)
            {
                speed *= 0.55f;
                velocity.y = Mathf.MoveTowards(velocity.y, WarlockInput.JumpHeld ? 2.5f : 1.2f, 6f * Time.deltaTime);
            }
            else if (grounded)
            {
                velocity.y = -2f;
                if (WarlockInput.JumpPressed) velocity.y = jump;
            }
            else
            {
                Levitating = WarlockInput.JumpHeld && velocity.y < 0.5f && levitateLeft > 0f;
                if (Levitating) { levitateLeft -= Time.deltaTime; velocity.y = Mathf.MoveTowards(velocity.y, 0.6f, 20f * Time.deltaTime); }
                else velocity.y += gravity * Time.deltaTime;
            }

            var move = wish * speed + Vector3.up * velocity.y;
            cc.Move(move * Time.deltaTime);
            if (wish.sqrMagnitude > 0.01f && (!cam || cam.view != View.FirstPerson))
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(wish), 12f * Time.deltaTime);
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
