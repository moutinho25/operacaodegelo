using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// Menú de pausa (Esc, P o Start del mando).
// Congela el juego donde está, pone detrás la pantalla con un desenfoque ligero y un tinte azulado,
// la escarcha que crece desde los bordes (Resources/Pausa/Escarcha, con zoom out), el título "PAUSA" (Resources/Pausa/Letras)
// y tres botones provisionales: Continuar, Opções, Sair do jogo.
// Se crea solo al cargar cualquier escena; si pones uno en la escena a mano, se usa ese (y sus valores del Inspector).
public class PauseMenu : MonoBehaviour
{
    [Header("Fondo")]
    [Tooltip("Pasos de reducción a la mitad para el desenfoque (1 = muy ligero, 3 = fuerte).")]
    [Range(0, 4)] public int blurSteps = 2;
    [Tooltip("Color del tinte azulado que va encima de la pantalla congelada (la A es la opacidad).")]
    public Color tint = new Color(0.55f, 0.75f, 1f, 0f);
    [Tooltip("Color que oscurece la pantalla congelada (el mismo azul que el fondo de la mochila). Blanco = sin cambio.")]
    public Color screenColor = new Color(0.78f, 0.88f, 0.93f, 1f);   // celeste hielo

    [Header("Escarcha")]
    [Tooltip("Segundos que tarda la escarcha en crecer (todos sus fotogramas).")]
    [Min(0.05f)] public float iceAnimTime = 0.6f;
    [Tooltip("Tamaño de la escarcha al empezar la entrada (luego se encoge a 1: zoom out).")]
    [Min(1f)] public float iceStartScale = 1.8f;

    [Header("Salida")]
    [Tooltip("Segundos de la animación al quitar la pausa: PAUSA sube, crece y se desvanece, y la escarcha se retira.")]
    [Min(0.05f)] public float exitTime = 0.35f;
    [Tooltip("Parte de la entrada que espera PAUSA antes de aparecer (0 = a la vez que la escarcha).")]
    [Range(0f, 0.9f)] public float lettersDelay = 0.25f;
    [Tooltip("Cuánto se pasa de tamaño PAUSA al aparecer antes de rebotar (0 = sin rebote).")]
    [Min(0f)] public float lettersOvershoot = 1.7f;

    private RawImage lettersImage;
    private Image tintImage;
    private readonly System.Collections.Generic.List<GameObject> buttons = new System.Collections.Generic.List<GameObject>();
    private bool closing;
    private Vector2 lettersRestPos;   // sitio normal de PAUSA (el AspectRatioFitter lo deja en el centro)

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
    private RawImage sharpImage, blurImage, iceImage;

    // Fondo: 0 = pantalla nítida con sus colores, 1 = desenfocada y teñida (screenColor)
    private void SetBackground(float amount)
    {
        Color c = Color.Lerp(Color.white, screenColor, amount);
        sharpImage.color = c;
        blurImage.color = new Color(c.r, c.g, c.b, amount);
    }
    private float icePos;   // avance de la escarcha: 0 = fuera (grande y transparente), 1 = en su sitio

    // Zoom out: la escarcha empieza ampliada (los bordes fuera de pantalla) y se encoge hasta su tamaño,
    // así parece que el hielo se cierra desde los bordes.
    private void SetIce(float progress, float alpha)
    {
        if (iceImage == null) return;
        icePos = Mathf.Clamp01(progress);
        iceImage.rectTransform.localScale = Vector3.one * Mathf.Lerp(iceStartScale, 1f, icePos);
        iceImage.color = new Color(1f, 1f, 1f, alpha);
    }
    private TextMeshProUGUI optionsLabel;
    private GameObject firstButton;
    private RenderTexture blurTexture;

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

    // Quitar la pausa con animación de salida (el juego sigue parado hasta que acaba)
    public void Resume()
    {
        if (!IsPaused || closing) return;
        if (routine != null) StopCoroutine(routine);
        routine = null;
        if (root == null || !root.activeSelf || !isActiveAndEnabled) { CloseNow(); return; }
        closing = true;
        routine = StartCoroutine(ExitRoutine());
    }

    // PAUSA sube, crece y se desvanece; la escarcha se retira; el fondo se aclara
    private IEnumerator ExitRoutine()
    {
        foreach (GameObject b in buttons) b.SetActive(false);
        if (optionsLabel != null) optionsLabel.gameObject.SetActive(false);
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);

        RectTransform letters = lettersImage != null ? lettersImage.rectTransform : null;
        float startIce = icePos;

        float t = 0f;
        while (t < exitTime)
        {
            float k = t / exitTime;
            float ease = Mathf.SmoothStep(0f, 1f, k);   // suave al empezar y al acabar
            if (letters != null)
            {
                // PAUSA se hincha un poco y se encoge hasta desaparecer (va por su cuenta, más rápida que la escarcha)
                float lk = Mathf.Clamp01(k / 0.7f);
                letters.localScale = Vector3.one * Mathf.LerpUnclamped(1f, 0f, EaseInBack(lk));
                lettersImage.color = new Color(1f, 1f, 1f, 1f - lk * lk);
            }
            SetIce(startIce * (1f - ease), 1f - ease);
            tintImage.color = new Color(tint.r, tint.g, tint.b, tint.a * (1f - k));
            SetBackground(1f - ease);   // vuelve a la pantalla nítida y con sus colores
            yield return null;
            t += Time.unscaledDeltaTime;
        }

