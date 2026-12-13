using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

// Aviso de calor: cuando la barra de calor baja de startFraction (un cuarto desde el 13/12), los bordes de la pantalla parpadean en naranja
// (más fuerte y más rápido cuanto menos queda) y, de vez en cuando, la imagen se ve borrosa un momento (mareo).
// Va en la Main Camera. Crea sus propios objetos de UI al empezar (no hay que montar nada en la escena).
// La borrosidad: mientras dura el mareo, la cámara dibuja en una textura, se hace una copia borrosa
// (reduciéndola varias veces) y se enseñan las dos mezcladas. Fuera del mareo la cámara funciona normal.
[RequireComponent(typeof(Camera))]
public class HeatDangerEffect : MonoBehaviour
{
    [Tooltip("Estamina de calor del jugador. Vacío = se busca sola.")]
    public HeatStamina heat;
    [Tooltip("Por debajo de esta fracción de la barra empieza el efecto (0.25 = un cuarto; antes 0.5).")]
    [Range(0.05f, 1f)] public float startFraction = 0.25f;
    [Tooltip("Cómo crece la intensidad desde que empieza hasta la barra vacía: 1 = igual todo el rato, 2 o más = empieza muy suave y se intensifica al final.")]
    [Range(1f, 4f)] public float intensityCurve = 2f;

    [Header("Bordes naranjas")]
    public bool edgesEnabled = true;
    public Color edgeColor = new Color(1f, 0.45f, 0.05f);
    [Tooltip("Opacidad del borde justo al empezar el efecto.")]
    [Range(0f, 1f)] public float edgeAlphaStart = 0.03f;
    [Tooltip("Opacidad del borde con la barra casi vacía.")]
    [Range(0f, 1f)] public float edgeAlphaEnd = 0.45f;
    [Tooltip("Grosor del borde: bajo = solo el filo de la pantalla, alto = entra mucho hacia el centro.")]
    [Range(0.05f, 1f)] public float edgeThickness = 0.35f;
    [Tooltip("Parpadeos por segundo justo al bajar de la mitad.")]
    [Min(0f)] public float pulseSpeedMin = 0.7f;
    [Tooltip("Parpadeos por segundo con la barra casi vacía.")]
    [Min(0f)] public float pulseSpeedMax = 2f;
    [Tooltip("Cuánto se apaga el borde en cada parpadeo (0 = no parpadea, 1 = desaparece del todo).")]
    [Range(0f, 1f)] public float pulseDepth = 0.7f;
    [Tooltip("Velocidad a la que aparece y desaparece el borde al cruzar la mitad (opacidad por segundo).")]
    [Min(0.1f)] public float edgeFadeSpeed = 1.5f;

    [Header("Visión borrosa (mareo)")]
    public bool blurEnabled = true;
    [Tooltip("Segundos entre mareos justo al bajar de la mitad (mínimo y máximo; se elige al azar).")]
    public Vector2 blurIntervalStart = new Vector2(7f, 11f);
    [Tooltip("Segundos entre mareos con la barra casi vacía (mínimo y máximo).")]
    public Vector2 blurIntervalEnd = new Vector2(2.5f, 4.5f);
    [Tooltip("Segundos que tarda en ponerse borrosa.")]
    [Min(0.05f)] public float blurFadeIn = 0.4f;
    [Tooltip("Segundos que se queda borrosa.")]
    [Min(0f)] public float blurHold = 0.5f;
    [Tooltip("Segundos que tarda en volver a verse bien.")]
    [Min(0.05f)] public float blurFadeOut = 0.9f;
    [Tooltip("Lo borrosa que se ve (cada punto más = el doble de borrosa).")]
    [Range(1, 5)] public int blurLevels = 3;
    [Tooltip("Fuerza del mareo justo al bajar de la mitad, comparada con la de la barra casi vacía (0-1).")]
    [Range(0f, 1f)] public float blurStrengthAtStart = 0.2f;

    private Camera cam;
    private Camera screenCam;          // cámara vacía que dibuja en pantalla mientras la principal dibuja en la textura
    private Image edgeImage;
    private RawImage sharpImage;
    private RawImage blurImage;
    private Texture2D edgeTexture;
    private float edgeTextureThickness = -1f;
    private float edgeAlpha;
    private float pulsePhase;

    private RenderTexture sceneTexture;   // lo que dibuja la cámara durante el mareo
    private RenderTexture blurTexture;    // copia borrosa
    private readonly RenderTexture[] steps = new RenderTexture[6];
    private float blurTimer = -1f;        // segundos hasta el próximo mareo (<0 = sin programar)
    private float blurClock = -1f;        // segundos dentro del mareo actual (<0 = no hay mareo)

    private void Awake()
    {
        cam = GetComponent<Camera>();
        CreateOverlay();
    }

