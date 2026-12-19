using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Barra de estamina física ("Resistência"). Solo lee los datos de PhysicalStamina; no cambia nada del juego.
// Se mide contra la estamina con TODOS los pingüinos (AllyProgression.MaxPossibleStamina): sin pingüinos se ve
// a un cuarto (fillWithoutAllies), cada pingüino rescatado la sube un poco y con los 14 está llena del todo.
// Con el primer pingüino del primer nivel, la parte verde del anillo sale grande en el centro, con la pantalla
// desenfocada detrás, y sube despacio (una sola vez por partida). En los demás rescates el HUD crece un poco en su sitio.
// Aviso de contagio (sección 6): morado y parpadeando mientras Contagion.ShowWarning.
// Dos formas de uso:
//  - Greybox: relleno rectangular cuyo ancho se ajusta.
//  - Arte (HUD): relleno con Image Type = Filled (el anillo); se anima con FillAnimation (suave, rastro, respiración).
public class StaminaBar : MonoBehaviour
{
    [Header("Referencias")]
    [Tooltip("Estamina física del jugador.")]
    public PhysicalStamina stamina;
    [Tooltip("Imagen de relleno (hija de esta barra). Si su Image Type es Filled, se usa fillAmount y la animación; si no, se ajusta su ancho.")]
    public Image fillImage;
    [Tooltip("Animación del relleno (solo con Image Type = Filled).")]
    public FillAnimation fillAnimation = new FillAnimation { shimmerAmount = 0.08f, shimmerSpeed = 0.6f };
    [Tooltip("Texto de la barra (opcional).")]
    public TMP_Text label;
    [Tooltip("Contagio del jugador (opcional). Mientras haya infiltrados desenmascarados drenando, la barra se pone morada y parpadea.")]
    public Contagion contagion;

    [Header("Medida de la barra")]
    [Tooltip("Marcado: la barra se mide contra la estamina con TODOS los pingüinos (al empezar no está llena; con los 14, llena). " +
             "Desmarcado: contra la estamina máxima actual (siempre llena al descansar).")]
    public bool measureAgainstAllAllies = true;
    [Tooltip("Progresión por aliados del Jugador. Vacío = se busca junto a la estamina.")]
    public AllyProgression allyProgression;
    [Tooltip("Cuánto se ve lleno el anillo con la estamina llena y SIN pingüinos (0,25 = un cuarto). Con los 14, lleno del todo. " +
             "Solo es visual: cada pingüino suma lo mismo al anillo. 0 = proporción real.")]
    [Range(0f, 1f)] public float fillWithoutAllies = 0.25f;

    [Header("Primer pingüino: anillo verde en el centro")]
    public bool zoomOnFirstRescue = true;
    [Tooltip("Escena del primer nivel: solo se enseña ahí.")]
    public string firstLevelScene = "Nivel1";
    [Tooltip("Tamaño del anillo verde, en fracción del alto de la pantalla.")]
    [Range(0.1f, 1f)] public float centerRingSize = 0.5f;
    [Tooltip("Dónde queda, en fracción de la pantalla (0,5 / 0,5 = el centro).")]
    public Vector2 centerRingPoint = new Vector2(0.5f, 0.5f);
    [Tooltip("Lo borrosa que se ve la pantalla de detrás.")]
    [Range(1, 6)] public int centerBlur = 4;
    [Tooltip("Cuánto se oscurece la pantalla de detrás (0 = nada).")]
    [Range(0f, 1f)] public float centerDarken = 0.3f;
    [Tooltip("Segundos que tarda en acercarse.")]
    [Min(0.01f)] public float zoomInTime = 0.4f;
    [Tooltip("Segundos que tarda el relleno en subir mientras se ve de cerca.")]
    [Min(0.1f)] public float slowFillTime = 1.5f;
    [Tooltip("Segundos que se queda de cerca después de subir.")]
    [Min(0f)] public float holdTime = 0.5f;
    [Tooltip("Segundos que tarda en volver a su sitio.")]
    [Min(0.01f)] public float zoomOutTime = 0.4f;
    [Tooltip("El jugador no se puede mover mientras dura.")]
    public bool lockPlayerDuringZoom = true;

    [Header("Zoom pequeño en los demás rescates")]
    [Tooltip("Del segundo pingüino en adelante, el HUD crece un poco en su sitio mientras sube el anillo (sin parar al jugador).")]
    public bool smallZoomOnRescue = true;
    [Tooltip("Lo que crece. Vacío = el HUD entero (el padre de esta barra).")]
    public RectTransform zoomRoot;
    [Tooltip("Cuánto crece (1,25 = un 25 % más grande).")]
    [Min(1f)] public float smallZoomScale = 1.25f;
    [Min(0.01f)] public float smallZoomInTime = 0.2f;
    [Tooltip("Segundos que tarda el relleno en subir.")]
    [Min(0.1f)] public float smallFillTime = 0.8f;
    [Min(0f)] public float smallHoldTime = 0.15f;
    [Min(0.01f)] public float smallZoomOutTime = 0.25f;

