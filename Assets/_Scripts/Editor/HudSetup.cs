using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Monta el HUD dibujado (marco de hielo con la barra de calor y el anillo de resistencia) en el Canvas.
//  - HUD_Marco.png: el marco (recortado del original de 1920x1080; los huecos de las barras son transparentes).
//  - HUD_RellenoCalor.png / HUD_RellenoResistencia.png: los rellenos, dibujados a la misma escala que el marco.
// Cada relleno lleva detrás un "Fondo" (el mismo dibujo oscurecido, para que el hueco vacío no deje ver el juego)
// y un "Rastro" (lo que se acaba de perder). El marco va encima de todo.
// Reutiliza las referencias de las barras greybox (BarraCalor, BarraEstamina) y las desactiva.
// Menú: Degelo → Montar HUD
public static class HudSetup
{
    const string Folder = "Assets/_Sprites/HUD";
    const string RootName = "HUD";

    // Tamaño del HUD en pantalla: 1 = el marco a su tamaño (1248 px de ancho sobre 1920). 0.35 ≈ 437 px.
    const float HudScale = 0.35f;
    // Margen desde la esquina superior izquierda (píxeles de la resolución de referencia 1920x1080)
    static readonly Vector2 Margin = new Vector2(24f, -16f);

    // Posición de cada relleno dentro del marco (píxeles desde arriba a la izquierda de HUD_Marco.png).
    // Se midieron centrando cada relleno en su hueco transparente.
    static readonly Rect HeatRect = new Rect(205.5f, 122.5f, 747f, 74f);
    static readonly Rect StaminaRect = new Rect(742f, 405.5f, 230f, 230f);

    static readonly Color EmptyColor = new Color(0.03f, 0.06f, 0.12f, 0.92f);   // fondo del hueco vacío
    static readonly Color TrailColor = new Color(1f, 0.95f, 0.85f, 0.65f);      // rastro de lo perdido

