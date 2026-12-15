using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Panel de Opções (pausa y menú principal): volumen de música y sonidos, parar la música y lista de controles.
// Lo crea PauseMenu. Si cambias teclas en el código, cambia también la lista Controls.
public class OptionsPanel : MonoBehaviour
{
    // Acción, teclado, mando
    private static readonly string[,] Controls =
    {
        { "Andar", "A / D ou setas", "Analógico esquerdo" },
        { "Saltar", "Espaço", "A" },
        { "Agarrar a parede", "Shift esquerdo", "RB" },
        { "Subir a borda", "W ou seta cima", "Analógico cima" },
        { "Largar a borda", "S ou seta baixo", "Analógico baixo" },
        { "Apanhar pinguim", "E", "X" },
        { "Abrir a mochila", "Tab ou I", "Y" },
        { "Pausa", "Esc ou P", "Start" },
    };

    private PauseMenu menu;
    private TextMeshProUGUI musicButtonText;
    private Slider firstSlider;

    public static OptionsPanel Create(PauseMenu menu, Transform parent, UnityEngine.Events.UnityAction onBack)
    {
        GameObject go = new GameObject("Painel de opções", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        go.GetComponent<RectTransform>().sizeDelta = new Vector2(1200f, 900f);
        go.GetComponent<Image>().color = new Color(0.05f, 0.14f, 0.23f, 0.94f);

        OptionsPanel p = go.AddComponent<OptionsPanel>();
        p.menu = menu;
        p.Build(onBack);
        go.SetActive(false);
        return p;
    }

    private void Build(UnityEngine.Events.UnityAction onBack)
    {
        Text("Opções", 0f, 395f, 1000f, 54f, TextAlignmentOptions.Center);

        // Sonido
        firstSlider = VolumeRow("Música", 305f, SoundOptions.MusicVolume, v => SoundOptions.MusicVolume = v);
        VolumeRow("Sons", 235f, SoundOptions.SfxVolume, v => SoundOptions.SfxVolume = v);
        GameObject toggle = menu.MakeButton("", 155f, ToggleMusic, transform);
        toggle.GetComponent<RectTransform>().sizeDelta = new Vector2(420f, 60f);
        musicButtonText = toggle.GetComponentInChildren<TextMeshProUGUI>();
        musicButtonText.fontSize = 30f;
        RefreshMusicButton();

        // Controles
        Text("Controlos", -340f, 80f, 360f, 32f, TextAlignmentOptions.Left);
        Text("Teclado", 60f, 80f, 360f, 28f, TextAlignmentOptions.Left);
        Text("Comando", 400f, 80f, 300f, 28f, TextAlignmentOptions.Left);
        float y = 32f;
        for (int i = 0; i < Controls.GetLength(0); i++)
        {
            Text(Controls[i, 0], -340f, y, 360f, 27f, TextAlignmentOptions.Left);
            Text(Controls[i, 1], 60f, y, 360f, 27f, TextAlignmentOptions.Left);
            Text(Controls[i, 2], 400f, y, 300f, 27f, TextAlignmentOptions.Left);
            y -= 43f;
        }

        menu.MakeButton("Voltar", -385f, onBack, transform);
    }

    public void Show()
    {
        gameObject.SetActive(true);
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(firstSlider.gameObject);
    }

    public void Hide()
    {
        if (!gameObject.activeSelf) return;
        gameObject.SetActive(false);
        PlayerPrefs.Save();
    }

    private void ToggleMusic()
    {
        SoundOptions.MusicOn = !SoundOptions.MusicOn;
        RefreshMusicButton();
    }

    private void RefreshMusicButton() => musicButtonText.text = SoundOptions.MusicOn ? "Parar a música" : "Ligar a música";

    private TextMeshProUGUI Text(string content, float x, float y, float width, float size, TextAlignmentOptions align)
    {
        TextMeshProUGUI t = menu.MakeText("Texto " + content, transform, content, size);
        t.alignment = align;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.rectTransform.anchoredPosition = new Vector2(x, y);
        t.rectTransform.sizeDelta = new Vector2(width, size * 1.5f);
        return t;
    }

    // Nombre + barra deslizante + porcentaje
    private Slider VolumeRow(string label, float y, float value, System.Action<float> onChange)
    {
        Text(label, -400f, y, 240f, 34f, TextAlignmentOptions.Left);
        TextMeshProUGUI percent = Text("", 430f, y, 160f, 32f, TextAlignmentOptions.Left);

        GameObject go = new GameObject("Barra " + label, typeof(RectTransform), typeof(Slider));
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.SetParent(transform, false);
        rect.anchoredPosition = new Vector2(30f, y);
        rect.sizeDelta = new Vector2(600f, 40f);

        Image back = Part("Fondo", rect, new Color(0.25f, 0.38f, 0.48f));
        SetAnchors(back.rectTransform, new Vector2(0f, 0.3f), new Vector2(1f, 0.7f));
        // El Slider estira el relleno a todo el alto de su padre: por eso va dentro del fondo, que es fino
        Image fill = Part("Relleno", back.rectTransform, new Color(0.45f, 0.75f, 0.9f));
        SetAnchors(fill.rectTransform, Vector2.zero, Vector2.one);

        // El tirador se mueve dentro de esta zona, para no salirse por los lados
        RectTransform area = new GameObject("Zona tirador", typeof(RectTransform)).GetComponent<RectTransform>();
        area.SetParent(rect, false);
        SetAnchors(area, Vector2.zero, Vector2.one);
        area.offsetMin = new Vector2(12f, 0f);
        area.offsetMax = new Vector2(-12f, 0f);
        Image handle = Part("Tirador", area, Color.white);
        handle.rectTransform.sizeDelta = new Vector2(24f, 0f);

        Slider slider = go.GetComponent<Slider>();
        slider.fillRect = fill.rectTransform;
        slider.handleRect = handle.rectTransform;
        slider.targetGraphic = handle;
        ColorBlock colors = slider.colors;
        colors.highlightedColor = colors.selectedColor = new Color(0.6f, 0.85f, 1f);
        slider.colors = colors;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.SetValueWithoutNotify(value);
        percent.text = Mathf.RoundToInt(value * 100f) + " %";
        slider.onValueChanged.AddListener(v =>
        {
            onChange(v);
            percent.text = Mathf.RoundToInt(v * 100f) + " %";
        });
        return slider;
    }

    private static Image Part(string name, Transform parent, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        Image img = go.GetComponent<Image>();
        img.color = color;
        return img;
    }

    private static void SetAnchors(RectTransform r, Vector2 min, Vector2 max)
    {
        r.anchorMin = min;
        r.anchorMax = max;
        r.offsetMin = r.offsetMax = Vector2.zero;
    }
}
