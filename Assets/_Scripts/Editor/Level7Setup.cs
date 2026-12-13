using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Corrección de la pieza 7 del Nivel 1 (13/12, a petición del usuario): el dibujo nuevo (7.png) alarga la columna
// de la derecha hacia abajo, hasta donde estaba la columna gris de prueba.
// El PNG y su pivote ya están puestos (el techo queda donde estaba). Este menú:
//  1. Añade a 7_1/Hitboxes un polígono sólido "Columna nueva (7c)" con el contorno de la columna nueva
//     (copia los ajustes de "Techo inferior y columna"; el Composite los une).
//  2. Desactiva (no borra) los objetos grises que quedan tapados por la columna nueva.
// Se puede repetir: rehace el polígono. Menú: Degelo → Colocar corrección de la pieza 7
public static class Level7Setup
{
    const string RootName = "Arte Escenario 3";
    const string PieceName = "7_1";
    const string NewName = "Columna nueva (7c)";

    // Contorno en píxeles de 7.png (x a la derecha, y hacia abajo), medido fila a fila del dibujo
    static readonly float[] Px =
    {
        1729, 1450, 1722, 1500, 1722, 1550, 1728, 1600, 1733, 1650, 1712, 1700, 1708, 1750, 1716, 1800, 1724, 1850,
        1720, 1900, 1700, 1950, 1704, 2000, 1704, 2050, 1715, 2100, 1726, 2150, 1725, 2200, 1734, 2250, 1744, 2300,
        1750, 2340, 2005, 2345, 2012, 2450, 2011, 2500, 2009, 2550, 2015, 2600, 2020, 2650, 2021, 2700, 2007, 2750,
        2013, 2800, 2017, 2850, 2011, 2900, 2012, 2975, 2262, 2975, 2277, 2900, 2278, 2850, 2278, 2800, 2284, 2750,
        2285, 2700, 2286, 2650, 2291, 2600, 2291, 2550, 2285, 2500, 2281, 2450, 2276, 2400, 2272, 2350, 2271, 2300,
        2267, 2250, 2268, 2200, 2269, 2150, 2276, 2100, 2281, 2050, 2289, 2000, 2297, 1950, 2298, 1900, 2273, 1850,
        2266, 1800, 2282, 1750, 2321, 1700, 2315, 1650, 2329, 1600, 2331, 1550, 2304, 1500, 2286, 1450, 2000, 1440
    };
    // Pivote del sprite 7_1 en píxeles de 7.png (desde arriba a la izquierda) y píxeles por unidad
    const float PivotX = 1188.5f, PivotY = 1146.5f, PPU = 100f;

    public static Vector2[] Points()
    {
        var pts = new Vector2[Px.Length / 2];
        for (int i = 0; i < pts.Length; i++)
            pts[i] = new Vector2((Px[i * 2] - PivotX) / PPU, (PivotY - Px[i * 2 + 1]) / PPU);
        return pts;
    }

    [MenuItem("Degelo/Colocar corrección de la pieza 7")]
    private static void Setup()
    {
        if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("Pieza 7", "Sal del modo Play primero.", "OK"); return; }
        GameObject root = GameObject.Find(RootName);
        Transform piece = root != null ? root.transform.Find(PieceName) : null;
        Transform group = piece != null ? piece.Find("Hitboxes") : null;
        Transform model = group != null ? group.Find("Techo inferior y columna") : null;
        if (model == null)
        {
            EditorUtility.DisplayDialog("Pieza 7", $"No encuentro {RootName}/{PieceName}/Hitboxes/Techo inferior y columna.", "OK");
            return;
        }

        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName("Colocar corrección de la pieza 7");
        var report = new StringBuilder();

        // 1. Polígono de la columna nueva
        Transform old = group.Find(NewName);
        if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
        GameObject go = Object.Instantiate(model.gameObject, group);
        go.name = NewName;
        Undo.RegisterCreatedObjectUndo(go, "Hitbox columna nueva");
        PolygonCollider2D poly = go.GetComponent<PolygonCollider2D>();
        poly.pathCount = 1;
        poly.SetPath(0, Points());
        CompositeCollider2D composite = root.GetComponent<CompositeCollider2D>();
        if (composite != null) composite.GenerateGeometry();
        Physics2D.SyncTransforms();
        Bounds area = poly.bounds;
        report.AppendLine($"Hitbox de la columna nueva: x {area.min.x:0.00}..{area.max.x:0.00}, y {area.min.y:0.00}..{area.max.y:0.00}");

        // 2. Objetos grises tapados por la columna nueva (de prueba): se desactivan
        Transform player = Object.FindAnyObjectByType<PlayerController>(FindObjectsInactive.Include)?.transform;
        var done = new HashSet<GameObject>();
        foreach (SpriteRenderer sr in Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Exclude))
        {
            GameObject o = sr.gameObject;
            if (!sr.enabled || done.Contains(o) || o.transform.IsChildOf(piece)) continue;
            // Solo bloques simples (dibujo + collider); nada con scripts (pingüinos, checkpoints...)
            if (o.GetComponent<MonoBehaviour>() != null || o.transform.childCount > 0) continue;
            if (player != null && o.transform.IsChildOf(player)) continue;
            string path = sr.sprite != null ? AssetDatabase.GetAssetPath(sr.sprite) : "";
            if (path.StartsWith("Assets/_Sprites/")) continue;   // dibujos de verdad (piezas, fondos, pingüinos...)
            Bounds b = sr.bounds;
            float own = b.size.x * b.size.y;
            if (own <= 0f) continue;
            float ix = Mathf.Min(b.max.x, area.max.x) - Mathf.Max(b.min.x, area.min.x);
            float iy = Mathf.Min(b.max.y, area.max.y) - Mathf.Max(b.min.y, area.min.y);
            if (ix <= 0f || iy <= 0f || ix * iy < own * 0.4f) continue;
            Undo.RecordObject(o, "Desactivar gris");
            o.SetActive(false);
            done.Add(o);
            report.AppendLine($"Desactivado (gris de prueba): {PathOf(o.transform)}  x {b.min.x:0.00}..{b.max.x:0.00}, y {b.min.y:0.00}..{b.max.y:0.00}");
        }
        if (done.Count == 0) report.AppendLine("No he encontrado ningún objeto gris en esa zona: si sigue ahí, desactívalo a mano.");

        EditorSceneManager.MarkSceneDirty(root.scene);
        Selection.activeGameObject = piece.gameObject;
        Debug.Log("Pieza 7:\n" + report);
        EditorUtility.DisplayDialog("Pieza 7", report + "\nGuarda la escena con Ctrl+S.", "OK");
    }

    private static string PathOf(Transform t) => t.parent == null ? t.name : PathOf(t.parent) + "/" + t.name;
}
