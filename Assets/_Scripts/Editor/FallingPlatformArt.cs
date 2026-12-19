using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Arte de las plataformas que se caen y de las paredes de hielo (16/12, entrega "plataformas que se caen").
// - Grande = trozos L1..L5, pequeña = L1..L4, montados como en Larga.png y Pequeña.png. Al caer se rompe en esos trozos.
// - Pared de hielo: sólida (se puede agarrar y deslizar); los carámbanos de abajo son solo dibujo.
// Menús: Degelo → Poner arte a las plataformas que se caen (Nivel 2), y los de crear cada una en el centro de la vista Scene.
public static class FallingPlatformArt
{
    const string Folder = "Assets/_Sprites/Plataformas que se caen/";
    const string PiecesName = "Trozos", WallsName = "Paredes de hielo";
    const float ArtScale = 1f / 1.8f;      // como el resto del escenario
    const float WallScale = 0.2554f;       // tamaño de las paredes en la referencia del Nivel 2
    const float ColliderHeight = 0.67f;    // con ArtScale: el mismo grosor que tenían los cubos grises
    const float FloorPx = 386f;            // altura del lienzo por la que pisa el jugador
    const int FirstOrder = -5;             // L1 = -5 ... L5 = -1 (el jugador está en 0)

    // Recorte de cada trozo en el lienzo de la entrega (x, y, ancho, alto)
    static readonly Rect[] PieceRects =
    {
        new Rect(526, 379, 163, 95), new Rect(612, 390, 51, 83), new Rect(612, 378, 212, 131),
        new Rect(796, 369, 143, 128), new Rect(895, 369, 206, 134)
    };
    const float LargeCenterPx = 813.5f, LargeWidthPx = 571f, SmallCenterPx = 732.5f, SmallWidthPx = 409f;

    // Centro de las paredes medido en referencia.png, pasado a coordenadas del Nivel 2
    static readonly Vector2[] WallPositions =
        { new Vector2(-4.057f, 26.025f), new Vector2(0.438f, 22.619f), new Vector2(4.966f, 20.097f) };

    // Contorno sólido de la pared (píxeles de ParedHielo.png, 500×1297, desde arriba a la izquierda)
    static readonly Vector2[] WallOutline =
    {
        new Vector2(16, 40), new Vector2(478, 40), new Vector2(490, 125), new Vector2(474, 245), new Vector2(446, 365),
        new Vector2(432, 545), new Vector2(424, 665), new Vector2(414, 825), new Vector2(375, 915), new Vector2(112, 915),
        new Vector2(74, 725), new Vector2(56, 655), new Vector2(68, 515), new Vector2(62, 375), new Vector2(34, 265), new Vector2(14, 165)
    };

