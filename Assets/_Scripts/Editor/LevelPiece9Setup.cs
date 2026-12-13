using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Pone la pieza 9 del Nivel 1 (9_suave.png, copia de CAPA JUGABLE/9.png con el borde de arriba difuminado; 13/12) dentro de
// "Arte Escenario 3", igual que las piezas 1–8, con sus hitboxes:
//   - Hielo: polígono sólido, capa "Escenario", unido al Composite Collider 2D de "Arte Escenario 3".
//   - Pinchos (abajo a la izquierda): triggers con SpikeHazard (matan).
// La primera vez la coloca justo debajo de la columna derecha (pieza 6_0), con la columna fina de arriba
// alineada con el borde derecho de la 6_0 y metida 0,3 unidades por detrás de su pie, para tapar la junta.
// Si ya existe "9_0", NO la mueve (respeta donde la haya puesto el usuario): solo rehace sus hitboxes.
// Menú: Degelo → Colocar pieza 9 del Nivel 1
public static class LevelPiece9Setup
{
    const string RootName = "Arte Escenario 3";
    const string PiecePath = "Assets/_Sprites/NIVEL 1/CAPA JUGABLE/9_suave.png";   // copia de 9.png con el borde de arriba difuminado (40 px); mismo lienzo
    const string PieceName = "9_0";
    const string AnchorName = "6_0";
    const float PixelsPerUnit = 100f;   // como las otras piezas
    const int SortingOrder = -4;        // delante de la 6_0 (−5), como pidió el usuario (13/12); detrás de la sombra (−3)

    // Lienzo de 9.png (px)
    const float W = 1673f, H = 3240f;
    // Columna fina de arriba: borde derecho (px) y borde de arriba
    const float ColumnRightPx = 1408f;
    const float Overlap = 0.9f;         // unidades que se mete sobre la 6_0: su degradado (0,4) + el difuminado del pie de la 6_0 (0,48)

    // Contornos medidos sobre 9.png en píxeles (x hacia la derecha, y hacia ABAJO, desde arriba a la izquierda)
    static readonly float[] Solid =
    {
        1154, 0, 1408, 0, 1425, 250, 1415, 500, 1403, 800, 1397, 950, 1412, 1050, 1420, 1150, 1426, 1350,
        1452, 1500, 1463, 1650, 1455, 2250, 1450, 2550, 1401, 2600, 1401, 3200, 1388, 3239, 259, 3239,
        215, 3000, 180, 2850, 170, 2780, 247, 2750, 490, 2700, 550, 2600, 560, 2350, 584, 2100, 574, 2000,
        536, 1850, 498, 1650, 476, 1500, 462, 1450, 470, 1250, 484, 1195, 903, 1170, 968, 1100, 1000, 1000,
        1026, 900, 1111, 850, 1148, 800, 1137, 650, 1160, 550
    };
    static readonly float[] SpikesUpper = { 440, 2140, 585, 2100, 555, 2600, 500, 2560 };
    static readonly float[] SpikesLower = { 170, 2700, 205, 2640, 320, 2545, 420, 2640, 500, 2550, 545, 2650, 490, 2700, 247, 2750, 170, 2780 };