    [Header("Texto (pt-PT)")]
    public string labelText = "Resistência";
    [Tooltip("Mostrar los números (p. ej. 75/100) junto al texto.")]
    public bool showNumbers = true;

    [Header("Colores")]
    public Color normalColor = new Color(0.2f, 0.8f, 0.2f);
    [Tooltip("Color mientras el jugador está agotado y no puede agarrarse.")]
    public Color exhaustedColor = new Color(0.8f, 0.2f, 0.2f);
    [Tooltip("Color del aviso de contagio (infiltrado contagiando).")]
    public Color infectionColor = new Color(0.6f, 0.2f, 0.85f);

    [Header("Aviso de contagio")]
    [Tooltip("Fuerza el aviso morado parpadeante (para probarlo a mano). El contagio lo activa solo si 'Contagion' está asignado.")]
    [SerializeField] private bool infectionWarning;
    [Tooltip("Parpadeos por segundo.")]
    [Min(0f)] public float blinkSpeed = 2f;
    [Tooltip("Transparencia mínima durante el parpadeo (0 = desaparece del todo).")]
    [Range(0f, 1f)] public float blinkMinAlpha = 0.3f;

    private RectTransform fillRect;
    private int shownCurrent = -1;
    private int shownMax = -1;
    private bool filledMode;

    private Backpack backpack;
    private bool centerRingShown;         // ya se enseñó en esta partida (al perderlo y rescatarlo otra vez no se repite)
    private static readonly Color TrackColor = new Color(0.1f, 0.14f, 0.2f, 0.75f);   // parte vacía del anillo grande
    private bool snapFill;                // pingüinos recuperados del guardado: el anillo se pone en su sitio sin animación
    private GameObject centerOverlay;     // pantalla desenfocada + anillo verde grande
    private RenderTexture centerTexture;
    private Coroutine zoomRoutine;
    private RectTransform zoomingRoot;    // lo que se está agrandando (para dejarlo en su sitio si se corta)
    private Vector3 zoomBasePosition, zoomBaseScale;

    public void SetInfectionWarning(bool active)
    {
        infectionWarning = active;
    }

    private void Awake()
    {
        filledMode = FillAnimation.PrepareFill(this, ref fillImage, out fillRect);
    }

    private void Start()
    {
        if (stamina == null) return;
        if (allyProgression == null) allyProgression = stamina.GetComponent<AllyProgression>();
        backpack = stamina.GetComponent<Backpack>();
        if (backpack != null) backpack.OnPenguinAdded += HandlePenguinAdded;
    }

    private void OnDestroy()
    {
        if (backpack != null) backpack.OnPenguinAdded -= HandlePenguinAdded;
    }

    private void OnDisable()
    {
        StopZoom();
    }

    private void LateUpdate()
    {
        if (stamina == null || fillImage == null) return;

        float t = Fraction();
        if (snapFill)
        {
            snapFill = false;
            fillAnimation.Snap(t);
        }
        Color color = GetFillColor();
        if (filledMode)
        {
            fillAnimation.Apply(fillImage, t, color);
        }
        else
        {
            fillRect.anchorMax = new Vector2(t, 1f);
            fillImage.color = color;
        }
        UpdateLabel();
    }

    // Parte llena de la barra (0..1)
    private float Fraction()
    {
        float current = stamina.CurrentStamina;
        if (!measureAgainstAllAllies || allyProgression == null)
            return Mathf.Clamp01(current / stamina.MaxStamina);

        float baseMax = allyProgression.BaseMaxStamina;
        float fullMax = Mathf.Max(allyProgression.MaxPossibleStamina, stamina.MaxStamina);
        if (fillWithoutAllies <= 0f || baseMax <= 0f || fullMax <= baseMax)
            return Mathf.Clamp01(current / fullMax);

        // Hasta la estamina base, el anillo va de 0 a fillWithoutAllies; lo que dan los pingüinos llena el resto
        if (current <= baseMax) return fillWithoutAllies * current / baseMax;
        return Mathf.Clamp01(fillWithoutAllies + (1f - fillWithoutAllies) * (current - baseMax) / (fullMax - baseMax));
    }

    private Color GetFillColor()
    {
        // Sigue parpadeando aunque el juego esté en pausa (mochila abierta)
        if (infectionWarning || (contagion != null && contagion.ShowWarning))
            return FillAnimation.Blink(infectionColor, blinkSpeed, blinkMinAlpha);

        return stamina.IsExhausted ? exhaustedColor : normalColor;
    }

