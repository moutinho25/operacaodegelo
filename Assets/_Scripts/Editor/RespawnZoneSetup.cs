using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Zona de reaparición (13/12, a petición del usuario): convierte el cuadrado gris que el usuario colocó en la escena
// en un checkpoint (Checkpoint.cs, el mismo sistema que el prefab _Prefabs/Checkpoint): al tocarlo se guarda como
// punto de reaparición (y restaura el calor) y al morir el jugador reaparece ahí con la transición del reloj.
// Después el usuario entregó el dibujo ("ZONA DE REAPARICION NIVEL 2.png": repisa con tienda, tendedero y un pico),
// así que el menú también pone ese dibujo con su hitbox:
// - El cuadrado sigue siendo la lógica (trigger + Checkpoint), con su SpriteRenderer gris DESACTIVADO (el cambio de
//   color gris/azul del checkpoint ya no se ve; el dibujo no cambia de color).
// - El dibujo va en "Arte Escenario 3" como "Zona de reaparición (dibujo)", a la escala de las piezas (100 PPU,
//   escala 1), colocado para que el suelo de la repisa quede justo en el borde de abajo del cuadrado.
// - Hitbox: el cuerpo de la repisa, sólido, con el suelo plano (capa Escenario, Merge en el Composite). La tienda, el
//   tendedero, la aguja de hielo y el pico son decorado (sin colisión).
// - "Punto de reaparición" (hijo del cuadrado) en el suelo, en el centro de abajo del cuadrado.
// Usa el objeto SELECCIONADO; si no, uno llamado "Zona de reaparición" con Checkpoint, o uno "Square"/"Cuadrado" sin scripts.
// Si el dibujo ya existe no lo mueve (respeta ajustes a mano): solo rehace su hitbox.
// Menú: Degelo → Convertir el cuadrado gris en zona de reaparición
public static class RespawnZoneSetup
{
    const string ZoneName = "Zona de reaparición";
    const string ArtName = "Zona de reaparición (dibujo)";
    const string ArtPath = "Assets/_Sprites/NIVEL 1/CAPA JUGABLE/ZONA DE REAPARICION NIVEL 2.png";
    const string RootName = "Arte Escenario 3";
    const float ArtScale = 1f;
    const int SortingOrder = -3;

    // Punto del suelo de la repisa (unidades locales del dibujo) que va en el borde de abajo del cuadrado
    static readonly Vector2 FloorPoint = new Vector2(2.52f, 2.88f);

    // Hasta dónde baja la roca de la repisa (el dibujo del 16/12 acaba más arriba, en el suelo de piedra de la pieza 2)
    public const float BottomY = -11.6f;

    public static readonly float[] Platform =
    {
        -6.98f, 2.88f, 20.47f, 2.88f, 20.47f, 1.48f, 20.46f, 0.48f, 19.63f, -0.52f, 19.17f, -1.52f, 18.59f, -2.52f,
        17.94f, -3.52f, 17.62f, -4.52f, 17.4f, -6.52f, 17.32f, -8.52f, 17.3f, -9.52f, 17.21f, -10.52f, 17.03f, -11.52f,
        16.97f, BottomY, 8.51f, BottomY, -2.87f, BottomY, -3.02f, BottomY, -3.3f, BottomY, -3.49f, -11.52f, -3.24f, -10.52f,
        -0.48f, -9.52f, 0.14f, -8.52f, 0.32f, -6.52f, 0.36f, -4.52f, -0.7f, -3.52f, -1.99f, -2.52f, -3.58f, -1.52f,
        -5.04f, -0.52f, -5.6f, 0.48f, -6.43f, 1.48f, -6.9f, 2.48f
    };

    [MenuItem("Degelo/Convertir el cuadrado gris en zona de reaparición")]
    private static void Setup()
    {
        if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog(ZoneName, "Sal del modo Play primero.", "OK"); return; }

