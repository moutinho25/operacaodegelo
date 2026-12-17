using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Créditos del final de la demo (los abre DemoEndScreen después de "Obrigado por jogares!").
// El dibujo Resources/Creditos/Fondo sube despacio con los nombres encima, como en la referencia entregada.
// Los textos están en Resources/Creditos/Creditos.txt (se pueden cambiar con el Bloc de notas):
//   # título     ## apartado     * cargo     nombre     nombre | número     @ título del juego (dibujo)     línea vacía = hueco
public class CreditsRoll : MonoBehaviour
{
    [Tooltip("Píxeles por segundo (referencia 1920×1080) y cuántas veces más rápido va al pulsar un botón.")]
    [Min(1f)] public float speed = 75f;
    [Min(1f)] public float fastSpeed = 5f;
    [Tooltip("Segundos quietos arriba antes de empezar a subir.")]
    [Min(0f)] public float startWait = 2f;
    [Min(0.05f)] public float fadeTime = 0.8f;
    [Tooltip("Altura del título respecto a lo alto del dibujo.")]
    public float titleY = 400f;
    public Color titleColor = new Color(0.96f, 0.95f, 0.93f);
    public Color roleColor = Color.white;
    public Color nameColor = new Color(0.88f, 0.92f, 0.96f);

    private CanvasGroup group, hint;
    private RectTransform roll;
    private Font hand, machine, machineBold;
    private float cursor;   // altura de la próxima línea, desde lo alto del dibujo

    public static CreditsRoll Create(PauseMenu menu, Transform parent)
    {
        GameObject go = new GameObject("Créditos", typeof(RectTransform), typeof(CanvasGroup));
        RectTransform r = go.GetComponent<RectTransform>();
        r.SetParent(parent, false);
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = r.offsetMax = Vector2.zero;
        CreditsRoll c = go.AddComponent<CreditsRoll>();
        c.Build(menu);
        return c;
    }

    private void Build(PauseMenu menu)
    {
        group = GetComponent<CanvasGroup>();
        group.alpha = 0f;
        group.blocksRaycasts = false;
        hand = Resources.Load<Font>("Creditos/ManoAlzada");
        machine = Resources.Load<Font>("Creditos/Maquina");
        machineBold = Resources.Load<Font>("Creditos/MaquinaNegrita");

        // El dibujo, a todo el ancho y pegado arriba; los textos van dentro y suben con él
        Texture2D art = Resources.Load<Texture2D>("Creditos/Fondo");
        RawImage back = PauseMenu.FullScreen<RawImage>("Fondo", transform);
        back.texture = art;
        if (art == null) back.color = new Color(0.01f, 0.03f, 0.06f);
        roll = back.rectTransform;
        roll.anchorMin = new Vector2(0f, 1f);
        roll.anchorMax = new Vector2(1f, 1f);
        roll.pivot = new Vector2(0.5f, 1f);
        roll.anchoredPosition = Vector2.zero;
        roll.sizeDelta = new Vector2(0f, art != null ? 1920f * art.height / art.width : 2773f);

        TextAsset file = Resources.Load<TextAsset>("Creditos/Creditos");
        cursor = titleY;
        if (file != null)
            foreach (string line in file.text.Split('\n')) AddLine(line.Trim());

        SnowOverlay snow = PauseMenu.FullScreen<SnowOverlay>("Nieve", transform);
        snow.flakes = 70;
        snow.opacity = 0.35f;

        Text help = MakeText(transform, "Prima qualquer botão para voltar ao menu", machineBold, 30, nameColor);
        help.rectTransform.anchorMin = help.rectTransform.anchorMax = new Vector2(0.5f, 0f);
        help.rectTransform.anchoredPosition = new Vector2(0f, 60f);
        hint = help.gameObject.AddComponent<CanvasGroup>();
        hint.alpha = 0f;
    }

