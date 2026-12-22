using UnityEngine;

namespace Elsewhere.Realms.DrownedCathedral
{
    /// <summary>
    /// Controls the Hidden Crypt entrance tucked behind the east apse organ pipes
    /// and the Cantor's Tuning Fork reliquary resting on the subterranean sarcophagus.
    /// </summary>
    public class DrownedCryptSeal : MonoBehaviour
    {
        public Transform slidingDoorSlab;
        public Vector3 doorClosedLocalPos;
        public Vector3 doorOpenLocalPos;
        public MeshRenderer[] sigilLenses;
        public Light sealLight;
        public Transform relicCrystal;
        public Light relicLight;

        public bool IsUnlocked { get; private set; }
        public bool IsDoorOpen { get; private set; }
        public bool IsRelicClaimed { get; private set; }

        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        float openProgress;
        MaterialPropertyBlock propBlock;
        Vector3 relicBasePos;

        void Awake()
        {
            propBlock = new MaterialPropertyBlock();
            if (slidingDoorSlab != null && doorClosedLocalPos == Vector3.zero && doorOpenLocalPos == Vector3.zero)
            {
                doorClosedLocalPos = slidingDoorSlab.localPosition;
                doorOpenLocalPos = doorClosedLocalPos + new Vector3(0f, 3.6f, 0f);
            }
            if (relicCrystal != null)
                relicBasePos = relicCrystal.localPosition;
        }

        public void SetAttunedCount(int attunedCount)
        {
            if (sigilLenses != null)
            {
                for (int i = 0; i < sigilLenses.Length; i++)
                {
                    if (sigilLenses[i] == null) continue;
                    bool lit = i < attunedCount;
                    sigilLenses[i].GetPropertyBlock(propBlock);
                    propBlock.SetColor(EmissionId, lit ? DrownedPalette.BiolumeTeal * 2.6f : DrownedPalette.DeepAmethyst * 0.25f);
                    sigilLenses[i].SetPropertyBlock(propBlock);
                }
            }

            if (attunedCount >= 3)
                IsUnlocked = true;
        }

        public void OpenCrypt(DrownedAudio audio)
        {
            if (IsDoorOpen) return;
            IsUnlocked = true;
            IsDoorOpen = true;
            if (audio != null) audio.PlayCryptOpen();
        }

        public bool ClaimRelic(DrownedAudio audio)
        {
            if (IsRelicClaimed) return false;
            IsRelicClaimed = true;
            if (relicCrystal != null) relicCrystal.gameObject.SetActive(false);
            if (relicLight != null) relicLight.intensity = 0.6f;
            if (audio != null) audio.PlayCrescendo();
            return true;
        }

        void Update()
        {
            if (slidingDoorSlab != null)
            {
                float target = IsDoorOpen ? 1f : 0f;
                openProgress = Mathf.MoveTowards(openProgress, target, Time.deltaTime * 0.42f);
                float eased = openProgress * openProgress * (3f - 2f * openProgress);
                slidingDoorSlab.localPosition = Vector3.Lerp(doorClosedLocalPos, doorOpenLocalPos, eased);
            }

            if (sealLight != null)
            {
                float pulse = 0.85f + 0.15f * Mathf.Sin(Time.time * 2.1f);
                sealLight.color = IsDoorOpen ? DrownedPalette.BiolumeTeal : (IsUnlocked ? DrownedPalette.ChimeGold : DrownedPalette.DeepAmethyst);
                sealLight.intensity = (IsDoorOpen ? 3.2f : (IsUnlocked ? 2.8f : 1.1f)) * pulse;
            }

            if (relicCrystal != null && !IsRelicClaimed)
            {
                relicCrystal.localPosition = relicBasePos + Vector3.up * (Mathf.Sin(Time.time * 2.2f) * 0.14f);
                relicCrystal.Rotate(Vector3.up, 38f * Time.deltaTime, Space.Self);
            }
        }
    }
}
