using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Pieza 12 del Nivel 1 (13/12, a petición del usuario): el fondo de la parte de abajo, dos columnas unidas por
// una base de roca, con un foso de pinchos entre ellas. No venía en la referencia: el usuario marcó en una captura la
// zona (debajo de la 8 y de la 9). Medido por píxeles: su columna izquierda es el pie de la 8 redibujado (r 0,71) y la
// derecha el de la 9 (r 0,85); en la escena la 8 y la 9 no guardan la misma distancia que en el dibujo, así que se
// colocó a medio camino: 1 px de 12.png = 0,010587 unidades locales de "Arte Escenario 3", esquina de arriba a la
// izquierda en (−10,47; −45,49). Va DELANTE de la 8 y la 9 (orden −3): tapa sus pies con el dibujo nuevo.
// Crea "12_0" (si no existe) y le pone "Hitboxes": columnas y base sólidas (suelo del foso plano) y los pinchos del
// foso (trigger + SpikeHazard). Si 12_0 ya existe, no la mueve: solo rehace sus hitboxes. Formas también en LevelHitboxSetup.
// Menú: Degelo → Colocar pieza 12 del Nivel 1
public static class LevelPiece12Setup
{
    const string RootName = "Arte Escenario 3";
    const string PieceName = "12_0";
    const string PiecePath = "Assets/_Sprites/NIVEL 1/CAPA JUGABLE/12.png";
    const int SortingOrder = -3;

    // Posición inicial (unidades locales de Arte Escenario 3), entre la 8 y la 9
    static readonly Vector3 StartPosition = new Vector3(11.212f, -67.172f, 0f);
    const float StartScale = 1.0587f;

    // Puntos en unidades locales de la pieza (100 PPU, pivote en el centro del lienzo de 4096)
    public static readonly float[] Solid =
    {
        -12.02f, 18.98f, -3.2f, 18.98f, -3.29f, 17.48f, -3.24f, 16.48f, -3.44f, 14.48f, -3.1f, 13.48f, -2.85f, 11.48f, -2.73f, 9.48f, -3.02f, 7.48f, -3.4f, 5.48f, -3.79f, 3.48f, -3.94f, 2.48f, -3.15f, 0.48f, -3.48f, -1.02f, -3.48f, -2.42f, 3.32f, -2.42f, 3.52f, -0.52f, 3.48f, 0.48f, 3.88f, 1.48f, 3.81f, 2.48f, 4.17f, 3.48f, 4f, 4.48f, 3.96f, 5.48f, 3.62f, 6.48f, 3.44f, 7.48f, 3.22f, 8.48f, 3.08f, 9.48f, 2.94f, 10.48f, 2.67f, 11.48f, 2.91f, 12.48f, 2.84f, 13.48f, 7.58f, 13.48f, 8.16f, 15.48f, 8.26f, 16.48f, 9.41f, 17.48f, 9.59f, 18.98f, 12.27f, 18.98f, 12.27f, 17.48f, 12.22f, 16.48f, 12.43f, 14.48f, 12.54f, 12.48f, 12.79f, 10.48f, 12.88f, 9.48f, 12.85f, 6.48f, 12.8f, 3.48f, 12.76f, 0.48f, 12.26f, -0.52f, 12.26f, -6.52f, 12.31f, -7.52f, 12.03f, -8.52f, 11.41f, -9.52f, 10.88f, -10.52f, 9.72f, -11.52f, 7.35f, -12.52f, 6.45f, -12.52f, 3.25f, -11.52f, 2.79f, -10.52f, 0.58f, -9.52f, 0.18f, -8.52f, -0.18f, -7.52f, -0.96f, -8.52f, -1.45f, -9.52f, -3.35f, -10.52f, -8.2f, -10.52f, -8.77f, -9.52f, -10.6f, -8.52f, -11.36f, -7.52f, -11.82f, -6.52f, -11.88f, -5.52f, -11.57f, -4.52f, -11.24f, -4.02f, -11.45f, -3.02f, -11.91f, -1.52f, -12.04f, -0.52f, -12.19f, 0.48f, -12.02f, 1.48f, -11.87f, 2.48f, -11.71f, 3.48f, -11.62f, 4.48f, -11.78f, 5.48f, -11.8f, 6.48f, -11.75f, 7.48f, -11.71f, 8.48f, -11.65f, 9.48f, -11.75f, 10.48f, -11.94f, 11.48f, -12.15f, 12.48f, -12.1f, 13.48f, -11.89f, 14.48f, -11.81f, 15.48f, -11.79f, 16.48f, -12.1f, 17.48f
    };
    public static readonly float[] Spikes =
    {
        -3.43f, -2.42f, -3.28f, -1.02f, -2.83f, 1.48f, -2.18f, 1.48f, -1.48f, -1.02f, 3.32f, -0.72f, 3.37f, -2.42f
    };

