using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore;
using UnityEngine.UI;

// Botones de PlayStation dibujados (Resources/Comando/Botoes: una sola imagen con los seis).
// - En textos: PadIcons.SetText(texto, "{X}: continuar") cambia {X} {O} {Q} {T} {R1} {OPTIONS} por su dibujo.
// - Sueltos: PadIcons.Get("T") da el Sprite y MakeImage lo pone en un Canvas, visible solo al jugar con mando.
public static class PadIcons
{
    // Sitio de cada dibujo en la imagen (1024×512), en píxeles desde abajo a la izquierda
    private static readonly (string name, RectInt area)[] Icons =
    {
        ("X", new RectInt(0, 256, 256, 256)),
        ("O", new RectInt(256, 256, 256, 256)),
        ("Q", new RectInt(512, 256, 256, 256)),   // cuadrado
        ("T", new RectInt(768, 256, 256, 256)),   // triángulo
        ("R1", new RectInt(0, 32, 384, 192)),
        ("OPTIONS", new RectInt(400, 32, 576, 192)),
    };
    private const float TextScale = 1.75f;   // tamaño del dibujo respecto a la letra

    private static Texture2D texture;
    private static TMP_SpriteAsset asset;
    private static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
    private static readonly Dictionary<string, string> texts = new Dictionary<string, string>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        texture = null;
        asset = null;
        sprites.Clear();
        texts.Clear();
    }

    private static Texture2D Sheet => texture != null ? texture : texture = Resources.Load<Texture2D>("Comando/Botoes");

    public static Sprite Get(string name)
    {
        if (sprites.TryGetValue(name, out Sprite sprite) && sprite != null) return sprite;
        if (Sheet == null) return null;
        foreach (var icon in Icons)
        {
            if (icon.name != name) continue;
            Rect area = new Rect(icon.area.x, icon.area.y, icon.area.width, icon.area.height);
            return sprites[name] = Sprite.Create(Sheet, area, new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        }
        return null;
    }

    // Pone el texto cambiando cada {BOTÓN} por su dibujo (sin la imagen, se queda el nombre entre corchetes)
    public static void SetText(TMP_Text label, string content)
    {
        if (content.IndexOf('{') < 0) { label.text = content; return; }
        TMP_SpriteAsset icons = Asset();
        if (!texts.TryGetValue(content, out string ready))
        {
            ready = content;
            foreach (var icon in Icons)
                ready = ready.Replace("{" + icon.name + "}", icons != null ? $"<sprite name=\"{icon.name}\">" : $"[{icon.name}]");
            texts[content] = ready;
        }
        if (icons != null && label.spriteAsset != icons) label.spriteAsset = icons;
        label.text = ready;
    }

    // Dibujo suelto en un Canvas: solo se ve mientras se usa el mando. Altura en píxeles del Canvas
    public static Image MakeImage(string name, Transform parent, float height)
    {
        Image image = new GameObject("Botón de mando " + name, typeof(RectTransform)).AddComponent<Image>();
        image.transform.SetParent(parent, false);
        image.sprite = Get(name);
        image.raycastTarget = false;
        if (image.sprite != null)
            image.rectTransform.sizeDelta = new Vector2(height * image.sprite.rect.width / image.sprite.rect.height, height);
        image.gameObject.AddComponent<PadOnlyIcon>();
        return image;
    }

    // Colección de dibujos para los textos de TextMeshPro, creada por código
    private static TMP_SpriteAsset Asset()
    {
        if (asset != null || Sheet == null) return asset;
        asset = ScriptableObject.CreateInstance<TMP_SpriteAsset>();
        asset.name = "Botones de mando";
        asset.hideFlags = HideFlags.DontSave;
        JsonUtility.FromJsonOverwrite("{\"m_Version\":\"1.1.0\"}", asset);   // si no, TMP la toma por antigua y la vacía
        asset.spriteSheet = Sheet;
        for (int i = 0; i < Icons.Length; i++)
        {
            RectInt a = Icons[i].area;
            bool wide = a.width > a.height;
            float scale = wide ? TextScale * 0.8f : TextScale;
            // La altura del dibujo es scale × altura de la letra; se centra con el medio de las mayúsculas
            float top = a.height * (0.5f + 0.39f / scale);
            var glyph = new TMP_SpriteGlyph((uint)i, new GlyphMetrics(a.width, a.height, 0f, top, a.width * 1.04f),
                new GlyphRect(a.x, a.y, a.width, a.height), 1f, 0);
            asset.spriteGlyphTable.Add(glyph);
            asset.spriteCharacterTable.Add(new TMP_SpriteCharacter(0xFFFE, glyph) { name = Icons[i].name, scale = scale });
        }
        asset.UpdateLookupTables();
        // El shader normal de la interfaz: siempre va incluido en la build
        asset.material = new Material(Canvas.GetDefaultCanvasMaterial().shader)
        {
            name = "Botones de mando", mainTexture = Sheet, hideFlags = HideFlags.DontSave
        };
        return asset;
    }
}
