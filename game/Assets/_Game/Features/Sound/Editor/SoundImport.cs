using UnityEditor;
using UnityEngine;

namespace GD.Features.Sound.Editor
{
    /// <summary>How Unity packs the game's sounds: small (they are dull, so little is lost) and unpacked when loaded, so a short sound starts at once.</summary>
    public sealed class SoundImport : AssetPostprocessor
    {
        const string Folder = "Assets/_Game/Features/Sound/";
        const float Quality = .5f;

        void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith(Folder, System.StringComparison.Ordinal)) return;
            var importer = (AudioImporter)assetImporter;
            var s = importer.defaultSampleSettings;
            s.loadType = AudioClipLoadType.DecompressOnLoad;
            s.compressionFormat = AudioCompressionFormat.Vorbis;   // the web build makes AAC of it
            s.quality = Quality;
            s.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            s.preloadAudioData = true;
            importer.defaultSampleSettings = s;
        }
    }
}
