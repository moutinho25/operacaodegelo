using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Pone el dibujo de la mochila (cueva con rocas a la izquierda y hueco a la derecha) en PainelMochila
// y recoloca lo que ya había encima:
//  - Grelha (los pingüinos) sobre las rocas de la cueva izquierda.
//  - Inspecao (Observar / Purgar) y Detalhes en la cueva de la derecha.
//  - El título "Mochila" arriba de la cueva de la derecha.
// Los textos pasan a color claro para leerse sobre el fondo oscuro.
// Los pingüinos dibujados dentro de la mochila se pondrán más adelante (cuando estén los sprites de los pingüinos).
// Menú: Degelo → Montar dibujo de la mochila (se puede repetir).
public static class BackpackArtSetup
{
    const string SpritePath = "Assets/_Sprites/Mochila/Mochila_Interfaz.png";
    const string ArtName = "Interfaz";

    // Posiciones en píxeles del dibujo (1920x1080, desde arriba a la izquierda), medidas a ojo sobre el dibujo
    static readonly Vector2 GridCenter = new Vector2(640f, 630f);      // rocas de la cueva izquierda
    static readonly Vector2 GridSize = new Vector2(900f, 600f);
    static readonly Vector2 InspectCenter = new Vector2(1555f, 650f);  // cueva de la derecha
    static readonly Vector2 DetailsCenter = new Vector2(1555f, 300f);
    static readonly Vector2 DetailsSize = new Vector2(440f, 120f);
    static readonly Vector2 TitleCenter = new Vector2(1555f, 180f);
    static readonly Vector2 TitleSize = new Vector2(440f, 80f);

    static readonly Color TextColor = new Color(0.88f, 0.94f, 1f);
    static readonly Color InspectBackground = new Color(0f, 0f, 0f, 0.35f);

    [MenuItem("Degelo/Montar dibujo de la mochila")]
    private static void Setup()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Mochila", "Sal del modo Play primero.", "OK");
            return;
        }

        Sprite art = ImportSprite(SpritePath);
        if (art == null) return;

        BackpackUI ui = Object.FindAnyObjectByType<BackpackUI>(FindObjectsInactive.Include);
        if (ui == null || ui.panel == null)
        {
            EditorUtility.DisplayDialog("Mochila", "No hay ningún BackpackUI con 'Panel' asignado en la escena abierta.", "OK");
            return;
        }

        RectTransform panel = ui.panel.GetComponent<RectTransform>();

        // ---------- 1. Fondo: negro opaco detrás y el dibujo encima (sin deformar) ----------
        Image panelImage = ui.panel.GetComponent<Image>();
        if (panelImage != null)
        {
            Undo.RecordObject(panelImage, "Mochila");
            panelImage.sprite = null;
            panelImage.color = Color.black;
        }

        Transform old = panel.Find(ArtName);
        if (old != null) Undo.DestroyObjectImmediate(old.gameObject);

        GameObject artObject = new GameObject(ArtName, typeof(RectTransform), typeof(Image));
        Undo.RegisterCreatedObjectUndo(artObject, "Mochila");
        RectTransform artRect = artObject.GetComponent<RectTransform>();
        artRect.SetParent(panel, false);
        artRect.SetAsFirstSibling();   // detrás de todo lo demás
        artRect.anchorMin = Vector2.zero;
        artRect.anchorMax = Vector2.one;
        artRect.offsetMin = artRect.offsetMax = Vector2.zero;
        Image artImage = artObject.GetComponent<Image>();
        artImage.sprite = art;
        artImage.preserveAspect = true;
        artImage.raycastTarget = false;

        // ---------- 2. Recolocar lo que hay encima ----------
        if (ui.grid != null)
            Place(ui.grid, GridCenter, GridSize);

        PenguinInspectionUI inspection = Object.FindAnyObjectByType<PenguinInspectionUI>(FindObjectsInactive.Include);
        RectTransform inspectRect = FindChildContaining(panel, inspection != null ? inspection.infoLabel : null);
        if (inspectRect != null && inspectRect != ui.grid)
        {
            Place(inspectRect, InspectCenter, inspectRect.rect.size);
            Image bg = inspectRect.GetComponent<Image>();
            if (bg != null)
            {
                Undo.RecordObject(bg, "Mochila");
                bg.color = InspectBackground;
            }
        }

        if (ui.detailsLabel != null)
        {
            Place(ui.detailsLabel.rectTransform, DetailsCenter, DetailsSize);
            Undo.RecordObject(ui.detailsLabel, "Mochila");
            ui.detailsLabel.alignment = TextAlignmentOptions.Center;
        }

        // ---------- 3. Título y colores de los textos ----------
        foreach (TMP_Text text in panel.GetComponentsInChildren<TMP_Text>(true))
        {
            if (text.GetComponentInParent<Button>(true) != null) continue;   // los textos de los botones no se tocan
            if (ui.grid != null && text.transform.IsChildOf(ui.grid)) continue;
            Undo.RecordObject(text, "Mochila");
            text.color = TextColor;

            // El título es un hijo directo del panel que no es ninguno de los anteriores
            if (text.transform.parent == panel && text != ui.detailsLabel)
            {
                Place(text.rectTransform, TitleCenter, TitleSize);
                text.alignment = TextAlignmentOptions.Center;
            }
        }

        EditorSceneManager.MarkSceneDirty(panel.gameObject.scene);
        Selection.activeGameObject = ui.panel;
        Debug.Log("Mochila montada: dibujo de fondo en 'PainelMochila/Interfaz', pingüinos sobre las rocas, inspección en la cueva derecha. Guarda la escena (Ctrl+S).");
    }

    // Hijo directo del panel que contiene 'target' (o null)
    private static RectTransform FindChildContaining(RectTransform panel, Component target)
    {
        if (target == null) return null;
        Transform t = target.transform;
        while (t != null && t.parent != panel) t = t.parent;
        return t as RectTransform;
    }

    // Coloca un RectTransform hijo del panel en un punto del dibujo (píxeles desde arriba a la izquierda de 1920x1080).
    // Usa anclas en el centro; la resolución de referencia del Canvas es 1920x1080.
    internal static void Place(RectTransform rect, Vector2 pixelCenter, Vector2 size)
    {
        Undo.RecordObject(rect, "Mochila");
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = new Vector2(pixelCenter.x - 960f, 540f - pixelCenter.y);
    }

    private static Sprite ImportSprite(string path)
    {
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null)
        {
            AssetDatabase.Refresh();
            importer = AssetImporter.GetAtPath(path) as TextureImporter;
        }
        if (importer == null)
        {
            EditorUtility.DisplayDialog("Mochila", $"No se encuentra {path}.", "OK");
            return null;
        }
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.mipmapEnabled = false;
        importer.maxTextureSize = 2048;
        importer.textureCompression = TextureImporterCompression.CompressedHQ;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
}
