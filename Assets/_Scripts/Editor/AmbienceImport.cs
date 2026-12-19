using UnityEditor;
using UnityEngine;

// Los sonidos de ambiente son largos: se leen del disco mientras suenan (Streaming) y comprimidos,
// para que no ocupen memoria ni engorden la build. Solo la primera vez que se importan.
public class AmbienceImport : AssetPostprocessor
{
    private void OnPreprocessAudio()
    {
        AudioImporter importer = (AudioImporter)assetImporter;
        bool longSound = assetPath.StartsWith("Assets/Resources/Ambiente/") || assetPath.StartsWith("Assets/Resources/Sonidos/Largos/")
                         || assetPath.StartsWith("Assets/Resources/Musica/");
        if (!longSound || !importer.importSettingsMissing) return;
        AudioImporterSampleSettings s = importer.defaultSampleSettings;
        s.loadType = AudioClipLoadType.Streaming;
        s.compressionFormat = AudioCompressionFormat.Vorbis;
        s.quality = 0.6f;
        importer.defaultSampleSettings = s;
    }
}
