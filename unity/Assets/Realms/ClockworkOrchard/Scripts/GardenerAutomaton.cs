using UnityEngine;

namespace Elsewhere.Realms.ClockworkOrchard
{
    /// <summary>
    /// Vesper-IX, The Gardener Automaton of The Clockwork Orchard.
    /// A sculpted brass-and-porcelain caretaker with a domed glass bonsai head,
    /// ticking chest pendulum, shoulder gears, and animated pruning shears who gives
    /// one complete multi-stage quest: "The Thirteenth Second".
    /// </summary>
    public class GardenerAutomaton : MonoBehaviour
    {
        public enum QuestState
        {
            NotStarted,
            Active,
            ReadyToTurnIn,
            Completed
        }

        [Header("Articulated Parts")]
        public Transform headDome;
        public Transform leftShoulderGear;
        public Transform rightShoulderGear;
        public Transform shearsArm;
        public Transform chestPendulum;
        public Transform questBeacon;
        public Light chestLight;

        public float interactRadius = 4.8f;

        public QuestState State { get; private set; } = QuestState.NotStarted;
        public int MainspringsCollected { get; private set; }
        public string ActiveDialogue { get; private set; } = "";
        public float DialogueTimer { get; private set; }

        Quaternion headBaseRot;
        Quaternion shearsBaseRot;

        void Awake()
        {
            if (headDome != null) headBaseRot = headDome.localRotation;
            if (shearsArm != null) shearsBaseRot = shearsArm.localRotation;
        }

        public void TickVisuals(Transform player, float dt)
        {
            if (DialogueTimer > 0f)
            {
                DialogueTimer -= dt;
                if (DialogueTimer <= 0f) ActiveDialogue = "";
            }

            float t = Time.time;

            // Ticking shoulder gears and chest pendulum
            if (leftShoulderGear != null) leftShoulderGear.Rotate(Vector3.forward, 26f * dt, Space.Self);
            if (rightShoulderGear != null) rightShoulderGear.Rotate(Vector3.forward, -26f * dt, Space.Self);
            if (chestPendulum != null) chestPendulum.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 3.1415f) * 16f);

            // Gentle snipping gesture with the brass pruning shears
            if (shearsArm != null)
            {
                float snip = Mathf.Sin(t * 1.6f) * 8f;
                shearsArm.localRotation = shearsBaseRot * Quaternion.Euler(snip, 0f, 0f);
            }

            // Glass-domed bonsai head gently tracks the Warlock when nearby
            if (headDome != null)
            {
                Quaternion targetRot = headBaseRot * Quaternion.Euler(Mathf.Sin(t * 0.8f) * 4f, Mathf.Sin(t * 0.55f) * 10f, 0f);
                if (player != null && Vector3.Distance(player.position, transform.position) < 12f)
                {
                    Vector3 localLook = transform.InverseTransformPoint(player.position + Vector3.up * 1.4f);
                    localLook.y = Mathf.Clamp(localLook.y - 1.6f, -0.8f, 0.8f);
                    if (localLook.sqrMagnitude > 0.01f)
                        targetRot = Quaternion.LookRotation(localLook.normalized, Vector3.up);
                }
                headDome.localRotation = Quaternion.Slerp(headDome.localRotation, targetRot, 1f - Mathf.Exp(-4f * dt));
            }

            // Floating quest beacon rotates above Vesper-IX until completed
            if (questBeacon != null)
            {
                questBeacon.gameObject.SetActive(State != QuestState.Completed);
                questBeacon.Rotate(Vector3.up, 72f * dt, Space.World);
                questBeacon.localPosition = new Vector3(0f, 2.85f + Mathf.Sin(t * 2.4f) * 0.14f, 0f);
            }

