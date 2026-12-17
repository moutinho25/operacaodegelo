using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Panel de Opções (pausa y menú principal): volumen de música y sonidos, encender o apagar la música y lista de controles.
// Lo crea PauseMenu con los dibujos de Resources/Opcoes. Si cambias teclas en el código, cambia también la lista Controls.
public class OptionsPanel : MonoBehaviour
{
    // Acción, teclado, mando (8 filas: las que tiene dibujadas la tabla)
    private static readonly string[,] Controls =
    {
        { "Andar", "A / D ou setas", "Analógico esquerdo" },
        { "Saltar", "Espaço", "{X}" },
        { "Agarrar a parede", "Shift esquerdo", "{R1}" },
        { "Subir a borda", "W ou seta cima", "Analógico cima" },
        { "Largar a borda", "S ou seta baixo", "Analógico baixo" },
        { "Apanhar pinguim", "E", "{Q}" },
        { "Abrir a mochila", "Tab ou I", "{T}" },
        { "Pausa", "Esc ou P", "{OPTIONS}" },
    };

    private static readonly Color DarkText = new Color(0.1f, 0.2f, 0.3f);
    // El dibujo del panel mide 1184×879; las posiciones de abajo son píxeles de ese dibujo desde arriba a la izquierda
    private static readonly Vector2 PanelSize = new Vector2(1184f, 879f);
    private const float PanelY = -85f;

    private PauseMenu menu;
    private Image musicImage;
    private Sprite musicOn, musicOff;
    private GameObject firstBar;
    private CanvasGroup padHelp;
    private static readonly Color SelectedText = new Color(0.8f, 0.32f, 0.02f);

    // Una barra de volumen: con el mando o las flechas, la elegida se enciende entera
    private class Row { public GameObject bar; public TextMeshProUGUI label, percent, less, more; public Image plate; public Transform handle; }
    private readonly List<Row> rows = new List<Row>();
    private readonly List<Sprite> sprites = new List<Sprite>();

    public static OptionsPanel Create(PauseMenu menu, Transform parent, UnityEngine.Events.UnityAction onBack)
    {
        GameObject go = new GameObject("Painel de opções", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        go.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, PanelY);

        OptionsPanel p = go.AddComponent<OptionsPanel>();
        p.menu = menu;
        p.Build(onBack);
        go.SetActive(false);
        return p;
    }

