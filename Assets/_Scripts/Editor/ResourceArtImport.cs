using UnityEditor;
using UnityEngine;

// Dibujos que el juego carga por código desde Resources (helado, equilibrio, rampa y profundidad): se importan solos
// sin deformar, sin repetir los bordes y comprimidos con buena calidad.
public class ResourceArtImport : AssetPostprocessor
{
    static readonly string[] Folders = { "Assets/Resources/Helado/", "Assets/Resources/Pinguino/", "Assets/Resources/Profundidad/", "Assets/Resources/Menu/", "Assets/Resources/Mochila/", "Assets/Resources/NpcRespirar/", "Assets/Resources/Carteles/", "Assets/Resources/Analise/", "Assets/Resources/Opcoes/", "Assets/Resources/Cientista/", "Assets/Resources/Hud/", "Assets/Resources/Comando/", "Assets/Resources/Creditos/" };

    private void OnPreprocessTexture()
    {
        if (!System.Array.Exists(Folders, f => assetPath.StartsWith(f))) return;
        var imp = (TextureImporter)assetImporter;
        imp.textureType = TextureImporterType.Default;
        if (assetPath.StartsWith("Assets/Resources/Creditos/")) imp.maxTextureSize = 4096;   // dibujo muy alto
        imp.npotScale = TextureImporterNPOTScale.None;
        imp.mipmapEnabled = assetPath.StartsWith("Assets/Resources/Comando/");   // los botones se ven muy pequeños
        imp.alphaIsTransparency = true;
        imp.wrapMode = TextureWrapMode.Clamp;
        imp.filterMode = FilterMode.Bilinear;
        imp.textureCompression = TextureImporterCompression.CompressedHQ;
    }
}