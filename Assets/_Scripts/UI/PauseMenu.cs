using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// Menú de pausa (Esc, P o Start del mando).
// Congela el juego donde está, pone detrás la pantalla con un desenfoque ligero y un tinte azulado,
// la escarcha que crece desde los bordes (Resources/Pausa/Hielo_1..N), el título "PAUSA" (Resources/Pausa/Letras)
// y tres botones provisionales: Continuar, Opções, Sair do jogo.
// Se crea solo al cargar cualquier escena; si pones uno en la escena a mano, se usa ese (y sus valores del Inspector).
public class PauseMenu : MonoBehaviour
{
    [Header("Fondo")]
    [Tooltip("Pasos de reducción a la mitad para el desenfoque (1 = muy ligero, 3 = fuerte).")]
    [Range(0, 4)] public int blurSteps = 1;
    [Tooltip("Color del tinte azulado que va encima de la pantalla congelada (la A es la opacidad).")]
    public Color tint = new Color(0.55f, 0.75f, 1f, 0.15f);

    [Header("Escarcha")]
    [Tooltip("Segundos que tarda la escarcha en crecer (todos sus fotogramas).")]
    [Min(0.05f)] public float iceAnimTime = 0.45f;

    [Header("Botones (provisionales)")]
    public Vector2 buttonSize = new Vector2(360f, 70f);
    public float buttonSpacing = 20f;
    [Tooltip("Altura del primer botón respecto al centro de la pantalla (píxeles de referencia 1920×1080).")]
    public float buttonsTopY = -40f;
    public Color buttonColor = new Color(0.08f, 0.2f, 0.33f, 0.85f);
    public Color textColor = Color.white;

    public bool IsPaused { get; private set; }

    private InputAction pauseAction;
    private float timeScaleBefore = 1f;
    private GameObject root;
    private RawImage blurImage, iceImage;
    private TextMeshProUGUI optionsLabel;
    private GameObject firstButton;
    private RenderTexture blurTexture;
    private Texture2D[] iceFrames;
    private Coroutine routine;

    // Crea uno solo si la escena no tiene (sobrevive a los cambios de nivel)
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoCreate()
    {
        if (FindAnyObjectByType<PauseMenu>() != null) return;
        GameObject go = new GameObject("Menu de Pausa (auto)");
        DontDestroyOnLoad(go);
        go.AddComponent<PauseMenu>();
    }

    private void Awake()
    {
        pauseAction = new InputAction("Pausa", InputActionType.Button);
        pauseAction.AddBinding("<Keyboard>/escape");
        pauseAction.AddBinding("<Keyboard>/p");
        pauseAction.AddBinding("<Gamepad>/start");
    }

    private void OnEnable() => pauseAction.Enable();

    private void OnDisable()
    {
        pauseAction.Disable();
        if (IsPaused) Resume();
    }

    private void OnDestroy()
    {
        pauseAction.Dispose();
        ReleaseBlur();
    }

    private void Update()
    {
        if (!pauseAction.WasPressedThisFrame()) return;
        if (IsPaused) Resume();
        else if (CanPause()) Pause();
    }

    // No se pausa con la mochila abierta ni durante el paso de nivel
    private bool CanPause()
    {
        if (LevelTransition.Busy) return false;
        foreach (BackpackUI ui in FindObjectsByType<BackpackUI>(FindObjectsSortMode.None))
            if (ui.IsOpen) return false;
        return true;
    }

    public void Pause()
    {
        if (IsPaused) return;
        IsPaused = true;
        timeScaleBefore = Time.timeScale;
        Time.timeScale = 0f;
        AudioListener.pause = true;
        routine = StartCoroutine(ShowRoutine());
    }

    public void Resume()
    {
        if (!IsPaused) return;
        IsPaused = false;
        if (routine != null) StopCoroutine(routine);
        routine = null;
        Time.timeScale = timeScaleBefore;
        AudioListener.pause = false;
        if (root != null) root.SetActive(false);
        ReleaseBlur();
    }

    private IEnumerator ShowRoutine()
    {
        // Captura la pantalla tal como está (todavía sin el menú)
        yield return new WaitForEndOfFrame();
        if (root == null) Build();

        Texture2D shot = ScreenCapture.CaptureScreenshotAsTexture();
        BuildBlur(shot);
        Destroy(shot);

        if (optionsLabel != null) optionsLabel.gameObject.SetActive(false);
        root.SetActive(true);
        SelectFirstButton();

        // La escarcha crece fotograma a fotograma (tiempo sin escalar: el juego está parado)
        if (iceFrames.Length == 0) yield break;
        float t = 0f;
        while (t < iceAnimTime)
        {
            int i = Mathf.Min((int)(t / iceAnimTime * iceFrames.Length), iceFrames.Length - 1);
            iceImage.texture = iceFrames[i];
            yield return null;
            t += Time.unscaledDeltaTime;
        }
        iceImage.texture = iceFrames[iceFrames.Length - 1];
        routine = null;
    }