    // Solo reescribe el texto cuando cambian los números
    private void UpdateLabel()
    {
        if (label == null) return;

        int current = Mathf.CeilToInt(stamina.CurrentStamina);
        int max = Mathf.RoundToInt(stamina.MaxStamina);
        if (current == shownCurrent && max == shownMax) return;

        shownCurrent = current;
        shownMax = max;
        label.text = showNumbers ? $"{labelText} {current}/{max}" : labelText;
    }

    // ---------- Al rescatar un pingüino ----------

    // El anillo verde empieza a crecer tras un rescate (lo escucha el sonido)
    public static event System.Action OnRingGrow;

    private void HandlePenguinAdded(PenguinData penguin)
    {
        // Al continuar la partida o cambiar de nivel la mochila se rellena sola: no es un rescate
        if (backpack.Restoring)
        {
            snapFill = true;
            return;
        }
        if (!filledMode || !isActiveAndEnabled || zoomRoutine != null) return;

        // El primer pingüino de la partida siempre tiene el número 1. Al continuar una partida guardada llega por
        // Restoring (arriba), así que no se repite; si se empieza de cero, vuelve a salir.
        bool first = penguin.Id == 1 && gameObject.scene.name == firstLevelScene && !centerRingShown;
        if (first && zoomOnFirstRescue)
        {
            centerRingShown = true;
            zoomRoutine = StartCoroutine(CenterRing());
        }
        else if (smallZoomOnRescue)
        {
            zoomRoutine = StartCoroutine(SmallZoom());
        }
    }

    // Primer pingüino: solo la parte verde, grande en el centro, con la pantalla desenfocada detrás
    private IEnumerator CenterRing()
    {
        fillAnimation.speedOverride = 0f;   // el relleno se queda quieto: aún enseña lo que había antes del rescate
        if (lockPlayerDuringZoom)
        {
            PlayerController player = stamina.GetComponent<PlayerController>();
            if (player != null) player.LockMovement(zoomInTime + slowFillTime + holdTime + zoomOutTime);
        }

        // Foto de la pantalla (con el frame ya dibujado) y copia borrosa
        yield return new WaitForEndOfFrame();
        Texture2D shot = ScreenCapture.CaptureScreenshotAsTexture();
        centerTexture = ScreenBlur.Make(shot, centerBlur);
        Destroy(shot);

        // Canvas propio por encima del HUD, en píxeles de pantalla
        centerOverlay = new GameObject("Anillo primer pinguino (auto)");
        Canvas overlay = centerOverlay.AddComponent<Canvas>();
        overlay.renderMode = RenderMode.ScreenSpaceOverlay;
        overlay.sortingOrder = 20;

        RawImage back = new GameObject("Borroso", typeof(RectTransform)).AddComponent<RawImage>();
        back.transform.SetParent(centerOverlay.transform, false);
        back.rectTransform.anchorMin = Vector2.zero;
        back.rectTransform.anchorMax = Vector2.one;
        back.rectTransform.offsetMin = back.rectTransform.offsetMax = Vector2.zero;
        back.texture = centerTexture;
        back.raycastTarget = false;

        // Anillo entero oscuro detrás: se ve cuánto falta por llenar
        Image track = new GameObject("Vacio", typeof(RectTransform)).AddComponent<Image>();
        track.transform.SetParent(centerOverlay.transform, false);
        track.sprite = fillImage.sprite;
        track.raycastTarget = false;

        Image ring = new GameObject("Verde", typeof(RectTransform)).AddComponent<Image>();
        ring.transform.SetParent(centerOverlay.transform, false);
        ring.sprite = fillImage.sprite;
        ring.type = Image.Type.Filled;
        ring.fillMethod = fillImage.fillMethod;
        ring.fillOrigin = fillImage.fillOrigin;
        ring.fillClockwise = fillImage.fillClockwise;
        ring.raycastTarget = false;

        // Sale del anillo del HUD: su posición y su tamaño en píxeles
        Canvas hud = fillImage.canvas.rootCanvas;
        Camera hudCamera = hud.renderMode == RenderMode.ScreenSpaceOverlay ? null : hud.worldCamera;
        Vector3[] corners = new Vector3[4];
        fillImage.rectTransform.GetWorldCorners(corners);
        Vector2 min = RectTransformUtility.WorldToScreenPoint(hudCamera, corners[0]);
        Vector2 max = RectTransformUtility.WorldToScreenPoint(hudCamera, corners[2]);
        Vector2 fromPos = (min + max) * 0.5f, fromSize = max - min;
        Vector2 toPos = new Vector2(Screen.width * centerRingPoint.x, Screen.height * centerRingPoint.y);
        Vector2 toSize = fromSize * (Screen.height * centerRingSize / Mathf.Max(1f, fromSize.y));

        float fillStart = zoomInTime, outStart = zoomInTime + slowFillTime + holdTime, end = outStart + zoomOutTime;
        bool filling = false;
        for (float t = 0f; t < end; t += Time.unscaledDeltaTime)
        {
            // Si se abre la pausa o la mochila, se quita enseguida
            if (Time.timeScale == 0f) break;

            if (!filling && t >= fillStart)
            {
                // El relleno sube despacio hasta su valor nuevo
                filling = true;
                OnRingGrow?.Invoke();
                fillAnimation.speedOverride = Mathf.Max(0.0001f, Mathf.Abs(Fraction() - fillAnimation.Shown) / slowFillTime);
            }

            float k = t < outStart ? Mathf.Clamp01(t / zoomInTime) : 1f - Mathf.Clamp01((t - outStart) / zoomOutTime);
            k = Mathf.SmoothStep(0f, 1f, k);
            ring.rectTransform.position = Vector2.Lerp(fromPos, toPos, k);
            // Al terminar de llenarse, un latido
            float beat = Mathf.Clamp01((t - fillStart - slowFillTime) / 0.35f);
            ring.rectTransform.sizeDelta = Vector2.Lerp(fromSize, toSize, k) * (1f + 0.08f * Mathf.Sin(beat * Mathf.PI));
            track.rectTransform.position = ring.rectTransform.position;
            track.rectTransform.sizeDelta = ring.rectTransform.sizeDelta;
            track.color = new Color(TrackColor.r, TrackColor.g, TrackColor.b, TrackColor.a * k);
            ring.fillAmount = fillImage.fillAmount;
            ring.color = fillImage.color;
            float light = 1f - centerDarken * k;
            back.color = new Color(light, light, light, k);
            yield return null;
        }

        RemoveCenterRing();
        fillAnimation.speedOverride = -1f;
        zoomRoutine = null;
    }