    private void Build(UnityEngine.Events.UnityAction onBack)
    {
        Picture("Panel", "Panel", 592f, 439.5f, PanelSize.x, PanelSize.y);
        Picture("Título", "Titulo", 592f, -22f, 606f, 190f);

        // Sonido
        VolumeRow("Música", 145f, SoundOptions.MusicVolume, v => SoundOptions.MusicVolume = v);
        VolumeRow("Sons", 212f, SoundOptions.SfxVolume, v => SoundOptions.SfxVolume = v);

        musicOn = Art("Musica_Sim");
        musicOff = Art("Musica_Nao");
        musicImage = Picture("Ligar a música", null, 592f, 296f, 320f, 130f);
        Button toggle = AsButton(musicImage, ToggleMusic);
        ColorBlock colors = toggle.colors;
        colors.normalColor = new Color(0.88f, 0.88f, 0.88f);
        colors.highlightedColor = colors.selectedColor = Color.white;
        colors.pressedColor = new Color(0.7f, 0.75f, 0.8f);
        toggle.colors = colors;
        RefreshMusicButton();

        // Ayuda a los lados del botón: solo mientras se usa el mando o las flechas
        padHelp = new GameObject("Ayuda", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<CanvasGroup>();
        padHelp.transform.SetParent(transform, false);
        padHelp.blocksRaycasts = false;
        Text("Cima / baixo: escolher\nEsquerda / direita: mudar", 250f, 292f, 330f, 22f, TextAlignmentOptions.Center, DarkText).transform.SetParent(padHelp.transform, true);
        helpButtons = Text("", 925f, 292f, 310f, 22f, TextAlignmentOptions.Center, DarkText);
        helpButtons.transform.SetParent(padHelp.transform, true);

        // Controles
        Text("Controlos", 592f, 368f, 250f, 32f, TextAlignmentOptions.Center, DarkText).fontStyle = FontStyles.Bold;
        Text("Teclado", 650f, 419f, 320f, 26f, TextAlignmentOptions.Left, Color.white).fontStyle = FontStyles.Bold;
        Text("Comando", 935f, 419f, 290f, 26f, TextAlignmentOptions.Left, Color.white).fontStyle = FontStyles.Bold;
        for (int i = 0; i < Controls.GetLength(0); i++)
        {
            float y = 462f + i * 40.1f;
            Text(Controls[i, 0], 300f, y, 340f, 25f, TextAlignmentOptions.Left, Color.white);
            Text(Controls[i, 1], 650f, y, 320f, 25f, TextAlignmentOptions.Left, Color.white);
            // Un poco más pequeño si es un dibujo, para que quepa en la fila
            bool drawn = Controls[i, 2][0] == '{';
            PadIcons.SetText(Text("", 935f, y, 290f, drawn ? 22f : 25f, TextAlignmentOptions.Left, Color.white), Controls[i, 2]);
        }

        Image back = Picture("Voltar", "Voltar_Normal", 592f, 822f, 400f, 111f);
        Button button = AsButton(back, onBack);
        button.transition = Selectable.Transition.SpriteSwap;
        Sprite over = Art("Voltar_Encima");
        button.spriteState = new SpriteState { highlightedSprite = over, selectedSprite = over, pressedSprite = Art("Voltar_Pulsado") };
    }

    private TextMeshProUGUI helpButtons;

    // Con el mando o las flechas empieza en la primera barra; con el ratón, nada encendido
    public void Show(bool select)
    {
        gameObject.SetActive(true);
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(select ? firstBar : null);
    }

    private void Update()
    {
        GameObject selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 6f);
        foreach (Row row in rows)
        {
            bool on = selected == row.bar;
            row.label.color = row.percent.color = on ? SelectedText : DarkText;
            row.plate.enabled = row.less.enabled = row.more.enabled = on;
            row.plate.color = new Color(1f, 1f, 1f, 0.45f + 0.2f * pulse);
            row.less.color = row.more.color = new Color(SelectedText.r, SelectedText.g, SelectedText.b, 0.5f + 0.5f * pulse);
            row.handle.localScale = Vector3.one * (on ? 1.3f : 1f);
        }
        musicImage.transform.localScale = Vector3.one * (selected == musicImage.gameObject ? 1.1f + 0.03f * pulse : 1f);
        padHelp.alpha = selected != null || GameInput.UsingGamepad ? 1f : 0f;
        PadIcons.SetText(helpButtons, GameInput.UsingGamepad ? "{X} ligar / desligar\n{O} voltar" : "Enter: ligar / desligar\nEsc: voltar");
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

    private void RefreshMusicButton() => musicImage.sprite = SoundOptions.MusicOn ? musicOn : musicOff;

    // Nombre + barra deslizante + porcentaje. El hueco de la barra ya está en el dibujo del panel.
    private void VolumeRow(string label, float y, float value, System.Action<float> onChange)
    {
        Row row = new Row();
        rows.Add(row);
        row.plate = Picture("Elegida", null, 592f, y, 1010f, 62f);
        row.plate.sprite = PlateArt();
        row.plate.type = Image.Type.Sliced;
        row.label = Text(label, 190f, y, 190f, 34f, TextAlignmentOptions.Right, DarkText);
        row.label.fontStyle = FontStyles.Bold;
        row.less = Text("<", 307f, y, 30f, 40f, TextAlignmentOptions.Center, DarkText);
        row.more = Text(">", 936f, y, 30f, 40f, TextAlignmentOptions.Center, DarkText);
        row.less.fontStyle = row.more.fontStyle = FontStyles.Bold;
        TextMeshProUGUI percent = Text("", 1022f, y, 130f, 30f, TextAlignmentOptions.Left, DarkText);
        percent.fontStyle = FontStyles.Bold;
        row.percent = percent;

        GameObject go = new GameObject("Barra " + label, typeof(RectTransform), typeof(Slider), typeof(Image));
        go.GetComponent<Image>().color = Color.clear;   // para poder pulsar en cualquier punto de la barra
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.SetParent(transform, false);
        Place(rect, 621f, y, 584f, 46f);

        Image fill = Picture("Relleno", "Relleno", 0f, 0f, 0f, 0f);
        fill.transform.SetParent(rect, false);
        fill.type = Image.Type.Filled;   // se recorta, no se estira
        fill.fillMethod = Image.FillMethod.Horizontal;
        SetAnchors(fill.rectTransform, new Vector2(0f, 0.28f), new Vector2(1f, 0.72f));

        // El tirador se mueve dentro de esta zona, para no salirse por los lados
        RectTransform area = new GameObject("Zona tirador", typeof(RectTransform)).GetComponent<RectTransform>();
        area.SetParent(rect, false);
        SetAnchors(area, Vector2.zero, Vector2.one);
        area.offsetMin = new Vector2(16f, 0f);
        area.offsetMax = new Vector2(-16f, 0f);
        Image handle = Picture("Tirador", "Tirador", 0f, 0f, 0f, 0f);
        handle.transform.SetParent(area, false);
        handle.raycastTarget = true;
        handle.rectTransform.sizeDelta = new Vector2(46f, 2f);

        row.bar = go;
        row.handle = handle.transform;
        if (firstBar == null) firstBar = go;

        Slider slider = go.GetComponent<Slider>();
        slider.fillRect = fill.rectTransform;
        slider.handleRect = handle.rectTransform;
        slider.targetGraphic = handle;
        ColorBlock colors = slider.colors;
        colors.normalColor = new Color(0.85f, 0.88f, 0.9f);
        colors.highlightedColor = colors.selectedColor = colors.pressedColor = Color.white;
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
    }

    private Sprite Art(string file)
    {
        Texture2D tex = Resources.Load<Texture2D>("Opcoes/" + file);
        if (tex == null) return null;
        Sprite sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        sprites.Add(sprite);
        return sprite;
    }

    private Sprite plateArt;

    private Sprite PlateArt()
    {
        if (plateArt != null) return plateArt;
        Texture2D tex = Resources.Load<Texture2D>("Analise/Placa");
        if (tex == null) return null;
        plateArt = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, Vector4.one * 30f);
        sprites.Add(plateArt);
        return plateArt;
    }