        GameObject go = FindZone();
        if (go == null)
        {
            EditorUtility.DisplayDialog(ZoneName,
                "Selecciona el cuadrado gris en la Hierarchy (o en la escena) y vuelve a usar este menú.", "OK");
            return;
        }
        GameObject root = GameObject.Find(RootName);
        int solidLayer = LayerMask.NameToLayer("Escenario");
        if (root == null || solidLayer < 0) { EditorUtility.DisplayDialog(ZoneName, $"No encuentro {RootName} o la capa Escenario.", "OK"); return; }

        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName(ZoneName);
        Undo.RecordObject(go, "Nombre");
        go.name = ZoneName;

        SpriteRenderer square = go.GetComponent<SpriteRenderer>();
        Bounds b = square.bounds;
        Undo.RecordObject(square, "Cuadrado");
        square.enabled = false;

        Collider2D col = go.GetComponent<Collider2D>();
        if (col == null) col = Undo.AddComponent<BoxCollider2D>(go);
        Undo.RecordObject(col, "Trigger");
        col.isTrigger = true;

        Checkpoint cp = go.GetComponent<Checkpoint>();
        if (cp == null) cp = Undo.AddComponent<Checkpoint>(go);

        Transform spawn = go.transform.Find("Punto de reaparición");
        if (spawn == null)
        {
            var sp = new GameObject("Punto de reaparición");
            Undo.RegisterCreatedObjectUndo(sp, "Punto");
            sp.transform.SetParent(go.transform, false);
            spawn = sp.transform;
        }
        Vector3 floorWorld = new Vector3(b.center.x, b.min.y, go.transform.position.z);
        Undo.RecordObject(spawn, "Punto");
        spawn.position = floorWorld + Vector3.up * 0.05f;
        Undo.RecordObject(cp, "Checkpoint");
        cp.spawnPoint = spawn;

        // Dibujo
        TextureImporter imp = AssetImporter.GetAtPath(ArtPath) as TextureImporter;
        if (imp == null) { EditorUtility.DisplayDialog(ZoneName, $"No encuentro {ArtPath}.", "OK"); return; }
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

        Transform art = root.transform.Find(ArtName);
        bool created = art == null;
        if (created)
        {
            var a = new GameObject(ArtName);
            Undo.RegisterCreatedObjectUndo(a, "Dibujo");
            a.transform.SetParent(root.transform, false);
            a.transform.localScale = Vector3.one * ArtScale;
            var sr = a.AddComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(ArtPath);
            sr.sortingOrder = SortingOrder;
            art = a.transform;
            art.position = Vector3.zero;
            art.position = floorWorld - art.TransformVector(FloorPoint);
        }

        Transform oldGroup = art.Find("Hitboxes");
        if (oldGroup != null) Undo.DestroyObjectImmediate(oldGroup.gameObject);
        var group = new GameObject("Hitboxes");
        Undo.RegisterCreatedObjectUndo(group, "Hitboxes");
        group.transform.SetParent(art, false);
        group.layer = solidLayer;
        var hb = new GameObject("Repisa");
        Undo.RegisterCreatedObjectUndo(hb, "Repisa");
        hb.transform.SetParent(group.transform, false);
        hb.layer = solidLayer;
        var pts = new Vector2[Platform.Length / 2];
        for (int i = 0; i < pts.Length; i++) pts[i] = new Vector2(Platform[i * 2], Platform[i * 2 + 1]);
        var poly = hb.AddComponent<PolygonCollider2D>();
        poly.pathCount = 1;
        poly.SetPath(0, pts);
        poly.compositeOperation = Collider2D.CompositeOperation.Merge;

        CompositeCollider2D composite = root.GetComponent<CompositeCollider2D>();
        if (composite != null) composite.GenerateGeometry();

