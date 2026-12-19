using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Disimula las uniones entre las piezas del Nivel 1 (Assets/_Sprites/NIVEL 1/CAPA JUGABLE):
//  1. Busca en cada PNG los bordes cortados en recto (horizontales o verticales, de al menos MinCutLength
//     píxeles). El hielo dibujado nunca es tan recto, así que solo se tocan los cortes.
//  2. Los difumina hacia dentro (FeatherPixels) para que se fundan con la pieza de debajo o con el fondo.
//  3. Importa las imágenes a buena calidad (sin reducir a 2048 y sin compresión fuerte): si cada pieza
//     se reducía distinto, unas salían más borrosas que otras y el corte se notaba.
//  4. Ordena las piezas para que el corte difuminado quede ENCIMA de la pieza con la que se junta.
// Los originales se guardan en <proyecto>/OriginalesSinSuavizar y siempre se parte de ellos,
// así que se puede ejecutar las veces que haga falta (también al añadir piezas nuevas).
// Menú: Degelo → Disimular uniones del Nivel 1
public static class LevelSeamBlender
{
    const string PiecesFolder = "Assets/_Sprites/NIVEL 1/CAPA JUGABLE";
    const string LevelFolder = "Assets/_Sprites/NIVEL 1";
    const string BackupRoot = "OriginalesSinSuavizar";   // fuera de Assets: Unity no lo importa

    const int MinCutLength = 100;   // píxeles seguidos en línea recta para considerarlo un corte
    const int MaxGap = 2;           // huecos permitidos dentro de un corte
    const int FeatherPixels = 48;   // anchura del difuminado (180 píxeles = 1 unidad del juego)

    // Orden de dibujo de las piezas (el plano jugable va en -5; el pingüino en 0).
    // La 7 (techo con columna) va debajo de la 2 para que el corte del suelo de la 2 se funda sobre ella,
    // y la 4 (columna con pinchos) encima de la 2 para que su base cortada se funda sobre la repisa.
    const int DefaultOrder = -5;
    static readonly Dictionary<string, int> OrderByPiece = new Dictionary<string, int> { { "7", -6 }, { "4", -4 } };

