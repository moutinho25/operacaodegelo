using System.IO;
using UnityEditor;
using UnityEngine;

// Menú: Degelo → Crear plataforma que se cae
// Crea una plataforma greybox (rectángulo blanco azulado) en el centro de la vista Scene, en la capa Escenario,
// con BoxCollider2D y FallingPlatform. Para ponerle arte: cambiar el Sprite del SpriteRenderer y ajustar el collider.
public static class FallingPlatformMenu
{
    const string SpritePath = "Assets/_Sprites/Greybox/Blanco.png";

    [MenuItem("Degelo/Crear plataforma que se cae (cubo gris)")]
    private static void Create()
    {
        var go = new GameObject("Plataforma que se cae");
        Undo.RegisterCreatedObjectUndo(go, "Crear plataforma que se cae");

        SceneView view = SceneView.lastActiveSceneView;
        Vector3 pos = view != null ? view.pivot : Vector3.zero;
        go.transform.position = new Vector3(pos.x, pos.y, 0f);
        go.transform.localScale = new Vector3(3f, 0.5f, 1f);

        int layer = LayerMask.NameToLayer("Escenario");
        if (layer >= 0) go.layer = layer;
        else Debug.LogWarning("No existe la capa \"Escenario\": pon la plataforma en una capa de Solid Layers del jugador.");

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = WhiteSprite();
        sr.color = new Color(0.75f, 0.85f, 0.95f);
        sr.sortingOrder = 5;

        go.AddComponent<BoxCollider2D>();
        go.AddComponent<FallingPlatform>();

        Selection.activeGameObject = go;
        EditorGUIUtility.PingObject(go);
    }

    // Menú: Degelo → Crear cubo de aterrizaje seguro (caer encima no mata)
    [MenuItem("Degelo/Crear cubo de aterrizaje seguro")]
    private static void CreateSafeCube()
    {
        var go = new GameObject("Cubo aterrizaje seguro");
        Undo.RegisterCreatedObjectUndo(go, "Crear cubo de aterrizaje seguro");

        SceneView view = SceneView.lastActiveSceneView;
        Vector3 pos = view != null ? view.pivot : Vector3.zero;
        go.transform.position = new Vector3(pos.x, pos.y, 0f);
        go.transform.localScale = new Vector3(2f, 2f, 1f);

        int layer = LayerMask.NameToLayer("Escenario");
        if (layer >= 0) go.layer = layer;

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = WhiteSprite();
        sr.color = new Color(0.6f, 0.95f, 0.65f);
        sr.sortingOrder = 5;

        go.AddComponent<BoxCollider2D>();
        go.AddComponent<SafeLanding>();
        Selection.activeGameObject = go;
    }

    // Cuadrado blanco de 1×1 unidades (se crea una vez)
    private static Sprite WhiteSprite()
    {
        if (!File.Exists(SpritePath))
        {
            Directory.CreateDirectory(Path.GetDirectoryName(SpritePath));
            var tex = new Texture2D(4, 4);
            var pixels = new Color32[16];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(255, 255, 255, 255);
            tex.SetPixels32(pixels);
            File.WriteAllBytes(SpritePath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(SpritePath);

            var importer = (TextureImporter)AssetImporter.GetAtPath(SpritePath);
            importer.textureType = TextureImporterType.Sprite;
            importer.spritePixelsPerUnit = 4;
            importer.filterMode = FilterMode.Point;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(SpritePath);
    }
}