    private Image Picture(string name, string file, float x, float y, float width, float height)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(transform, false);
        Image image = go.GetComponent<Image>();
        if (file != null) image.sprite = Art(file);
        image.raycastTarget = false;
        Place(image.rectTransform, x, y, width, height);
        return image;
    }

    private static Button AsButton(Image image, UnityEngine.Events.UnityAction onClick)
    {
        image.raycastTarget = true;
        Button button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(onClick);
        return button;
    }

    private TextMeshProUGUI Text(string content, float x, float y, float width, float size, TextAlignmentOptions align, Color color)
    {
        TextMeshProUGUI t = menu.MakeText("Texto " + content, transform, content, size);
        t.alignment = align;
        t.color = color;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        Place(t.rectTransform, x, y, width, size * 1.5f);
        return t;
    }

    private static void Place(RectTransform r, float x, float y, float width, float height)
    {
        r.anchoredPosition = new Vector2(x - PanelSize.x * 0.5f, PanelSize.y * 0.5f - y);
        r.sizeDelta = new Vector2(width, height);
    }

    private static void SetAnchors(RectTransform r, Vector2 min, Vector2 max)
    {
        r.anchorMin = min;
        r.anchorMax = max;
        r.offsetMin = r.offsetMax = Vector2.zero;
    }

    private void OnDestroy() => ResourceSprites.Release(sprites.ToArray());
}