    [MenuItem("Degelo/Disimular uniones del Nivel 1")]
    private static void Run()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Uniones del Nivel 1", "Sal del modo Play primero.", "OK");
            return;
        }
        if (!Directory.Exists(PiecesFolder))
        {
            EditorUtility.DisplayDialog("Uniones del Nivel 1", $"No se encuentra la carpeta {PiecesFolder}.", "OK");
            return;
        }

        // ---------- 1 y 2. Difuminar los cortes rectos ----------
        string[] pieces = Directory.GetFiles(PiecesFolder, "*.png");
        int totalCuts = 0;
        var report = new List<string>();
        try
        {
            for (int p = 0; p < pieces.Length; p++)
            {
                string path = pieces[p].Replace('\\', '/');
                EditorUtility.DisplayProgressBar("Uniones del Nivel 1", Path.GetFileName(path), (float)p / pieces.Length);

                // Siempre se parte del original (si no hay copia, se hace ahora)
                string backup = Path.Combine(BackupRoot, path.Substring("Assets/".Length));
                if (!File.Exists(backup))
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(backup));
                    File.Copy(path, backup);
                }

                Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                tex.LoadImage(File.ReadAllBytes(backup));
                Color32[] px = tex.GetPixels32();
                int w = tex.width, h = tex.height;

                List<Cut> cuts = DetectCuts(px, w, h);
                Feather(px, w, h, cuts);
                totalCuts += cuts.Count;
                report.Add($"{Path.GetFileName(path)}: {cuts.Count} cortes");

                tex.SetPixels32(px);
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
            }
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }

        // ---------- 3. Calidad de importación de todo el Nivel 1 ----------
        foreach (string file in Directory.GetFiles(LevelFolder, "*.png", SearchOption.AllDirectories))
        {
            string path = file.Replace('\\', '/');
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) continue;
            importer.maxTextureSize = 4096;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.SaveAndReimport();   // también recoge los PNG difuminados
        }

        // ---------- 4. Orden de dibujo de las piezas en la escena ----------
        int ordered = 0;
        foreach (SpriteRenderer sr in Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include))
        {
            if (sr.sprite == null) continue;
            string spritePath = AssetDatabase.GetAssetPath(sr.sprite);
            if (!spritePath.StartsWith(PiecesFolder + "/")) continue;
            string piece = Path.GetFileNameWithoutExtension(spritePath);
            int order = OrderByPiece.TryGetValue(piece, out int o) ? o : DefaultOrder;
            if (sr.sortingOrder == order) continue;
            Undo.RecordObject(sr, "Ordenar piezas del Nivel 1");
            sr.sortingOrder = order;
            EditorSceneManager.MarkSceneDirty(sr.gameObject.scene);
            ordered++;
        }

        Debug.Log("Uniones del Nivel 1 — " + string.Join(", ", report) + $". Piezas reordenadas: {ordered}. " +
                  $"Originales sin difuminar en {Path.GetFullPath(BackupRoot)}");
        EditorUtility.DisplayDialog("Uniones del Nivel 1",
            $"Hecho: {totalCuts} cortes difuminados en {pieces.Length} piezas.\n\n" +
            "Guarda la escena con Ctrl+S y dale a Play para verlo.\n\n" +
            $"Los originales están en la carpeta \"{BackupRoot}\" del proyecto.", "OK");
    }

    // ---------------- Detección de cortes rectos ----------------
    // side: 0 = fila con transparente en la fila anterior, 1 = en la siguiente,
    //       2 = columna con transparente a la izquierda, 3 = a la derecha
    internal struct Cut { public int side, line, from, to; }

    private static bool Opaque(Color32[] px, int w, int h, int x, int y) =>
        x >= 0 && y >= 0 && x < w && y < h && px[y * w + x].a > 128;

    private static bool IsEdge(Color32[] px, int w, int h, int x, int y, int side)
    {
        if (!Opaque(px, w, h, x, y)) return false;
        switch (side)
        {
            case 0: return !Opaque(px, w, h, x, y - 1);
            case 1: return !Opaque(px, w, h, x, y + 1);
            case 2: return !Opaque(px, w, h, x - 1, y);
            default: return !Opaque(px, w, h, x + 1, y);
        }
    }

    internal static List<Cut> DetectCuts(Color32[] px, int w, int h, int minLength = MinCutLength)
    {
        var cuts = new List<Cut>();
        for (int side = 0; side < 4; side++)
        {
            bool horizontal = side < 2;
            int lines = horizontal ? h : w, length = horizontal ? w : h;
            for (int line = 0; line < lines; line++)
            {
                int start = -1, last = -1;
                for (int i = 0; i < length; i++)
                {
                    bool edge = horizontal ? IsEdge(px, w, h, i, line, side) : IsEdge(px, w, h, line, i, side);
                    if (!edge) continue;
                    if (start < 0 || i - last > MaxGap + 1)
                    {
                        AddCut(cuts, side, line, start, last, minLength);
                        start = i;
                    }
                    last = i;
                }
                AddCut(cuts, side, line, start, last, minLength);
            }
        }
        return cuts;
    }

    private static void AddCut(List<Cut> cuts, int side, int line, int start, int last, int minLength)
    {
        if (start >= 0 && last - start + 1 >= minLength)
            cuts.Add(new Cut { side = side, line = line, from = start, to = last });
    }

    // Difumina hacia dentro: alfa 0 en el corte y normal a FeatherPixels de distancia.
    // En los extremos de cada corte el difuminado se estrecha para no dejar escalones.
    internal static void Feather(Color32[] px, int w, int h, List<Cut> cuts, int feather = FeatherPixels)
    {
        var factor = new float[w * h];
        for (int i = 0; i < factor.Length; i++) factor[i] = 1f;

        foreach (Cut c in cuts)
        {
            bool horizontal = c.side < 2;
            int inward = (c.side == 0 || c.side == 2) ? 1 : -1;
            int taper = Mathf.Min(feather, (c.to - c.from + 1) / 4);
            for (int i = c.from; i <= c.to; i++)
            {
                int toEnd = Mathf.Min(i - c.from, c.to - i);
                int radius = taper > 0 && toEnd < taper
                    ? Mathf.Max(1, feather * (toEnd + 1) / (taper + 1))
                    : feather;
                for (int k = 0; k < radius; k++)
                {
                    int x = horizontal ? i : c.line + inward * k;
                    int y = horizontal ? c.line + inward * k : i;
                    if (x < 0 || y < 0 || x >= w || y >= h) break;
                    float t = (k + 0.5f) / radius;
                    float f = t * t * (3f - 2f * t);   // suave (smoothstep)
                    int idx = y * w + x;
                    if (f < factor[idx]) factor[idx] = f;
                }
            }
        }

        for (int i = 0; i < px.Length; i++)
            if (factor[i] < 1f) px[i].a = (byte)(px[i].a * factor[i]);
    }
}
