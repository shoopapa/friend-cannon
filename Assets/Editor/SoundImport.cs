using System.IO; using UnityEditor; using UnityEngine;
class SoundImport : AssetPostprocessor {
    public override uint GetVersion() => 1;
    void OnPreprocessAudio() { if (!assetPath.Contains("/Resources/Sfx/")) return; var a = (AudioImporter)assetImporter; bool big = new FileInfo(assetPath).Length > 180000 || assetPath.EndsWith(".ogg"); var s = a.defaultSampleSettings; s.loadType = big ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad; s.compressionFormat = big ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM; s.quality = .55f; s.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate; s.preloadAudioData = true; a.defaultSampleSettings = s; }
}