    [MenuItem("Degelo/Colocar pieza 12 del Nivel 1")]
    private static void Setup()
    {
        if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("Pieza 12", "Sal del modo Play primero.", "OK"); return; }
        GameObject root = GameObject.Find(RootName);
        int solidLayer = LayerMask.NameToLayer("Escenario");
        if (root == null || solidLayer < 0)
        {
            EditorUtility.DisplayDialog("Pieza 12", $"No encuentro {RootName} o la capa Escenario.", "OK");
            return;
        }

        // Importación igual que las demás piezas
        TextureImporter imp = AssetImporter.GetAtPath(PiecePath) as TextureImporter;
        if (imp == null) { EditorUtility.DisplayDialog("Pieza 12", $"No encuentro {PiecePath}.", "OK"); return; }
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.spritePixelsPerUnit = 100f;
        var settings = new TextureImporterSettings();
        imp.ReadTextureSettings(settings);
        settings.spriteAlignment = (int)SpriteAlignment.Center;
        imp.SetTextureSettings(settings);
        imp.maxTextureSize = 4096;
        imp.textureCompression = TextureImporterCompression.CompressedHQ;
        imp.mipmapEnabled = false;
        imp.wrapMode = TextureWrapMode.Clamp;
        imp.SaveAndReimport();
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(PiecePath);

        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName("Colocar pieza 12");
        Transform piece = root.transform.Find(PieceName);
        bool created = piece == null;
        if (created)
        {
            var go = new GameObject(PieceName);
            Undo.RegisterCreatedObjectUndo(go, "Pieza 12");
            go.transform.SetParent(root.transform, false);
            go.transform.localPosition = StartPosition;
            go.transform.localScale = Vector3.one * StartScale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = SortingOrder;
            piece = go.transform;
        }

        // Hitboxes (se rehacen)
        Transform oldGroup = piece.Find("Hitboxes");
        if (oldGroup != null) Undo.DestroyObjectImmediate(oldGroup.gameObject);
        var group = new GameObject("Hitboxes");
        Undo.RegisterCreatedObjectUndo(group, "Hitboxes 12");
        group.transform.SetParent(piece, false);
        group.layer = solidLayer;
        AddPolygon(group.transform, "Columnas y base", Solid, false, solidLayer);
        AddPolygon(group.transform, "Pinchos del foso", Spikes, true, solidLayer);

        CompositeCollider2D composite = root.GetComponent<CompositeCollider2D>();
        if (composite != null) composite.GenerateGeometry();
        EditorSceneManager.MarkSceneDirty(root.scene);
        Selection.activeGameObject = piece.gameObject;
        EditorUtility.DisplayDialog("Pieza 12",
            (created ? "Creada 12_0 debajo de la 8 y la 9, delante de ellas.\n"
                     : "12_0 ya existía: no la he movido, solo he rehecho sus hitboxes.\n") +
            "Hitboxes: columnas y base sólidas (suelo del foso plano) + pinchos del foso (matan).\n\nGuarda la escena con Ctrl+S.", "OK");
    }

    private static void AddPolygon(Transform group, string name, float[] xy, bool spikes, int solidLayer)
    {
        var go = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(go, "Hitbox");
        go.transform.SetParent(group, false);
        var pts = new Vector2[xy.Length / 2];
        for (int i = 0; i < pts.Length; i++) pts[i] = new Vector2(xy[i * 2], xy[i * 2 + 1]);
        var poly = go.AddComponent<PolygonCollider2D>();
        poly.pathCount = 1;
        poly.SetPath(0, pts);
        if (spikes)
        {
            go.layer = 0;
            poly.isTrigger = true;
            go.AddComponent<SpikeHazard>();
        }
        else
        {
            go.layer = solidLayer;
            poly.compositeOperation = Collider2D.CompositeOperation.Merge;
        }
    }
}