        CloseNow();   // también devuelve PAUSA a su sitio
    }

    // Curvas con rebote: OutBack se pasa del final y vuelve; InBack retrocede un poco antes de arrancar
    private float EaseOutBack(float x) { float s = lettersOvershoot; x -= 1f; return 1f + (s + 1f) * x * x * x + s * x * x; }
    private float EaseInBack(float x) { float s = lettersOvershoot; return (s + 1f) * x * x * x - s * x * x; }

    // PAUSA vuelve a su sitio, tamaño y opacidad normales
    private void ResetLetters()
    {
        if (lettersImage == null) return;
        lettersImage.rectTransform.anchoredPosition = lettersRestPos;
        lettersImage.rectTransform.localScale = Vector3.one;
        lettersImage.color = Color.white;
    }

    // Cierre inmediato: devuelve todo a su estado para la próxima pausa
    private void CloseNow()
    {
        if (routine != null) StopCoroutine(routine);
        routine = null;
        closing = false;
        IsPaused = false;
        Time.timeScale = timeScaleBefore;
        AudioListener.pause = false;
        if (root != null)
        {
            root.SetActive(false);
            foreach (GameObject b in buttons) b.SetActive(true);
            ResetLetters();
            SetIce(0f, 0f);
            SetBackground(0f);
            tintImage.color = tint;
        }
        ReleaseBlur();
    }

    private IEnumerator ShowRoutine()
    {
        // Captura la pantalla tal como está (todavía sin el menú)
        yield return new WaitForEndOfFrame();
        if (root == null) Build();

        Texture2D shot = ScreenCapture.CaptureScreenshotAsTexture();
        BuildBlur(shot);
        sharpImage.texture = shot;   // la nítida queda debajo; se destruye al cerrar

        if (optionsLabel != null) optionsLabel.gameObject.SetActive(false);
        // Entrada: la escarcha crece, PAUSA baja desde arriba encogiéndose y aparece, el fondo se tiñe.
        // Los botones salen al terminar. Tiempo sin escalar: el juego está parado.
        foreach (GameObject b in buttons) b.SetActive(false);
        root.SetActive(true);

        RectTransform letters = lettersImage != null ? lettersImage.rectTransform : null;
        float t = 0f;
        while (t < iceAnimTime)
        {
            float k = t / iceAnimTime;
            float ease = Mathf.SmoothStep(0f, 1f, k);   // suave al empezar y al acabar
            SetIce(ease, Mathf.Clamp01(k * 3f));
            if (letters != null)
            {
                // PAUSA aparece con un 'pop' (crece pasándose un poco y rebota a su tamaño),
                // empezando cuando la escarcha ya va entrando
                float lk = Mathf.Clamp01((k - lettersDelay) / (1f - lettersDelay));
                letters.anchoredPosition = lettersRestPos;
                letters.localScale = Vector3.one * EaseOutBack(lk);
                lettersImage.color = new Color(1f, 1f, 1f, Mathf.Clamp01(lk * 3f));
            }
            tintImage.color = new Color(tint.r, tint.g, tint.b, tint.a * k);
            SetBackground(ease);   // la pantalla se desenfoca y se tiñe poco a poco
            yield return null;
            t += Time.unscaledDeltaTime;
        }
        SetIce(1f, 1f);
        ResetLetters();
        tintImage.color = tint;
        SetBackground(1f);
        foreach (GameObject b in buttons) b.SetActive(true);
        SelectFirstButton();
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
        // Volver a ampliar paso a paso (cada paso suaviza): así no se ven cuadros
        for (int i = 0; i < blurSteps; i++)
        {
            w *= 2;
            h *= 2;
            RenderTexture up = RenderTexture.GetTemporary(w, h, 0);
            up.filterMode = FilterMode.Bilinear;
            Graphics.Blit(current, up);
            RenderTexture.ReleaseTemporary(current);
            current = up;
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
        if (sharpImage != null && sharpImage.texture != null) { Destroy(sharpImage.texture); sharpImage.texture = null; }
        blurTexture.Release();
        Destroy(blurTexture);
        blurTexture = null;
    }

    // ---------- Construcción del menú (una vez) ----------

    private void Build()
    {
        EnsureEventSystem();

        Texture2D ice = Resources.Load<Texture2D>("Pausa/Escarcha");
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

        sharpImage = FullScreen<RawImage>("Pantalla congelada", root.transform);
        blurImage = FullScreen<RawImage>("Pantalla desenfocada", root.transform);
        tintImage = FullScreen<Image>("Tinte azul", root.transform);
        tintImage.color = tint;
        tintImage.raycastTarget = true;   // bloquea clics al juego

        // Escarcha y letras: mismo tamaño que el dibujo (2880×1800), cubriendo la pantalla sin deformarse
        iceImage = Covering("Escarcha", root.transform, ice);
        if (letters != null) lettersImage = Covering("Letras PAUSA", root.transform, letters);

        // Botones
        float y = buttonsTopY;
        firstButton = MakeButton("Continuar", y, Resume);
        buttons.Add(firstButton);
        y -= buttonSize.y + buttonSpacing;
        buttons.Add(MakeButton("Opções", y, ShowOptions));
        y -= buttonSize.y + buttonSpacing;
        buttons.Add(MakeButton("Sair do jogo", y, QuitGame));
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