    private void Start()
    {
        if (heat == null) heat = FindAnyObjectByType<HeatStamina>();
        if (heat == null)
            Debug.LogWarning("HeatDangerEffect: no hay HeatStamina en la escena; el efecto no hace nada.", this);
    }

    private void OnEnable() => RenderPipelineManager.endCameraRendering += OnEndCameraRendering;

    private void OnDisable()
    {
        RenderPipelineManager.endCameraRendering -= OnEndCameraRendering;
        StopBlurRendering();
        if (edgeImage != null) edgeImage.enabled = false;
        edgeAlpha = 0f;
        blurClock = -1f;
        blurTimer = -1f;
    }

    private void OnDestroy()
    {
        if (edgeTexture != null) Destroy(edgeTexture);
    }

    // ---------- Objetos de UI ----------

    // Canvas propio por debajo del HUD (que está en 0): imagen nítida, imagen borrosa y bordes
    private void CreateOverlay()
    {
        var canvasObject = new GameObject("Efecto Calor (auto)");
        var canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = -10;

        sharpImage = CreateFullScreen<RawImage>(canvasObject.transform, "Nitida");
        blurImage = CreateFullScreen<RawImage>(canvasObject.transform, "Borrosa");
        edgeImage = CreateFullScreen<Image>(canvasObject.transform, "Bordes");
        sharpImage.enabled = false;
        blurImage.enabled = false;
        edgeImage.enabled = false;

        // Cámara que solo pinta de negro: así siempre hay una cámara dibujando en pantalla
        var screenObject = new GameObject("Camara Pantalla (auto)");
        screenObject.transform.SetParent(transform, false);
        screenCam = screenObject.AddComponent<Camera>();
        screenCam.clearFlags = CameraClearFlags.SolidColor;
        screenCam.backgroundColor = Color.black;
        screenCam.cullingMask = 0;
        screenCam.orthographic = true;
        screenCam.depth = cam.depth - 1f;
        screenCam.enabled = false;
    }

