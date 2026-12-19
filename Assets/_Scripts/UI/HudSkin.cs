using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Aspecto nuevo del HUD (17/12): pone los dibujos de Resources/Hud sobre el HUD que ya hay en cada nivel al empezar.
// No toca la escena: las barras (HeatBar, StaminaBar) siguen siendo las mismas, solo cambian de dibujo y de sitio.
// En el marco nuevo los huecos están pintados, así que va DETRÁS de los rellenos.
// Posiciones en píxeles del dibujo del marco (1248×802), desde arriba a la izquierda: (centro x, centro y, ancho, alto)
public static class HudSkin
{
    private static readonly Vector4 HeatArea = new Vector4(588f, 167f, 790f, 84f);
    private static readonly Vector4 FlameArea = new Vector4(1082f, 154f, 72f, 96f);
    private static readonly Vector4 BackpackArea = new Vector4(281f, 567f, 158f, 228f);
    private static readonly Vector4 PadArea = new Vector4(290f, 785f, 160f, 160f);
    private static readonly Vector4 RingArea = new Vector4(863f, 516f, 212f, 212f);
    private static readonly Vector2 FrameSize = new Vector2(1248f, 802f);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Register()
    {
        SceneManager.sceneLoaded -= Apply;
        SceneManager.sceneLoaded += Apply;
    }

    private static void Apply(Scene scene, LoadSceneMode mode)
    {
        Sprite frame = Load("Marco"), heatArt = Load("Calor"), ringArt = Load("Anillo");
        if (frame == null || heatArt == null || ringArt == null) return;

        foreach (HeatBar heat in Object.FindObjectsByType<HeatBar>(FindObjectsSortMode.None))
        {
            // Solo el HUD dibujado: el que tiene un hijo "Marco"
            RectTransform root = heat.transform.parent as RectTransform;
            Transform oldFrame = root != null ? root.Find("Marco") : null;
            if (oldFrame == null) continue;
            oldFrame.gameObject.SetActive(false);   // el marco viejo y su mochila

            Image back = Picture("Marco nuevo", root, frame, new Vector4(FrameSize.x * 0.5f, FrameSize.y * 0.5f, FrameSize.x, FrameSize.y));
            back.transform.SetAsFirstSibling();

            Reskin(heat.transform, heatArt, HeatArea);
            StaminaBar stamina = root.GetComponentInChildren<StaminaBar>();
            if (stamina != null) Reskin(stamina.transform, ringArt, RingArea);

            Picture("Llama", root, Load("Llama"), FlameArea);
            Picture("Mochila", root, Load("Mochila"), BackpackArea);
            Place(PadIcons.MakeImage("T", root, PadArea.w).rectTransform, PadArea);   // triángulo: abrir la mochila (solo con mando)
        }
    }

    private static void Reskin(Transform bar, Sprite art, Vector4 area)
    {
        Place((RectTransform)bar, area);
        foreach (Image image in bar.GetComponentsInChildren<Image>(true))
        {
            image.sprite = art;
            if (image.name == "Fondo") image.enabled = false;   // el hueco vacío ya está pintado en el marco
        }
    }

    private static Image Picture(string name, Transform parent, Sprite art, Vector4 area)
    {
        Image image = new GameObject(name, typeof(RectTransform)).AddComponent<Image>();
        image.transform.SetParent(parent, false);
        image.sprite = art;
        image.enabled = art != null;
        image.raycastTarget = false;
        Place(image.rectTransform, area);
        return image;
    }

    private static void Place(RectTransform r, Vector4 area)
    {
        r.anchorMin = r.anchorMax = new Vector2(0f, 1f);
        r.pivot = new Vector2(0.5f, 0.5f);
        r.anchoredPosition = new Vector2(area.x, -area.y);
        r.sizeDelta = new Vector2(area.z, area.w);
    }

    private static Sprite Load(string file)
    {
        Texture2D tex = Resources.Load<Texture2D>("Hud/" + file);
        return tex == null ? null : Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
    }
}