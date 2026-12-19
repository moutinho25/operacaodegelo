using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Fondo del Nivel 2 (16/12, a petición del usuario).
// Entrega: D:\operacaodegelo\fondo del nivel 2\ (1A..6B.png, 3840×2160, y "CORTAR REFERENCIA.png", 12762×10388).
// - Cada trozo se colocó midiendo por píxeles dónde cae en la referencia (todos a escala 1, sin giro).
// - La referencia del fondo es el mismo lienzo que la del escenario (nivel 2 sprites/referencia.png, 10600×10388)
//   ampliado 2162 px por la izquierda: los bordes derecho y de abajo coinciden.
// - Va en "Fondo Nivel 2", con la misma posición y escala que "Zona de reaparición (dibujo)" (100 PPU, pivote centro),
//   orden −17: detrás de las piezas (−15..−6) y delante de Fondo1/Fondo2 (−20..−30). Sin colisión y sin parallax
//   (se mueve con el escenario, como en la referencia).
// Se puede repetir: rehace el fondo desde cero. Ctrl+Z lo deshace.
// Menú: Degelo → Montar fondo del Nivel 2
public static class Nivel2FondoSetup
{
    const string ScenePath = "Assets/_Scenes/Nivel2.unity";
    const string ZoneName = "Zona de reaparición (dibujo)";
    const string RootName = "Fondo Nivel 2";
    const string Folder = "Assets/_Sprites/NIVEL 2/FONDO/";
    const int Order = -17;

    private struct Tile { public string name; public Vector2 pos; public Tile(string n, float x, float y) { name = n; pos = new Vector2(x, y); } }

    // Centro de cada trozo respecto al centro de la zona de reaparición (unidades locales)
    private static readonly Tile[] Tiles =
    {
        new Tile("1A", -51.83f, 12.03f),
        new Tile("1B", -15.73f, 12.03f),
        new Tile("1C", 17.74f, -29.08f),
        new Tile("1D", 37.29f, -29.16f),
        new Tile("2A", -51.83f, -6.45f),
        new Tile("2B", -15.73f, -5.95f),
        new Tile("2C", 17.73f, -47.14f),
        new Tile("2D", 37.30f, -47.74f),
        new Tile("3A", -51.83f, -25.43f),
        new Tile("3B", -15.72f, -25.70f),
        new Tile("3C", 17.73f, -65.42f),
        new Tile("3D", 37.31f, -67.01f),
        new Tile("4A", -51.80f, -44.06f),
        new Tile("4B", -15.73f, -45.14f),
        new Tile("4C", 17.73f, -70.31f),
        new Tile("4D", 37.30f, -70.10f),
        new Tile("5A", -51.84f, -70.17f),
        new Tile("5B", -15.72f, -63.05f),
        new Tile("6B", -15.73f, -70.14f),
    };

    [MenuItem("Degelo/Montar fondo del Nivel 2")]
    private static void Setup()
    {
        if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("Nivel 2", "Sal del modo Play primero.", "OK"); return; }
        if (EditorSceneManager.GetActiveScene().path != ScenePath)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(ScenePath);
        }
        GameObject zone = FindInScene(ZoneName);
        if (zone == null) { EditorUtility.DisplayDialog("Nivel 2", "No encuentro la zona de reaparición.", "OK"); return; }
        var zsr = zone.GetComponent<SpriteRenderer>();

        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName("Montar fondo del Nivel 2");
        GameObject old = FindInScene(RootName);
        if (old != null) Undo.DestroyObjectImmediate(old);
        var root = new GameObject(RootName);
        Undo.RegisterCreatedObjectUndo(root, RootName);
        root.transform.SetParent(zone.transform.parent, false);
        root.transform.position = zone.transform.position;
        root.transform.rotation = zone.transform.rotation;
        root.transform.localScale = zone.transform.localScale;

        int faltan = 0;
        foreach (Tile t in Tiles)
        {
            Sprite sprite = Importar(Folder + t.name + ".png");
            if (sprite == null) { faltan++; continue; }
            var go = new GameObject("Fondo " + t.name);
            go.transform.SetParent(root.transform, false);
            go.transform.localPosition = new Vector3(t.pos.x, t.pos.y, 0f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = Order;
            if (zsr != null) sr.sharedMaterial = zsr.sharedMaterial;
        }
        EditorSceneManager.MarkSceneDirty(root.scene);
        EditorSceneManager.SaveScene(root.scene);
        Selection.activeGameObject = root;
        Debug.Log($"Nivel 2: fondo montado con {Tiles.Length - faltan} trozos en '{RootName}'" + (faltan > 0 ? $" (faltan {faltan} PNG)" : "") + ". Escena guardada.");
    }

    private static Sprite Importar(string path)
    {
        AssetDatabase.ImportAsset(path);
        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp == null) { Debug.LogError("No encuentro " + path); return null; }
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.spritePixelsPerUnit = 100f;
        var s = new TextureImporterSettings();
        imp.ReadTextureSettings(s);
        s.spriteAlignment = (int)SpriteAlignment.Center;
        s.spriteMeshType = SpriteMeshType.FullRect;
        imp.SetTextureSettings(s);
        imp.maxTextureSize = 4096;
        imp.textureCompression = TextureImporterCompression.CompressedHQ;
        imp.mipmapEnabled = false;
        imp.filterMode = FilterMode.Bilinear;
        imp.wrapMode = TextureWrapMode.Clamp;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    private static GameObject FindInScene(string nombre)
    {
        foreach (var t in Resources.FindObjectsOfTypeAll<Transform>())
            if (t.name == nombre && t.gameObject.scene.IsValid() && !EditorUtility.IsPersistent(t))
                return t.gameObject;
        return null;
    }
}