            if (chestLight != null)
            {
                chestLight.color = State == QuestState.Completed ? ClockworkPalette.SunsetGold : ClockworkPalette.OpalCyan;
                chestLight.intensity = 2.1f + 0.35f * Mathf.Sin(t * 3.0f);
            }
        }

        public string GetPrompt()
        {
            switch (State)
            {
                case QuestState.NotStarted:
                    return "[E / X] Speak to Vesper-IX, the Gardener Automaton (Quest Available)";
                case QuestState.Active:
                    return $"[E / X] Speak to Vesper-IX (The Thirteenth Second: {MainspringsCollected}/3 Mainsprings)";
                case QuestState.ReadyToTurnIn:
                    return "[E / X] Deliver the 3 Ripened Mainsprings to Vesper-IX";
                default:
                    return "[E / X] Converse with Vesper-IX in the Golden Hour";
            }
        }

        public string GetQuestTrackerLine()
        {
            switch (State)
            {
                case QuestState.NotStarted:
                    return "Speak with Vesper-IX at the brass gazebo to receive a quest";
                case QuestState.Active:
                    return $"Quest [The Thirteenth Second]: Gather 3 Ripened Mainspring Watch-Fruits ({MainspringsCollected}/3)";
                case QuestState.ReadyToTurnIn:
                    return "Quest [The Thirteenth Second]: Return the 3 Mainsprings to Vesper-IX at the gazebo";
                default:
                    return "Quest Complete: The Thirteenth Second — Golden Hour Bloom (2x Nectar)";
            }
        }

        public bool Interact(ClockworkAudio audio, out bool justCompletedQuest)
        {
            justCompletedQuest = false;
            if (audio != null) audio.PlayGardenerChime();

            switch (State)
            {
                case QuestState.NotStarted:
                    State = MainspringsCollected >= 3 ? QuestState.ReadyToTurnIn : QuestState.Active;
                    Say("Vesper-IX chimes softly: \"Ah, a warlock with unhurried footsteps! Listen — our horizon sun slips behind by a thirteenth second each evening. Three ancient Meridian trees hold Ripened Pocket-Watch Mainsprings: the Dawn-Bent Pear, Noon-Crowned Fig, and Dusk-Weeping Plum. Bring me all three (or let your astrolabe gather them) so I may rewind the sunset.\"", 10.5f);
                    return true;

                case QuestState.Active:
                    Say($"Vesper-IX tilts its glass bonsai crown: \"You carry {MainspringsCollected} of 3 Ripened Mainsprings. Look for the tall golden-opal light plumes beneath the Dawn-Bent Pear, Noon-Crowned Fig, and Dusk-Weeping Plum.\"", 7.5f);
                    return true;

                case QuestState.ReadyToTurnIn:
                    State = QuestState.Completed;
                    justCompletedQuest = true;
                    Say("Vesper-IX winds the mainsprings into its brass sternum with a resonant chord: \"Tick... and bloom! The thirteenth second is mended. Watch the orchard open its faces to the Golden Hour — your Chronos-Nectar harvest now runs double!\"", 10.0f);
                    return true;

                default:
                    Say("Vesper-IX trims a ticking copper twig: \"Every pocket-watch blossom keeps honest dusk now. Rest beneath the brass canopy as long as you wish, warlock.\"", 6.5f);
                    return true;
            }
        }

        public void RegisterMainspring(string springName)
        {
            MainspringsCollected = Mathf.Min(3, MainspringsCollected + 1);
            if (State == QuestState.NotStarted)
                State = QuestState.Active;
            if (MainspringsCollected >= 3 && State == QuestState.Active)
                State = QuestState.ReadyToTurnIn;

            Say(MainspringsCollected >= 3
                ? $"Gathered {springName} (3/3)! Return to Vesper-IX at the Conservatory Gazebo to wind the horizon."
                : $"Gathered Ripened Mainspring: {springName} ({MainspringsCollected}/3).", 5.0f);
        }

        void Say(string text, float seconds)
        {
            ActiveDialogue = text;
            DialogueTimer = seconds;
        }
    }
}