    private void AddLine(string line)
    {
        if (line.Length == 0) { cursor += 44f; return; }
        if (line.StartsWith("##")) { Put(line.Substring(2).Trim(), hand, 66, titleColor, 20f, 100f); return; }
        if (line[0] == '#') { Put(line.Substring(1).Trim(), hand, 142, titleColor, 0f, 150f); return; }
        if (line[0] == '*') { Put(line.Substring(1).Trim(), machineBold, 33, roleColor, 0f, 48f); return; }
        if (line[0] == '@') { PutGameTitle(); return; }

        int bar = line.IndexOf('|');
        Put(bar < 0 ? line : line.Substring(0, bar).Trim(), machine, 33, nameColor, 0f, 42f);
        if (bar >= 0) Put(line.Substring(bar + 1).Trim(), machine, 26, new Color(nameColor.r, nameColor.g, nameColor.b, 0.65f), 0f, 42f);
    }

    private void Put(string content, Font font, int size, Color color, float before, float after)
    {
        cursor += before;
        Text t = MakeText(roll, content, font, size, color);
        t.rectTransform.anchorMin = t.rectTransform.anchorMax = new Vector2(0.5f, 1f);
        t.rectTransform.anchoredPosition = new Vector2(0f, -cursor);
        cursor += after;
    }

    private void PutGameTitle()
    {
        Texture2D art = Resources.Load<Texture2D>("Menu/Titulo");
        if (art == null) return;
        const float width = 640f;
        float height = width * art.height / art.width;
        RawImage img = PauseMenu.FullScreen<RawImage>("Título del juego", roll);
        img.texture = art;
        img.rectTransform.anchorMin = img.rectTransform.anchorMax = new Vector2(0.5f, 1f);
        img.rectTransform.sizeDelta = new Vector2(width, height);
        img.rectTransform.anchoredPosition = new Vector2(0f, -cursor - height * 0.5f);
        cursor += height;
    }

    private static Text MakeText(Transform parent, string content, Font font, int size, Color color)
    {
        Text t = new GameObject("Texto", typeof(RectTransform)).AddComponent<Text>();
        t.transform.SetParent(parent, false);
        t.font = font != null ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontSize = size;
        t.text = content;
        t.color = color;
        t.alignment = TextAnchor.MiddleCenter;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        t.rectTransform.sizeDelta = new Vector2(900f, size * 1.4f);
        return t;
    }

    // Aparece, sube hasta el final del dibujo, espera un botón y se apaga
    public IEnumerator Run()
    {
        yield return Fade(1f);
        bool fast = false;
        for (float t = 0f; t < startWait && !fast; t += Time.unscaledDeltaTime)
        {
            yield return null;
            fast = StartScreen.AnyKeyPressed();
        }

        float end = Mathf.Max(0f, roll.rect.height - ((RectTransform)transform).rect.height);
        float y = 0f, velocity = 0f;
        while (y < end)
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            if (StartScreen.AnyKeyPressed()) fast = !fast;   // otra pulsación vuelve a la velocidad normal
            velocity = Mathf.MoveTowards(velocity, speed * (fast ? fastSpeed : 1f), speed * 4f * dt);
            y = Mathf.Min(end, y + velocity * dt);
            roll.anchoredPosition = new Vector2(0f, y);
            yield return null;
        }

        float clock = 0f;
        do
        {
            yield return null;
            clock += Time.unscaledDeltaTime;
            hint.alpha = 0.65f - 0.35f * Mathf.Cos(clock * Mathf.PI);
        }
        while (clock < 0.6f || !StartScreen.AnyKeyPressed());
        yield return Fade(0f);
    }

    private IEnumerator Fade(float target)
    {
        while (!Mathf.Approximately(group.alpha, target))
        {
            group.alpha = Mathf.MoveTowards(group.alpha, target, Time.unscaledDeltaTime / fadeTime);
            yield return null;
        }
    }
}