    private static T CreateFullScreen<T>(Transform parent, string name) where T : Graphic
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rect = (RectTransform)go.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        T graphic = go.AddComponent<T>();
        graphic.raycastTarget = false;
        return graphic;
    }

    // ---------- Cada frame ----------

    private void LateUpdate()
    {
        // Time.deltaTime vale 0 con la mochila abierta: el efecto también se pausa
        float dt = Time.deltaTime;

        bool active = heat != null && heat.CurrentHeat > 0f && heat.Normalized < startFraction;
        // 0 justo al bajar de la mitad, 1 con la barra vacía
        float danger = heat != null ? Mathf.Clamp01(1f - heat.Normalized / startFraction) : 0f;

        // Opacidad y fuerza del mareo: empiezan muy suaves y llegan al máximo con la barra vacía
        float strength = Mathf.Pow(danger, intensityCurve);
        UpdateEdges(active, danger, strength, dt);
        UpdateBlur(active, danger, strength, dt);
    }

    private void UpdateEdges(bool active, float danger, float strength, float dt)
    {
        float goal = active && edgesEnabled ? Mathf.Lerp(edgeAlphaStart, edgeAlphaEnd, strength) : 0f;
        edgeAlpha = Mathf.MoveTowards(edgeAlpha, goal, edgeFadeSpeed * dt);

        if (edgeAlpha <= 0.001f)
        {
            edgeImage.enabled = false;
            pulsePhase = 0f;
            return;
        }

        if (!Mathf.Approximately(edgeTextureThickness, edgeThickness)) BuildEdgeTexture();

        // Parpadeo: sube y baja suave, más rápido cuanto menos calor queda
        pulsePhase += Mathf.Lerp(pulseSpeedMin, pulseSpeedMax, danger) * dt;
        float wave = 0.5f + 0.5f * Mathf.Sin(pulsePhase * Mathf.PI * 2f);
        float alpha = edgeAlpha * Mathf.Lerp(1f - pulseDepth, 1f, wave);

        Color c = edgeColor;
        c.a = alpha;
        edgeImage.color = c;
        edgeImage.enabled = true;
    }

    // Textura blanca, transparente en el centro y opaca hacia los bordes (se colorea con edgeColor)
    private void BuildEdgeTexture()
    {
        const int size = 128;
        if (edgeTexture == null)
        {
            edgeTexture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                name = "Bordes Calor"
            };
        }

        var pixels = new Color32[size * size];
        float inner = 1f - edgeThickness;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float u = Mathf.Abs((x + 0.5f) / size * 2f - 1f);
                float v = Mathf.Abs((y + 0.5f) / size * 2f - 1f);
                // Forma de rectángulo redondeado: pegada a los bordes, más fuerte en las esquinas
                float r = Mathf.Pow(Mathf.Pow(u, 4f) + Mathf.Pow(v, 4f), 0.25f);
                float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(inner, 1f, r));
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(a * a * 255f));
            }
        }
        edgeTexture.SetPixels32(pixels);
        edgeTexture.Apply();

        edgeImage.sprite = Sprite.Create(edgeTexture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        edgeTextureThickness = edgeThickness;
    }

    private void UpdateBlur(bool active, float danger, float strength, float dt)
    {
        float amount = 0f;

        if (blurClock >= 0f)
        {
            // Mareo en marcha: sube, se queda y baja
            blurClock += dt;
            float holdEnd = blurFadeIn + blurHold;
            if (blurClock < blurFadeIn) amount = blurClock / blurFadeIn;
            else if (blurClock < holdEnd) amount = 1f;
            else if (blurClock < holdEnd + blurFadeOut) amount = 1f - (blurClock - holdEnd) / blurFadeOut;
            else
            {
                blurClock = -1f;
                blurTimer = -1f;
            }
            amount = Mathf.SmoothStep(0f, 1f, amount) * Mathf.Lerp(blurStrengthAtStart, 1f, strength);
        }
        else if (active && blurEnabled)
        {
            // Esperando al próximo mareo (el primero no llega nada más bajar de la mitad)
            if (blurTimer < 0f) blurTimer = NextBlurInterval(danger);
            blurTimer -= dt;
            if (blurTimer <= 0f) blurClock = 0f;
        }
        else
        {
            blurTimer = -1f;
        }

        // Durante el cambio de nivel la cámara la usa LevelTransition
        if (amount <= 0.001f || LevelTransition.Busy)
        {
            StopBlurRendering();
            return;
        }

        StartBlurRendering();
        blurImage.color = new Color(1f, 1f, 1f, amount);
    }

    private float NextBlurInterval(float danger)
    {
        Vector2 range = Vector2.Lerp(blurIntervalStart, blurIntervalEnd, danger);
        return Random.Range(Mathf.Min(range.x, range.y), Mathf.Max(range.x, range.y));
    }

    // ---------- Dibujo borroso ----------

    private void StartBlurRendering()
    {
        int w = Mathf.Max(1, Screen.width);
        int h = Mathf.Max(1, Screen.height);
        if (sceneTexture == null || sceneTexture.width != w || sceneTexture.height != h)
        {
            ReleaseTextures();
            sceneTexture = new RenderTexture(w, h, 24) { name = "Calor Escena" };
            blurTexture = new RenderTexture(Mathf.Max(1, w / 2), Mathf.Max(1, h / 2), 0)
            {
                name = "Calor Borrosa",
                filterMode = FilterMode.Bilinear
            };
        }

        cam.targetTexture = sceneTexture;
        screenCam.enabled = true;
        sharpImage.texture = sceneTexture;
        blurImage.texture = blurTexture;
        sharpImage.enabled = true;
        blurImage.enabled = true;
    }

    private void StopBlurRendering()
    {
        if (cam != null && cam.targetTexture == sceneTexture) cam.targetTexture = null;
        if (screenCam != null) screenCam.enabled = false;
        if (sharpImage != null) sharpImage.enabled = false;
        if (blurImage != null) blurImage.enabled = false;
        ReleaseTextures();
    }

    private void ReleaseTextures()
    {
        if (cam != null && cam.targetTexture == sceneTexture) cam.targetTexture = null;
        if (sceneTexture != null) { sceneTexture.Release(); Destroy(sceneTexture); sceneTexture = null; }
        if (blurTexture != null) { blurTexture.Release(); Destroy(blurTexture); blurTexture = null; }
    }

    // Después de que la cámara dibuje: se reduce la imagen varias veces (cada vez a la mitad) y se vuelve a ampliar.
    // Al reducir, cada punto mezcla los de alrededor: eso la deja borrosa.
    private void OnEndCameraRendering(ScriptableRenderContext context, Camera rendered)
    {
        if (rendered != cam || sceneTexture == null || cam.targetTexture != sceneTexture) return;

        int levels = Mathf.Clamp(blurLevels, 1, steps.Length);
        int w = sceneTexture.width;
        int h = sceneTexture.height;
        RenderTexture source = sceneTexture;

        for (int i = 0; i < levels; i++)
        {
            w = Mathf.Max(1, w / 2);
            h = Mathf.Max(1, h / 2);
            steps[i] = RenderTexture.GetTemporary(w, h, 0, sceneTexture.format);
            steps[i].filterMode = FilterMode.Bilinear;
            Graphics.Blit(source, steps[i]);
            source = steps[i];
        }
        for (int i = levels - 2; i >= 0; i--)
        {
            Graphics.Blit(source, steps[i]);
            source = steps[i];
        }
        Graphics.Blit(source, blurTexture);

        for (int i = 0; i < levels; i++)
        {
            RenderTexture.ReleaseTemporary(steps[i]);
            steps[i] = null;
        }
    }
}
