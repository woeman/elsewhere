using UnityEngine;

namespace Elsewhere
{
    /// <summary>
    /// A plain AudioSource on its own child object. A GameObject whose script makes sound in
    /// OnAudioFilterRead must have exactly one AudioSource, or Unity logs "multiple AudioSources" and the
    /// filter may run on the wrong source; one-shot and music sources go on children instead.
    /// </summary>
    public static class ChildAudio
    {
        public static AudioSource Make(Component owner, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(owner.transform, false);
            return go.AddComponent<AudioSource>();
        }
    }
}
