using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Pieza 11 del Nivel 1 (13/12, a petición del usuario): pared de la izquierda de la parte de abajo, con una repisa
// de roca gris cubierta de pinchos. Viene con su referencia ("Referencia 8 9 10 11.png", 4096×4096): 11.png tiene
// el mismo lienzo que la referencia (comprobado píxel a píxel) y en la referencia la 7 (7c.png) está a escala 1 en
// (764, −20) px. Por eso la 11 se coloca respecto a la 7_1 de la escena (su techo se junta con la esquina de arriba
// de la 11): 1 px de la referencia = 0,010002 unidades locales de "Arte Escenario 3".
// Crea "11_0" dentro de "Arte Escenario 3" (si no existe) y le pone "Hitboxes": pared sólida (capa Escenario,
// Merge en el Composite) y los pinchos de la repisa (trigger + SpikeHazard). Si 11_0 ya existe, no la mueve:
// solo rehace sus hitboxes. Las mismas formas están en LevelHitboxSetup.
// Menú: Degelo → Colocar pieza 11 del Nivel 1
public static class LevelPiece11Setup
{
    const string RootName = "Arte Escenario 3";
    const string PieceName = "11_0";
    const string PiecePath = "Assets/_Sprites/NIVEL 1/CAPA JUGABLE/11.png";
    const int SortingOrder = -5;

    // Posición inicial (unidades locales de Arte Escenario 3), calculada desde la 7_1 en (2,64; −30,67)
    static readonly Vector3 StartPosition = new Vector3(3.597f, -39.889f, 0f);
    const float StartScale = 1.0002f;

    // Puntos en unidades locales de la pieza (100 PPU, pivote en el centro del lienzo de 4096)
    public static readonly float[] Solid =
    {
        -20.48f, 19.18f, -9.38f, 18.98f, -9.81f, 18.48f, -10.04f, 17.98f, -10.3f, 17.48f, -11.55f, 16.48f, -11.84f, 15.48f,
        -11.63f, 14.48f, -11.45f, 13.48f, -11.36f, 12.48f, -11.61f, 11.48f, -14.48f, 10.48f, -14.34f, 9.48f, -14.77f, 8.48f,
        -15.03f, 7.48f, -15.01f, 6.48f, -14.4f, 5.48f, -14.4f, 4.48f, -14.6f, 3.48f, -15.46f, 2.48f, -15.54f, 1.48f,
        -15.02f, 0.48f, -14.88f, -0.17f, -9.86f, -0.17f, -9.83f, -0.52f, -9.47f, -1.52f, -9.93f, -2.52f, -11.25f, -3.52f,
        -11.97f, -4.52f, -12f, -5.52f, -11.47f, -6.52f, -10.68f, -7.52f, -10.22f, -8.52f, -9.9f, -9.52f, -9.5f, -10.52f,
        -10.03f, -11.52f, -10.56f, -12.52f, -10.51f, -13.52f, -9.98f, -14.52f, -10f, -15.52f, -10.51f, -16.52f, -12f, -17.52f,
        -20f, -17.72f, -20.48f, -16.52f
    };
    public static readonly float[] Spikes =
    {
        -14.88f, -0.17f, -14.83f, 0.68f, -13.28f, 1.48f, -10.08f, 2.58f, -9.86f, 1.48f, -9.86f, -0.17f
    };

    [MenuItem("Degelo/Colocar pieza 11 del Nivel 1")]
    private static void Setup()
    {
        if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("Pieza 11", "Sal del modo Play primero.", "OK"); return; }
        GameObject root = GameObject.Find(RootName);
        int solidLayer = LayerMask.NameToLayer("Escenario");
        if (root == null || solidLayer < 0)
        {
            EditorUtility.DisplayDialog("Pieza 11", $"No encuentro {RootName} o la capa Escenario.", "OK");
            return;
        }

        // Importación igual que las demás piezas
        TextureImporter imp = AssetImporter.GetAtPath(PiecePath) as TextureImporter;
        if (imp == null) { EditorUtility.DisplayDialog("Pieza 11", $"No encuentro {PiecePath}.", "OK"); return; }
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
        Undo.SetCurrentGroupName("Colocar pieza 11");
        Transform piece = root.transform.Find(PieceName);
        bool created = piece == null;
        if (created)
        {
            var go = new GameObject(PieceName);
            Undo.RegisterCreatedObjectUndo(go, "Pieza 11");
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
        Undo.RegisterCreatedObjectUndo(group, "Hitboxes 11");
        group.transform.SetParent(piece, false);
        group.layer = solidLayer;
        AddPolygon(group.transform, "Pared izquierda (abajo)", Solid, false, solidLayer);
        AddPolygon(group.transform, "Pinchos repisa gris", Spikes, true, solidLayer);

        CompositeCollider2D composite = root.GetComponent<CompositeCollider2D>();
        if (composite != null) composite.GenerateGeometry();
        EditorSceneManager.MarkSceneDirty(root.scene);
        Selection.activeGameObject = piece.gameObject;
        EditorUtility.DisplayDialog("Pieza 11",
            (created ? "Creada 11_0 a la izquierda de la 8, debajo del techo de la 7 (como en la referencia).\n"
                     : "11_0 ya existía: no la he movido, solo he rehecho sus hitboxes.\n") +
            "Hitboxes: pared sólida + pinchos de la repisa gris (matan).\n\nGuarda la escena con Ctrl+S.", "OK");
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
