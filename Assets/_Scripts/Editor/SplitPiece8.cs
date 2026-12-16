using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Parte piezas del Nivel 2 en dos con un corte vertical (16/12, a petición del usuario): _izq y _der.
// - N2_8: corte en x = 1700 px, donde solo cruza el suelo. - N2_7: justo por la mitad (x = 2048 px).
// Se parte de la pieza que hay en la escena: mismo sitio, escala, orden y colisiones (cortadas por la misma línea).
// La pieza entera se quita de la escena, pero su PNG sigue en la carpeta. "Montar escenario del Nivel 2" la volvería a poner entera.
// Menús: Degelo → Partir N2_7 / N2_8 en izquierda y derecha
public static class SplitPiece8
{
    const string Folder = "Assets/_Sprites/NIVEL 2/CAPA JUGABLE/";
    const string Title = "Partir pieza del Nivel 2";
    const float CanvasPx = 4096f;   // ancho de la pieza entera

    [MenuItem("Degelo/Partir N2_7 en izquierda y derecha")]
    private static void Split7() => Run("N2_7", 2048f);
    [MenuItem("Degelo/Partir N2_8 en izquierda y derecha")]
    private static void Split8() => Run("N2_8", 1700f);

    // Las dos mitades se solapan 2 px en el dibujo para que no se vea una raya entre ellas
    private static void Run(string piece, float cutPx)
    {
        if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog(Title, "Sal del modo Play primero.", "OK"); return; }
        GameObject source = GameObject.Find(piece);
        if (source == null)
        {
            EditorUtility.DisplayDialog(Title, $"No encuentro {piece}. Abre la escena Nivel2 (si ya está partida, no hay nada que hacer).", "OK");
            return;
        }
        string leftName = piece + "_izq", rightName = piece + "_der";
        Sprite left = Import(leftName), right = Import(rightName);
        if (left == null || right == null) { EditorUtility.DisplayDialog(Title, $"Faltan las imágenes {leftName} o {rightName}.", "OK"); return; }

        // Línea de corte y centro de cada mitad, en unidades locales de la pieza entera
        float cutX = (cutPx - CanvasPx * 0.5f) / 100f;
        float leftCenter = ((cutPx + 2f) * 0.5f - CanvasPx * 0.5f) / 100f;
        float rightCenter = ((cutPx + CanvasPx) * 0.5f - CanvasPx * 0.5f) / 100f;

        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName(Title);
        CompositeCollider2D composite = source.GetComponentInParent<CompositeCollider2D>();
        GameObject a = BuildHalf(source, left, leftName, leftCenter, cutX, true);
        GameObject b = BuildHalf(source, right, rightName, rightCenter, cutX, false);
        Undo.DestroyObjectImmediate(source);
        if (composite != null) composite.GenerateGeometry();