    // Desenfoque sin shaders: reducir a la mitad unas veces con filtro bilineal
    private void BuildBlur(Texture2D source)
    {
        ReleaseBlur();
        int w = source.width, h = source.height;
        RenderTexture current = RenderTexture.GetTemporary(w, h, 0);
        current.filterMode = FilterMode.Bilinear;
        Graphics.Blit(source, current);
        for (int i = 0; i < blurSteps; i++)
        {
            w = Mathf.Max(1, w / 2);
            h = Mathf.Max(1, h / 2);
            RenderTexture next = RenderTexture.GetTemporary(w, h, 0);
            next.filterMode = FilterMode.Bilinear;
            Graphics.Blit(current, next);
            RenderTexture.ReleaseTemporary(current);
            current = next;
        }
        blurTexture = new RenderTexture(w, h, 0) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        Graphics.Blit(current, blurTexture);
        RenderTexture.ReleaseTemporary(current);
        blurImage.texture = blurTexture;
    }

    private void ReleaseBlur()
    {
        if (blurTexture == null) return;
        if (blurImage != null) blurImage.texture = null;
        blurTexture.Release();
        Destroy(blurTexture);
        blurTexture = null;
    }

    // ---------- Construcción del menú (una vez) ----------

    private void Build()
    {
        EnsureEventSystem();

        // Fotogramas de la escarcha: Hielo_1, Hielo_2... hasta que falte uno
        var list = new System.Collections.Generic.List<Texture2D>();
        for (int i = 1; i <= 60; i++)
        {
            Texture2D tex = Resources.Load<Texture2D>($"Pausa/Hielo_{i}");
            if (tex == null) break;
            list.Add(tex);
        }
        iceFrames = list.ToArray();
        Texture2D letters = Resources.Load<Texture2D>("Pausa/Letras");

        root = new GameObject("Canvas Pausa", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        root.transform.SetParent(transform, false);
        Canvas canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;   // encima de todo
        CanvasScaler scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        blurImage = FullScreen<RawImage>("Pantalla congelada", root.transform);
        Image tintImage = FullScreen<Image>("Tinte azul", root.transform);
        tintImage.color = tint;
        tintImage.raycastTarget = true;   // bloquea clics al juego

        // Escarcha y letras: mismo tamaño que el dibujo (2880×1800), cubriendo la pantalla sin deformarse
        iceImage = Covering("Escarcha", root.transform, iceFrames.Length > 0 ? iceFrames[0] : null);
        if (letters != null) Covering("Letras PAUSA", root.transform, letters);

        // Botones
        float y = buttonsTopY;
        firstButton = MakeButton("Continuar", y, Resume);
        y -= buttonSize.y + buttonSpacing;
        MakeButton("Opções", y, ShowOptions);
        y -= buttonSize.y + buttonSpacing;
        MakeButton("Sair do jogo", y, QuitGame);
        y -= buttonSize.y + buttonSpacing;

        optionsLabel = MakeText("Aviso opções", root.transform, "Opções: em breve.", 30f);
        RectTransform r = optionsLabel.rectTransform;
        r.anchoredPosition = new Vector2(0f, y);
        r.sizeDelta = new Vector2(600f, 50f);

        root.SetActive(false);
    }

    private static T FullScreen<T>(string name, Transform parent) where T : Graphic
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(T));
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        T g = go.GetComponent<T>();
        g.raycastTarget = false;
        return g;
    }

    private static RawImage Covering(string name, Transform parent, Texture2D tex)
    {
        RawImage img = FullScreen<RawImage>(name, parent);
        img.texture = tex;
        if (tex != null)
        {
            AspectRatioFitter fit = img.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = (float)tex.width / tex.height;
        }
        return img;
    }

    private GameObject MakeButton(string label, float y, UnityEngine.Events.UnityAction onClick)
    {
        GameObject go = new GameObject("Botón " + label, typeof(RectTransform), typeof(Image), typeof(Button));
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.SetParent(root.transform, false);
        rect.sizeDelta = buttonSize;
        rect.anchoredPosition = new Vector2(0f, y);
        go.GetComponent<Image>().color = buttonColor;

        Button button = go.GetComponent<Button>();
        ColorBlock colors = button.colors;
        colors.highlightedColor = new Color(0.6f, 0.85f, 1f);
        colors.selectedColor = new Color(0.6f, 0.85f, 1f);
        colors.pressedColor = new Color(0.4f, 0.6f, 0.8f);
        button.colors = colors;
        button.onClick.AddListener(onClick);

        TextMeshProUGUI text = MakeText("Texto", go.transform, label, 36f);
        RectTransform tr = text.rectTransform;
        tr.anchorMin = Vector2.zero;
        tr.anchorMax = Vector2.one;
        tr.offsetMin = tr.offsetMax = Vector2.zero;
        return go;
    }

    private TextMeshProUGUI MakeText(string name, Transform parent, string content, float size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        TextMeshProUGUI text = go.GetComponent<TextMeshProUGUI>();
        text.text = content;
        text.fontSize = size;
        text.color = textColor;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        return text;
    }

    // Los botones necesitan un EventSystem; si la escena no tiene, se crea uno
    private void EnsureEventSystem()
    {
        if (EventSystem.current != null || FindAnyObjectByType<EventSystem>() != null) return;
        GameObject es = new GameObject("EventSystem (pausa)", typeof(EventSystem), typeof(InputSystemUIInputModule));
        es.transform.SetParent(transform, false);
    }

    // Para el mando y el teclado: el primer botón queda marcado
    private void SelectFirstButton()
    {
        if (EventSystem.current != null && firstButton != null)
            EventSystem.current.SetSelectedGameObject(firstButton);
    }

    private void ShowOptions()
    {
        // Provisional: aún no hay pantalla de opciones
        if (optionsLabel != null) optionsLabel.gameObject.SetActive(true);
    }

    private void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