    private void RemoveCenterRing()
    {
        if (centerOverlay != null) Destroy(centerOverlay);
        centerOverlay = null;
        if (centerTexture != null)
        {
            centerTexture.Release();
            Destroy(centerTexture);
            centerTexture = null;
        }
    }

    // Demás rescates: el HUD crece un poco desde su esquina mientras sube el anillo
    private IEnumerator SmallZoom()
    {
        RectTransform root = zoomRoot != null ? zoomRoot : transform.parent as RectTransform;
        if (root == null) { zoomRoutine = null; yield break; }

        zoomingRoot = root;
        zoomBasePosition = root.position;
        zoomBaseScale = root.localScale;

        // 1. Crece con el relleno quieto (aún enseña lo que había antes del rescate)
        fillAnimation.speedOverride = 0f;
        yield return MoveRoot(root, zoomBasePosition, zoomBasePosition, 1f, smallZoomScale, smallZoomInTime);

        // 2. El relleno sube hasta su valor nuevo
        OnRingGrow?.Invoke();
        fillAnimation.speedOverride = Mathf.Max(0.0001f, Mathf.Abs(Fraction() - fillAnimation.Shown) / smallFillTime);
        yield return new WaitForSecondsRealtime(smallFillTime + smallHoldTime);
        fillAnimation.speedOverride = -1f;

        // 3. Vuelve a su tamaño
        yield return MoveRoot(root, zoomBasePosition, zoomBasePosition, smallZoomScale, 1f, smallZoomOutTime);

        zoomingRoot = null;
        zoomRoutine = null;
    }
    // Mueve y escala con suavidad (tiempo real: también con la mochila abierta)
    private IEnumerator MoveRoot(RectTransform root, Vector3 from, Vector3 to, float scaleFrom, float scaleTo, float duration)
    {
        for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
        {
            float s = Mathf.SmoothStep(0f, 1f, t / duration);
            root.position = Vector3.Lerp(from, to, s);
            root.localScale = zoomBaseScale * Mathf.Lerp(scaleFrom, scaleTo, s);
            yield return null;
        }
        root.position = to;
        root.localScale = zoomBaseScale * scaleTo;
    }

    // Si se corta a medias (barra desactivada), el HUD vuelve a su sitio
    private void StopZoom()
    {
        if (zoomRoutine != null) StopCoroutine(zoomRoutine);
        zoomRoutine = null;
        RemoveCenterRing();
        fillAnimation.speedOverride = -1f;
        if (zoomingRoot != null)
        {
            zoomingRoot.position = zoomBasePosition;
            zoomingRoot.localScale = zoomBaseScale;
            zoomingRoot = null;
        }
    }
}
