using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Barra de estamina física ("Resistência"). Solo lee los datos de PhysicalStamina; no cambia nada del juego.
// Se mide contra la estamina con TODOS los pingüinos (AllyProgression.MaxPossibleStamina): sin pingüinos se ve
// a un cuarto (fillWithoutAllies), cada pingüino rescatado la sube un poco y con los 14 está llena del todo.
// La primera vez que se rescata un pingüino, el HUD hace zoom sobre el anillo y enseña despacio cómo sube;
// en los demás rescates solo crece un poco en su sitio.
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

    [Header("Zoom al rescatar el primer pingüino")]
    public bool zoomOnFirstRescue = true;
    [Tooltip("Lo que se agranda. Vacío = el HUD entero (el padre de esta barra).")]
    public RectTransform zoomRoot;
    [Tooltip("Cuánto se agranda.")]
    [Min(1f)] public float zoomScale = 2.5f;
    [Tooltip("Dónde queda el anillo durante el zoom, en fracción de la pantalla (0,5 / 0,5 = el centro).")]
    public Vector2 zoomScreenPoint = new Vector2(0.5f, 0.55f);
    [Tooltip("Segundos que tarda en acercarse.")]
    [Min(0.01f)] public float zoomInTime = 0.4f;
    [Tooltip("Segundos que tarda el relleno en subir mientras se ve de cerca.")]
    [Min(0.1f)] public float slowFillTime = 1.5f;
    [Tooltip("Segundos que se queda de cerca después de subir.")]
    [Min(0f)] public float holdTime = 0.5f;
    [Tooltip("Segundos que tarda en volver a su sitio.")]
    [Min(0.01f)] public float zoomOutTime = 0.4f;
    [Tooltip("El jugador no se puede mover mientras dura el zoom.")]
    public bool lockPlayerDuringZoom = true;

    [Header("Zoom pequeño en los demás rescates")]
    [Tooltip("Del segundo pingüino en adelante, el HUD crece un poco en su sitio mientras sube el anillo (sin parar al jugador).")]
    public bool smallZoomOnRescue = true;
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
    private bool zoomDone;                // el zoom solo se hace la primera vez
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

    // ---------- Zoom al rescatar el primer pingüino ----------

    private void HandlePenguinAdded(PenguinData penguin)
    {
        if (!filledMode || !isActiveAndEnabled || zoomRoutine != null) return;

        if (!zoomDone)
        {
            if (!zoomOnFirstRescue) return;
            zoomDone = true;
            zoomRoutine = StartCoroutine(RescueZoom(zoomScale, true, zoomInTime, slowFillTime, holdTime, zoomOutTime, lockPlayerDuringZoom));
        }
        else if (smallZoomOnRescue)
        {
            zoomRoutine = StartCoroutine(RescueZoom(smallZoomScale, false, smallZoomInTime, smallFillTime, smallHoldTime, smallZoomOutTime, false));
        }
    }

    // toCenter: el anillo se lleva a zoomScreenPoint (primer rescate); si no, el HUD crece desde su esquina
    private IEnumerator RescueZoom(float scale, bool toCenter, float inTime, float fillTime, float hold, float outTime, bool lockPlayer)
    {
        RectTransform root = zoomRoot != null ? zoomRoot : transform.parent as RectTransform;
        Canvas canvas = root != null ? root.GetComponentInParent<Canvas>() : null;
        if (canvas == null) { zoomRoutine = null; yield break; }

        zoomingRoot = root;
        zoomBasePosition = root.position;
        zoomBaseScale = root.localScale;

        // Al agrandar el HUD desde su pivote, el centro del anillo (c) va a parar a base + (c − base) × zoom.
        // Se mueve el HUD para que ese punto caiga donde toca (el centro de la pantalla, o donde ya estaba).
        RectTransform ring = (RectTransform)transform;
        Vector3 ringCenter = ring.TransformPoint(ring.rect.center);
        Vector3 target = ringCenter;
        if (toCenter)
        {
            RectTransform canvasRect = (RectTransform)canvas.rootCanvas.transform;
            Rect cr = canvasRect.rect;
            target = canvasRect.TransformPoint(new Vector2(cr.xMin + cr.width * zoomScreenPoint.x, cr.yMin + cr.height * zoomScreenPoint.y));
        }
        // Zoom pequeño: crece desde su pivote (la esquina de arriba a la izquierda del HUD), así no se sale de la pantalla
        Vector3 zoomPosition = toCenter ? target - (ringCenter - zoomBasePosition) * scale : zoomBasePosition;

        if (lockPlayer)
        {
            PlayerController player = stamina.GetComponent<PlayerController>();
            if (player != null) player.LockMovement(inTime + fillTime + hold + outTime);
        }

        // 1. Se acerca con el relleno quieto (aún enseña lo que había antes del rescate)
        fillAnimation.speedOverride = 0f;
        yield return MoveRoot(root, zoomBasePosition, zoomPosition, 1f, scale, inTime);

        // 2. El relleno sube despacio hasta su valor nuevo
        float delta = Mathf.Abs(Fraction() - fillAnimation.Shown);
        fillAnimation.speedOverride = Mathf.Max(0.0001f, delta / fillTime);
        yield return new WaitForSecondsRealtime(fillTime + hold);
        fillAnimation.speedOverride = -1f;

        // 3. Vuelve a su sitio
        yield return MoveRoot(root, zoomPosition, zoomBasePosition, scale, 1f, outTime);

        root.position = zoomBasePosition;
        root.localScale = zoomBaseScale;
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
        fillAnimation.speedOverride = -1f;
        if (zoomingRoot != null)
        {
            zoomingRoot.position = zoomBasePosition;
            zoomingRoot.localScale = zoomBaseScale;
            zoomingRoot = null;
        }
    }
}
