using UnityEditor;
using UnityEngine;

namespace Elsewhere.EditorTools
{
    /// <summary>
    /// How Unity stores Elsewhere's sound files (made by tools/sound): music streams from disk so a long piece
    /// costs almost no memory, background beds stay compressed, short sounds are unpacked so they play at once.
    /// </summary>
    public class SoundImport : AssetPostprocessor
    {
        void OnPreprocessAudio()
        {
            string p = assetPath.Replace('\\', '/');
            if (!p.Contains("Assets/Elsewhere/Resources/")) return;
            var im = (AudioImporter)assetImporter;
            var s = im.defaultSampleSettings;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = 0.7f;
            s.loadType = p.Contains("/Music/") ? AudioClipLoadType.Streaming : p.Contains("/Ambience/") ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
            im.defaultSampleSettings = s;
        }
    }
}