    [MenuItem("Degelo/Colocar pieza 9 del Nivel 1")]
    private static void Setup()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Pieza 9", "Sal del modo Play primero.", "OK");
            return;
        }

        GameObject root = GameObject.Find(RootName);
        int solidLayer = LayerMask.NameToLayer("Escenario");
        if (root == null || solidLayer < 0)
        {
            EditorUtility.DisplayDialog("Pieza 9", $"No se encuentra \"{RootName}\" o la capa \"Escenario\".", "OK");
            return;
        }

        // Importación como las otras piezas, pero en modo Single con el pivote en el centro del lienzo
        TextureImporter imp = AssetImporter.GetAtPath(PiecePath) as TextureImporter;
        if (imp == null)
        {
            EditorUtility.DisplayDialog("Pieza 9", $"No se encuentra {PiecePath}.", "OK");
            return;
        }
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.spritePixelsPerUnit = PixelsPerUnit;
        imp.maxTextureSize = 4096;
        imp.textureCompression = TextureImporterCompression.CompressedHQ;
        imp.mipmapEnabled = false;
        imp.wrapMode = TextureWrapMode.Clamp;
        TextureImporterSettings s = new TextureImporterSettings();
        imp.ReadTextureSettings(s);
        s.spriteAlignment = (int)SpriteAlignment.Center;
        imp.SetTextureSettings(s);
        imp.SaveAndReimport();
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(PiecePath);

        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName("Colocar pieza 9 del Nivel 1");

        Transform piece = root.transform.Find(PieceName);
        bool created = false;
        if (piece == null)
        {
            GameObject go = new GameObject(PieceName);
            Undo.RegisterCreatedObjectUndo(go, "Pieza 9");
            go.transform.SetParent(root.transform, false);
            piece = go.transform;
            created = true;

            // Misma escala que la 6_0 (1,1429): 9.png está dibujada a la misma resolución que 6.png
            // (comprobado por píxeles), así que con otra escala el dibujo no casaría y se vería más grande o más pequeño.
            Transform anchor = root.transform.Find(AnchorName);
            go.transform.localScale = anchor != null ? anchor.localScale : Vector3.one;

            // Debajo de la 6_0: borde derecho de la columna alineado y la parte de arriba metida por detrás de su pie
            SpriteRenderer anchorSr = anchor != null ? anchor.GetComponent<SpriteRenderer>() : null;
            float k = go.transform.lossyScale.x / PixelsPerUnit;   // unidades del mundo por píxel de 9.png
            if (anchorSr != null)
            {
                Bounds b = anchorSr.bounds;
                float x = b.max.x - (ColumnRightPx - W * 0.5f) * k;
                float y = b.min.y + Overlap - H * 0.5f * k;
                piece.position = new Vector3(x, y, 0f);
            }
            else piece.localPosition = Vector3.zero;
        }

        SpriteRenderer sr = piece.GetComponent<SpriteRenderer>();
        if (sr == null) sr = Undo.AddComponent<SpriteRenderer>(piece.gameObject);
        Undo.RecordObject(sr, "Sprite pieza 9");
        sr.sprite = sprite;
        if (created) sr.sortingOrder = SortingOrder;   // después se respeta el Order in Layer que ponga el usuario

        // Hitboxes (se rehacen siempre)
        Transform old = piece.Find("Hitboxes");
        if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
        GameObject group = new GameObject("Hitboxes");
        Undo.RegisterCreatedObjectUndo(group, "Hitboxes pieza 9");
        group.transform.SetParent(piece, false);
        group.layer = solidLayer;

        AddPolygon(group.transform, "Columna y repisa", Solid, false, solidLayer);
        AddPolygon(group.transform, "Pinchos (arriba)", SpikesUpper, true, solidLayer);
        AddPolygon(group.transform, "Pinchos (suelo)", SpikesLower, true, solidLayer);

        CompositeCollider2D composite = root.GetComponent<CompositeCollider2D>();
        if (composite != null) composite.GenerateGeometry();
        Physics2D.SyncTransforms();

        EditorSceneManager.MarkSceneDirty(root.scene);
        Selection.activeGameObject = piece.gameObject;
        EditorGUIUtility.PingObject(piece.gameObject);
        EditorUtility.DisplayDialog("Pieza 9",
            (created
                ? "Hecho: \"9_0\" está dentro de \"Arte Escenario 3\", debajo de la columna derecha (6_0), con sus hitboxes.\n\n" +
                  "Si no queda exactamente donde va, muévela con la herramienta Move (W): las hitboxes van con ella. " +
                  "Si vuelves a pulsar este menú, no la mueve: solo rehace las hitboxes.\n\n"
                : "\"9_0\" ya existía: la he dejado donde estaba y solo he rehecho sus hitboxes.\n\n") +
            "Guarda la escena con Ctrl+S.", "OK");
    }

    // Polígono en coordenadas locales de la pieza (píxeles → unidades, con el pivote en el centro)
    private static void AddPolygon(Transform parent, string name, float[] px, bool spikes, int solidLayer)
    {
        GameObject go = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(go, "Hitbox");
        go.transform.SetParent(parent, false);

        Vector2[] points = new Vector2[px.Length / 2];
        for (int i = 0; i < points.Length; i++)
            points[i] = new Vector2((px[i * 2] - W * 0.5f) / PixelsPerUnit, (H * 0.5f - px[i * 2 + 1]) / PixelsPerUnit);

        PolygonCollider2D poly = go.AddComponent<PolygonCollider2D>();
        poly.pathCount = 1;
        poly.SetPath(0, points);

        if (spikes)
        {
            go.layer = 0;   // en Default: en "Escenario" el jugador los tomaría por suelo o pared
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