        EditorSceneManager.MarkSceneDirty(go.scene);
        Selection.activeGameObject = go;
        EditorUtility.DisplayDialog(ZoneName,
            "Listo: el cuadrado es la zona de reaparición (checkpoint, ahora invisible) y " +
            (created ? "he puesto el dibujo con su suelo justo debajo del cuadrado." : "el dibujo ya existía: no lo he movido, solo he rehecho su hitbox.") +
            "\nSuelo de la repisa sólido y plano; la tienda y el pico son decorado.\n\nGuarda la escena con Ctrl+S.", "OK");
    }

    // Vuelve a poner el dibujo de la plataforma inicial en el Nivel 2 si se ha borrado (16/12): mismo sitio y escala
    // que "Arte Nivel 2" (que se montó tomándola de ancla), detrás de la pieza 2 y con su suelo sólido.
    [MenuItem("Degelo/Poner la plataforma inicial del Nivel 2")]
    private static void RestoreLevel2Art()
    {
        const string title = "Plataforma inicial del Nivel 2";
        if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog(title, "Sal del modo Play primero.", "OK"); return; }
        GameObject anchor = GameObject.Find("Arte Nivel 2"), root = GameObject.Find(RootName);
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(ArtPath);
        int solidLayer = LayerMask.NameToLayer("Escenario");
        if (anchor == null || root == null || sprite == null || solidLayer < 0)
        {
            EditorUtility.DisplayDialog(title, "Abre primero la escena Nivel2.", "OK");
            return;
        }

        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName(title);
        Transform old = root.transform.Find(ArtName);   // la encuentra aunque esté desactivada
        if (old != null) Undo.DestroyObjectImmediate(old.gameObject);

        var art = new GameObject(ArtName);
        art.layer = solidLayer;
        art.transform.SetPositionAndRotation(anchor.transform.position, anchor.transform.rotation);
        art.transform.localScale = anchor.transform.lossyScale;
        art.transform.SetParent(root.transform, true);
        var sr = art.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = -13;   // entre la pieza 3 (-14) y la 2 (-12)

        var group = new GameObject("Hitboxes");
        group.layer = solidLayer;
        group.transform.SetParent(art.transform, false);
        var hb = new GameObject("Repisa");
        hb.layer = solidLayer;
        hb.transform.SetParent(group.transform, false);
        var pts = new Vector2[Platform.Length / 2];
        for (int i = 0; i < pts.Length; i++) pts[i] = new Vector2(Platform[i * 2], Platform[i * 2 + 1]);
        var poly = hb.AddComponent<PolygonCollider2D>();
        poly.pathCount = 1;
        poly.SetPath(0, pts);
        CompositeCollider2D composite = root.GetComponent<CompositeCollider2D>();
        if (composite != null)
        {
            poly.compositeOperation = Collider2D.CompositeOperation.Merge;
            composite.GenerateGeometry();
        }
        Undo.RegisterCreatedObjectUndo(art, title);

        EditorSceneManager.MarkSceneDirty(art.scene);
        Selection.activeGameObject = art;
        if (SceneView.lastActiveSceneView != null) SceneView.lastActiveSceneView.FrameSelected();
        EditorUtility.DisplayDialog(title, "Listo: la plataforma está en su sitio, con su suelo sólido.\n\nGuarda la escena con Ctrl+S.", "OK");
    }
    private static GameObject FindZone()
    {
        GameObject sel = Selection.activeGameObject;
        if (sel != null && sel.GetComponent<SpriteRenderer>() != null && sel.name != ArtName) return sel;

        GameObject found = null;
        foreach (var c in Object.FindObjectsByType<Checkpoint>(FindObjectsInactive.Exclude))
            if (c.gameObject.name == ZoneName) return c.gameObject;
        foreach (var sr in Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Exclude))
        {
            string n = sr.gameObject.name.ToLowerInvariant();
            if ((n.StartsWith("square") || n.StartsWith("cuadrado")) && sr.GetComponents<MonoBehaviour>().Length == 0)
            {
                if (found != null) return null;   // hay más de uno: que lo elija el usuario
                found = sr.gameObject;
            }
        }
        return found;
    }
}
