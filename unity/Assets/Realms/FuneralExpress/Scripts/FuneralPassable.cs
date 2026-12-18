using UnityEngine;

namespace Elsewhere.FuneralExpress
{
    /// <summary>
    /// Marks non-solid ornamental, atmospheric, or distant scrolling meshes inside Funeral Express
    /// prefabs cleanly in its own dedicated .cs file so Unity Prefab serialization always resolves
    /// its MonoScript GUID without missing-script warnings. Bridged to Elsewhere.Passable at runtime.
    /// </summary>
    public class FuneralPassable : MonoBehaviour
    {
        public string why = "";
    }
}
