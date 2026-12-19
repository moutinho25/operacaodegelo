using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Columna suelta del Nivel 2 (16/12, entrega columna.png = la columna derecha de la N2_8, recortada al píxel).
// Si la N2_8 (o su mitad derecha) ya no está en la escena, se pone en su sitio original; si está, se pone en el centro
// de la vista Scene, porque encima de la otra no se vería. Se puede usar varias veces.
// Menú: Degelo → Añadir columna del Nivel 2
public static class Nivel2Column
{
    const string Path = "Assets/_Sprites/NIVEL 2/CAPA JUGABLE/N2_columna.png";
    const string Title = "Columna del Nivel 2";
    static readonly Vector3 OriginalPosition = new Vector3(34.975f, -59f, 0f);   // local de "Arte Nivel 2"

    // Contorno sólido (unidades locales), el mismo que tenía en la N2_8
    static readonly float[] Outline =
    {
        4.305f, 20.48f, -2.735f, 20.48f, -2.615f, 19.96f, -3.255f, 19.24f, -3.375f, 18.16f, -3.735f, 17.92f, -3.735f, 17.64f, -3.455f, 17.48f, -3.375f, 16.92f, -3.175f, 16.8f, -3.015f, 15.76f, -2.615f, 15.32f, -2.615f, 14.92f, -2.815f, 14f, -2.935f, 13.88f, -3.735f, 13.88f, -3.815f, 13.64f, -3.615f, 13.52f, -3.615f, 13.36f, -3.815f, 13.24f, -3.775f, 12.84f, -4.495f, 12.6f, -4.575f, 12.36f, -4.335f, 12.2f, -3.735f, 12.2f, -3.775f, 11.72f, -3.575f, 11.64f, -3.255f, 11.64f, -2.975f, 11.48f, -2.495f, 11.8f, -2.295f, 11.76f, -2.695f, 8.84f, -2.215f, 7.96f, -2.375f, 5.96f, -1.975f, 5.12f, -1.975f, 4.88f, -2.535f, 4.24f, -2.815f, 1.2f, -3.015f, 1.04f, -3.055f, 0.76f, -2.815f, 0.44f, -2.215f, 0.28f, -2.215f, 0.12f, -2.415f, 0f, -2.415f, -1.32f, -1.935f, -3.08f, -1.975f, -3.44f, -2.335f, -4.04f, -2.855f, -4.4f, -2.855f, -4.56f, -2.655f, -4.68f, -2.695f, -5.4f, -2.535f, -5.52f, -2.535f, -5.84f, -3.495f, -5.84f, -3.615f, -5.96f, -3.575f, -6.84f, -4.495f, -7.24f, -4.415f, -7.48f, -3.575f, -7.48f, -3.535f, -8.08f, -3.135f, -8.08f, -2.775f, -8.32f, -2.455f, -11.2f, -2.695f, -11.36f, -3.055f, -12.16f, -2.815f, -15.2f, -4.255f, -15.52f, -5.015f, -15.8f, -5.345f, -15.8f, -5.345f, -20.44f, 4.225f, -20.44f, 3.825f, -18.88f, 3.825f, -18f, 4.385f, -16.04f, 4.385f, -15.68f, 3.585f, -13.96f, 3.545f, -13.24f, 4.305f, -9.8f, 4.305f, -9.08f, 3.865f, -7.64f, 3.865f, -7.16f, 4.425f, -5.4f, 3.905f, -2.72f, 4.225f, -1.24f, 4.505f, -0.56f, 4.505f, -0.12f, 3.905f, 1.68f, 3.745f, 3.44f, 3.945f, 3.6f, 4.145f, 4.16f, 4.145f, 5.52f, 4.345f, 6.36f, 4.265f, 7.56f, 3.825f, 8.84f, 4.185f, 10.2f, 4.065f, 11.44f, 4.225f, 13.36f, 4.025f, 14.24f, 4.065f, 15.12f, 4.465f, 16.88f, 3.945f, 18.76f, 4.345f, 19.96f
    };

    [MenuItem("Degelo/Añadir columna del Nivel 2")]
    private static void Add()
    {
        if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog(Title, "Sal del modo Play primero.", "OK"); return; }
        GameObject root = GameObject.Find("Arte Nivel 2");
        int solidLayer = LayerMask.NameToLayer("Escenario");
        Sprite sprite = Import();
        if (root == null || sprite == null || solidLayer < 0) { EditorUtility.DisplayDialog(Title, "Abre primero la escena Nivel2.", "OK"); return; }

        var go = new GameObject("N2_columna");
        go.layer = solidLayer;
        go.transform.SetParent(root.transform, false);
        go.transform.localPosition = OriginalPosition;
        SceneView view = SceneView.lastActiveSceneView;
        bool taken = GameObject.Find("N2_8") != null || GameObject.Find("N2_8_der") != null || root.transform.Find("N2_columna") != go.transform;
        if (taken && view != null) go.transform.position = new Vector3(view.pivot.x, view.pivot.y, root.transform.position.z);

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = -9;   // como la N2_8

        var group = new GameObject("Hitboxes");
        group.layer = solidLayer;
        group.transform.SetParent(go.transform, false);
        var hb = new GameObject("Roca 1");
        hb.layer = solidLayer;
        hb.transform.SetParent(group.transform, false);
        var pts = new Vector2[Outline.Length / 2];
        for (int i = 0; i < pts.Length; i++) pts[i] = new Vector2(Outline[i * 2], Outline[i * 2 + 1]);
        var poly = hb.AddComponent<PolygonCollider2D>();
        poly.pathCount = 1;
        poly.SetPath(0, pts);
        var composite = root.GetComponent<CompositeCollider2D>();
        if (composite != null)
        {
            poly.compositeOperation = Collider2D.CompositeOperation.Merge;
            composite.GenerateGeometry();
        }

        Undo.RegisterCreatedObjectUndo(go, Title);
        EditorSceneManager.MarkSceneDirty(go.scene);
        Selection.activeGameObject = go;
        if (view != null) view.FrameSelected();
    }

    private static Sprite Import()
    {
        var imp = AssetImporter.GetAtPath(Path) as TextureImporter;
        if (imp == null) return null;
        var s = new TextureImporterSettings();
        imp.ReadTextureSettings(s);
        if (imp.textureType != TextureImporterType.Sprite || imp.maxTextureSize != 4096 || s.spriteMeshType != SpriteMeshType.FullRect)
        {
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spritePixelsPerUnit = 100f;
            imp.ReadTextureSettings(s);
            s.spriteAlignment = (int)SpriteAlignment.Center;
            s.spriteMeshType = SpriteMeshType.FullRect;
            imp.SetTextureSettings(s);
            imp.maxTextureSize = 4096;
            imp.textureCompression = TextureImporterCompression.CompressedHQ;
            imp.mipmapEnabled = false;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(Path);
    }
}