    [MenuItem("Degelo/Poner arte a las plataformas que se caen (Nivel 2)")]
    private static void DressScene()
    {
        const string title = "Plataformas que se caen";
        if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog(title, "Sal del modo Play primero.", "OK"); return; }
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.name != "Nivel2") { EditorUtility.DisplayDialog(title, "Abre primero la escena Nivel2.", "OK"); return; }
        if (!ImportAll()) return;

        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName(title);

        int large = 0, small = 0;
        foreach (FallingPlatform p in Object.FindObjectsByType<FallingPlatform>(FindObjectsInactive.Include))
        {
            bool isLarge = IsLarge(p);
            Dress(p.gameObject, isLarge);
            if (isLarge) large++; else small++;
        }

        // Paredes: solo si aún no están (si ya las has movido, no se tocan)
        int walls = 0;
        if (GameObject.Find(WallsName) == null)
        {
            var group = new GameObject(WallsName);
            Undo.RegisterCreatedObjectUndo(group, title);
            foreach (Vector2 pos in WallPositions)
            {
                GameObject wall = BuildWall(pos);
                wall.name = "Pared de hielo (" + ++walls + ")";
                wall.transform.SetParent(group.transform, true);
            }
        }

        TrimZoneHitbox();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorUtility.DisplayDialog(title,
            $"Listo: {large} plataformas grandes, {small} pequeñas y {walls} paredes de hielo nuevas.\n\nGuarda la escena con Ctrl+S.", "OK");
    }

    [MenuItem("Degelo/Crear plataforma que se cae (grande)")]
    private static void CreateLarge() => CreatePlatform(true);
    [MenuItem("Degelo/Crear plataforma que se cae (pequeña)")]
    private static void CreateSmall() => CreatePlatform(false);

    [MenuItem("Degelo/Crear pared de hielo")]
    private static void CreateWall()
    {
        if (ImportAll()) Selection.activeGameObject = BuildWall(ViewCenter());
    }

    private static void CreatePlatform(bool large)
    {
        if (!ImportAll()) return;
        var go = new GameObject(large ? "Plataforma que se cae (grande)" : "Plataforma que se cae (pequeña)");
        Undo.RegisterCreatedObjectUndo(go, go.name);
        go.transform.position = ViewCenter();
        go.AddComponent<BoxCollider2D>();
        go.AddComponent<FallingPlatform>();
        Dress(go, large);
        Selection.activeGameObject = go;
    }

    private static Vector3 ViewCenter()
    {
        SceneView view = SceneView.lastActiveSceneView;
        return view != null ? new Vector3(view.pivot.x, view.pivot.y, 0f) : Vector3.zero;
    }

    // Ya con arte: por el número de trozos. Con el cubo gris: por el ancho (3 = grande, 1,5 = pequeña)
    private static bool IsLarge(FallingPlatform p)
    {
        Transform pieces = p.transform.Find(PiecesName);
        if (pieces != null) return pieces.childCount == PieceRects.Length;
        return Mathf.Abs(p.transform.lossyScale.x) > 2.2f;
    }

    // Cambia el cubo gris por los trozos, en el mismo sitio y con el suelo a la misma altura
    private static void Dress(GameObject go, bool large)
    {
        Transform old = go.transform.Find(PiecesName);
        if (old == null)   // si ya tenía arte, se respeta el tamaño que le hayas puesto
        {
            Undo.RecordObject(go.transform, "Escala");
            go.transform.localScale = new Vector3(ArtScale, ArtScale, 1f);
        }
        else Undo.DestroyObjectImmediate(old.gameObject);

        SpriteRenderer square = go.GetComponent<SpriteRenderer>();
        if (square != null) Undo.DestroyObjectImmediate(square);
        go.layer = LayerMask.NameToLayer("Escenario");

        BoxCollider2D box = go.GetComponent<BoxCollider2D>();
        Undo.RecordObject(box, "Colisión");
        box.offset = Vector2.zero;
        box.size = new Vector2((large ? LargeWidthPx : SmallWidthPx) / 100f - 0.2f, ColliderHeight);

        var group = new GameObject(PiecesName);
        group.transform.SetParent(go.transform, false);
        float centerX = large ? LargeCenterPx : SmallCenterPx;
        int count = large ? 5 : 4;
        for (int i = 0; i < count; i++)
        {
            var piece = new GameObject("L" + (i + 1));
            piece.transform.SetParent(group.transform, false);
            Vector2 c = PieceRects[i].center;
            piece.transform.localPosition = new Vector3((c.x - centerX) / 100f, (FloorPx - c.y) / 100f + ColliderHeight * 0.5f, 0f);
            var sr = piece.AddComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Folder + piece.name + ".png");
            sr.sortingOrder = FirstOrder + i;
        }
        Undo.RegisterCreatedObjectUndo(group, "Trozos");
    }

    private static GameObject BuildWall(Vector3 position)
    {
        var go = new GameObject("Pared de hielo");
        go.layer = LayerMask.NameToLayer("Escenario");
        go.transform.position = position;
        go.transform.localScale = new Vector3(WallScale, WallScale, 1f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Folder + "ParedHielo.png");
        sr.sortingOrder = FirstOrder - 1;

        var pts = new Vector2[WallOutline.Length];
        for (int i = 0; i < pts.Length; i++)
            pts[i] = new Vector2((WallOutline[i].x - 250f) / 100f, (648.5f - WallOutline[i].y) / 100f);
        var poly = go.AddComponent<PolygonCollider2D>();
        poly.pathCount = 1;
        poly.SetPath(0, pts);
        Undo.RegisterCreatedObjectUndo(go, "Pared de hielo");
        return go;
    }

    // La plataforma principal nueva acaba más arriba: se recorta su colisión para que no quede
    // un bloque invisible por debajo del suelo de piedra
    private static void TrimZoneHitbox()
    {
        GameObject art = GameObject.Find("Zona de reaparición (dibujo)");
        Transform t = art != null ? art.transform.Find("Hitboxes/Repisa") : null;
        PolygonCollider2D poly = t != null ? t.GetComponent<PolygonCollider2D>() : null;
        if (poly == null) return;
        Undo.RecordObject(poly, "Repisa");
        for (int p = 0; p < poly.pathCount; p++)
        {
            Vector2[] pts = poly.GetPath(p);
            for (int i = 0; i < pts.Length; i++) pts[i].y = Mathf.Max(pts[i].y, RespawnZoneSetup.BottomY);
            poly.SetPath(p, pts);
        }
        CompositeCollider2D composite = poly.GetComponentInParent<CompositeCollider2D>();
        if (composite != null) composite.GenerateGeometry();
    }

    private static bool ImportAll()
    {
        foreach (string name in new[] { "L1", "L2", "L3", "L4", "L5", "ParedHielo" })
        {
            var imp = AssetImporter.GetAtPath(Folder + name + ".png") as TextureImporter;
            if (imp == null)
            {
                EditorUtility.DisplayDialog("Plataformas que se caen", $"No encuentro {Folder}{name}.png.", "OK");
                return false;
            }
            var st = new TextureImporterSettings();
            imp.ReadTextureSettings(st);
            if (imp.textureType == TextureImporterType.Sprite && imp.spriteImportMode == SpriteImportMode.Single
                && imp.spritePixelsPerUnit == 100f && imp.wrapMode == TextureWrapMode.Clamp && !imp.mipmapEnabled
                && st.spriteAlignment == (int)SpriteAlignment.Center) continue;
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.ReadTextureSettings(st);
            st.spriteAlignment = (int)SpriteAlignment.Center;
            imp.SetTextureSettings(st);
            imp.spritePixelsPerUnit = 100f;
            imp.mipmapEnabled = false;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.textureCompression = TextureImporterCompression.CompressedHQ;
            imp.SaveAndReimport();
        }
        return true;
    }
}