        EditorSceneManager.MarkSceneDirty(a.scene);
        Selection.objects = new Object[] { a, b };
        EditorUtility.DisplayDialog(Title, $"Listo: {piece} son ahora {leftName} y {rightName}, en el mismo sitio.\n\nGuarda la escena con Ctrl+S.", "OK");
    }

    private static GameObject BuildHalf(GameObject source, Sprite sprite, string name, float centerX, float cutX, bool keepLeft)
    {
        var go = new GameObject(name);
        go.layer = source.layer;
        go.transform.SetParent(source.transform.parent, false);
        go.transform.localScale = source.transform.localScale;
        go.transform.localRotation = source.transform.localRotation;
        go.transform.position = source.transform.TransformPoint(new Vector3(centerX, 0f, 0f));

        var from = source.GetComponent<SpriteRenderer>();
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sharedMaterial = from.sharedMaterial;
        sr.color = from.color;
        sr.sortingLayerID = from.sortingLayerID;
        sr.sortingOrder = from.sortingOrder;

        var group = new GameObject("Hitboxes");
        group.layer = source.layer;
        group.transform.SetParent(go.transform, false);
        foreach (PolygonCollider2D poly in source.GetComponentsInChildren<PolygonCollider2D>(true))
        {
            var outlines = new List<Vector2[]>();
            for (int p = 0; p < poly.pathCount; p++)
            {
                Vector2[] pts = poly.GetPath(p);
                for (int i = 0; i < pts.Length; i++)
                    pts[i] = source.transform.InverseTransformPoint(poly.transform.TransformPoint(pts[i] + poly.offset));
                outlines.Add(pts);
            }
            List<Vector2[]> paths = Clip(outlines, cutX, keepLeft);
            foreach (Vector2[] path in paths)
                for (int i = 0; i < path.Length; i++) path[i].x -= centerX;
            if (paths.Count == 0) continue;

            // Copia del original para conservar la capa, el trigger y SpikeHazard si lo tiene
            GameObject copy = Object.Instantiate(poly.gameObject, group.transform);
            copy.name = poly.gameObject.name;
            copy.transform.localPosition = Vector3.zero;
            copy.transform.localRotation = Quaternion.identity;
            copy.transform.localScale = Vector3.one;
            var target = copy.GetComponent<PolygonCollider2D>();
            target.offset = Vector2.zero;
            target.pathCount = paths.Count;
            for (int p = 0; p < paths.Count; p++) target.SetPath(p, paths[p]);
        }
        Undo.RegisterCreatedObjectUndo(go, Title);
        return go;
    }

    // Recorta una figura (contorno y huecos) por la línea vertical cutX. Si la línea la cruza varias veces,
    // cada tramo de roca queda como un contorno aparte, bien cerrado.
    private static List<Vector2[]> Clip(List<Vector2[]> outlines, float cutX, bool keepLeft)
    {
        var result = new List<Vector2[]>();
        var chains = new List<List<Vector2>>();   // trozos de contorno que quedan dentro, de corte a corte
        foreach (Vector2[] pts in outlines)
        {
            int n = pts.Length, start = -1;
            bool Inside(int i) => keepLeft ? pts[i % n].x < cutX : pts[i % n].x >= cutX;
            for (int i = 0; i < n && start < 0; i++) if (!Inside(i) && Inside(i + 1)) start = i;
            if (start < 0)   // la línea no lo cruza: entero o nada
            {
                if (Inside(0)) result.Add((Vector2[])pts.Clone());
                continue;
            }
            List<Vector2> chain = null;
            for (int k = 0; k < n; k++)
            {
                int i = start + k;
                Vector2 a = pts[i % n], b = pts[(i + 1) % n];
                bool inA = Inside(i), inB = Inside(i + 1);
                if (inA != inB)
                {
                    var cross = new Vector2(cutX, Mathf.Lerp(a.y, b.y, (cutX - a.x) / (b.x - a.x)));
                    if (inB) chain = new List<Vector2> { cross };
                    else { chain.Add(cross); chains.Add(chain); chain = null; }
                }
                if (inB) chain.Add(b);
            }
        }

        // Los cortes, ordenados por altura, van de dos en dos: entre cada pareja hay roca
        var ends = new List<(float y, int chain, bool first)>();
        for (int c = 0; c < chains.Count; c++)
        {
            ends.Add((chains[c][0].y, c, true));
            ends.Add((chains[c][chains[c].Count - 1].y, c, false));
        }
        ends.Sort((p, q) => p.y.CompareTo(q.y));

        var used = new bool[chains.Count];
        for (int c = 0; c < chains.Count; c++)
        {
            if (used[c]) continue;
            var loop = new List<Vector2>();
            int current = c;
            bool forward = true;
            while (!used[current])
            {
                used[current] = true;
                var part = new List<Vector2>(chains[current]);
                if (!forward) part.Reverse();
                loop.AddRange(part);
                int end = ends.FindIndex(x => x.chain == current && x.first != forward);
                var next = ends[end ^ 1];
                current = next.chain;
                forward = next.first;
            }
            if (loop.Count >= 3) result.Add(loop.ToArray());
        }
        return result;
    }

    private static Sprite Import(string name)
    {
        string path = Folder + name + ".png";
        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp == null) return null;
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
        imp.wrapMode = TextureWrapMode.Clamp;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
}