    [MenuItem("Degelo/Montar HUD")]
    private static void Setup()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("HUD", "Sal del modo Play primero.", "OK");
            return;
        }

        // ---------- 1. Importar los dibujos ----------
        Sprite frame = ImportUiSprite($"{Folder}/HUD_Marco.png");
        Sprite heatFill = ImportUiSprite($"{Folder}/HUD_RellenoCalor.png");
        Sprite staminaFill = ImportUiSprite($"{Folder}/HUD_RellenoResistencia.png");
        if (frame == null || heatFill == null || staminaFill == null) return;

        // ---------- 2. Canvas y barras greybox ----------
        HeatBar oldHeat = null;
        StaminaBar oldStamina = null;
        foreach (HeatBar b in Object.FindObjectsByType<HeatBar>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (b.transform.parent == null || b.transform.parent.name != RootName) oldHeat = b;
        foreach (StaminaBar b in Object.FindObjectsByType<StaminaBar>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (b.transform.parent == null || b.transform.parent.name != RootName) oldStamina = b;

        Canvas canvas = oldHeat != null ? oldHeat.GetComponentInParent<Canvas>(true) : null;
        if (canvas == null) canvas = Object.FindAnyObjectByType<Canvas>(FindObjectsInactive.Include);
        if (canvas == null)
        {
            EditorUtility.DisplayDialog("HUD", "No hay ningún Canvas en la escena abierta.", "OK");
            return;
        }

        // ---------- 3. Crear (o rehacer) el HUD ----------
        Transform old = canvas.transform.Find(RootName);
        if (old != null) Undo.DestroyObjectImmediate(old.gameObject);

        RectTransform root = CreateRect(RootName, canvas.transform);
        root.anchorMin = root.anchorMax = new Vector2(0f, 1f);
        root.pivot = new Vector2(0f, 1f);
        root.sizeDelta = new Vector2(frame.rect.width, frame.rect.height);
        root.anchoredPosition = Margin;
        root.localScale = new Vector3(HudScale, HudScale, 1f);
        root.SetAsFirstSibling();   // la mochila y los avisos se dibujan encima del HUD

        // Calor: barra horizontal que se vacía hacia la izquierda
        RectTransform heatRoot = CreateRect("Calor", root, HeatRect);
        Image heatTrail, heatImage;
        CreateFillImages(heatRoot, heatFill, Image.FillMethod.Horizontal, (int)Image.OriginHorizontal.Left, out heatTrail, out heatImage);

        // Resistencia: anillo que se vacía en sentido contrario a las agujas del reloj, empezando arriba
        RectTransform staminaRoot = CreateRect("Resistencia", root, StaminaRect);
        Image staminaTrail, staminaImage;
        CreateFillImages(staminaRoot, staminaFill, Image.FillMethod.Radial360, (int)Image.Origin360.Top, out staminaTrail, out staminaImage);

        // Marco encima de todo
        RectTransform frameRect = CreateRect("Marco", root);
        frameRect.anchorMin = Vector2.zero;
        frameRect.anchorMax = Vector2.one;
        frameRect.offsetMin = frameRect.offsetMax = Vector2.zero;
        Image frameImage = frameRect.gameObject.AddComponent<Image>();
        frameImage.sprite = frame;
        frameImage.raycastTarget = false;

        // ---------- 4. Componentes de las barras ----------
        HeatBar heatBar = heatRoot.gameObject.AddComponent<HeatBar>();
        heatBar.heat = oldHeat != null && oldHeat.heat != null ? oldHeat.heat : Object.FindAnyObjectByType<HeatStamina>();
        heatBar.fillImage = heatImage;
        heatBar.label = null;
        heatBar.normalColor = Color.white;                       // el dibujo ya tiene su color
        heatBar.lowColor = new Color(0.55f, 0.8f, 1f);          // poco calor: se enfría (azul) y parpadea
        heatBar.fillAnimation = new FillAnimation { trailImage = heatTrail, flicker = true, shimmerAmount = 0.15f, shimmerSpeed = 1.2f };

        StaminaBar staminaBar = staminaRoot.gameObject.AddComponent<StaminaBar>();
        staminaBar.stamina = oldStamina != null && oldStamina.stamina != null ? oldStamina.stamina : Object.FindAnyObjectByType<PhysicalStamina>();
        staminaBar.contagion = oldStamina != null && oldStamina.contagion != null ? oldStamina.contagion : Object.FindAnyObjectByType<Contagion>();
        staminaBar.fillImage = staminaImage;
        staminaBar.label = null;
        staminaBar.normalColor = Color.white;
        staminaBar.exhaustedColor = new Color(1f, 0.45f, 0.45f);    // agotado: rojizo
        staminaBar.infectionColor = new Color(0.8f, 0.45f, 1f);     // contagio: morado parpadeando
        staminaBar.fillAnimation = new FillAnimation { trailImage = staminaTrail, flicker = false, shimmerAmount = 0.08f, shimmerSpeed = 0.6f };

        // ---------- 5. Apagar las barras greybox ----------
        int disabled = 0;
        if (oldHeat != null) { Undo.RecordObject(oldHeat.gameObject, "Montar HUD"); oldHeat.gameObject.SetActive(false); disabled++; }
        if (oldStamina != null) { Undo.RecordObject(oldStamina.gameObject, "Montar HUD"); oldStamina.gameObject.SetActive(false); disabled++; }

        EditorSceneManager.MarkSceneDirty(canvas.gameObject.scene);
        Selection.activeGameObject = root.gameObject;
        EditorUtility.DisplayDialog("HUD",
            "Hecho. El HUD está arriba a la izquierda del Canvas" +
            (disabled > 0 ? $" y se han desactivado {disabled} barras greybox" : "") + ".\n\n" +
            "Para cambiar su tamaño, cambia la Scale del objeto \"HUD\".\n\n" +
            "Guarda la escena con Ctrl+S y dale a Play.", "OK");
    }

    // Fondo (oscuro), Rastro y Relleno: el mismo dibujo tres veces, estirado a toda la barra
    private static void CreateFillImages(RectTransform parent, Sprite sprite, Image.FillMethod method, int origin,
                                         out Image trail, out Image fill)
    {
        Image empty = CreateStretchedImage("Fondo", parent, sprite);
        empty.color = EmptyColor;

        trail = CreateStretchedImage("Rastro", parent, sprite);
        trail.color = TrailColor;
        SetFilled(trail, method, origin);

        fill = CreateStretchedImage("Relleno", parent, sprite);
        SetFilled(fill, method, origin);
    }

    private static void SetFilled(Image image, Image.FillMethod method, int origin)
    {
        image.type = Image.Type.Filled;
        image.fillMethod = method;
        image.fillOrigin = origin;
        image.fillClockwise = true;
        image.fillAmount = 1f;
    }

    private static Image CreateStretchedImage(string name, RectTransform parent, Sprite sprite)
    {
        RectTransform rt = CreateRect(name, parent);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        Image image = rt.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.raycastTarget = false;   // el HUD no bloquea los clics
        return image;
    }

    private static RectTransform CreateRect(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(go, "Montar HUD");
        go.layer = LayerMask.NameToLayer("UI");
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    // Rectángulo colocado en píxeles desde arriba a la izquierda del marco
    private static RectTransform CreateRect(string name, Transform parent, Rect pixels)
    {
        RectTransform rt = CreateRect(name, parent);
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(pixels.x, -pixels.y);
        rt.sizeDelta = new Vector2(pixels.width, pixels.height);
        return rt;
    }

    private static Sprite ImportUiSprite(string path)
    {
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null)
        {
            EditorUtility.DisplayDialog("HUD", $"No se encuentra {path}.", "OK");
            return null;
        }
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.maxTextureSize = 2048;
        importer.textureCompression = TextureImporterCompression.Uncompressed;   // UI nítida
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
}
