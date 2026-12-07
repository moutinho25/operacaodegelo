using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Barra de estamina física (greybox): rectángulo de relleno sobre un fondo.
// Solo lee los datos de PhysicalStamina; no cambia nada del juego.
// Aviso de contagio (sección 6): morado y parpadeando mientras Contagion.ShowWarning.
public class StaminaBar : MonoBehaviour
{
    [Header("Referencias")]
    [Tooltip("Estamina física del jugador.")]
    public PhysicalStamina stamina;
    [Tooltip("Imagen de relleno (hija del fondo). El script ajusta su ancho.")]
    public Image fillImage;
    [Tooltip("Texto de la barra (opcional).")]
    public TMP_Text label;
    [Tooltip("Contagio del jugador (opcional). Mientras haya infiltrados desenmascarados drenando, la barra se pone morada y parpadea.")]
    public Contagion contagion;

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

    public void SetInfectionWarning(bool active)
    {
        infectionWarning = active;
    }

    private void Awake()
    {
        // El relleno debe ser HIJO del fondo; si no, se estiraría por toda la pantalla
        if (fillImage != null && fillImage.transform.parent != transform)
        {
            Debug.LogError($"StaminaBar: 'Fill Image' debe ser una imagen HIJA de '{name}' (el Relleno), no el fondo ni otra barra.", this);
            fillImage = null;
        }

        if (fillImage != null)
        {
            // El relleno se ancla a la izquierda del fondo y su ancho se controla con anchorMax.x
            fillRect = fillImage.rectTransform;
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;
        }
    }

    private void LateUpdate()
    {
        if (stamina == null || fillRect == null) return;

        fillRect.anchorMax = new Vector2(Mathf.Clamp01(stamina.Normalized), 1f);
        fillImage.color = GetFillColor();
        UpdateLabel();
    }

    private Color GetFillColor()
    {
        if (infectionWarning || (contagion != null && contagion.ShowWarning))
        {
            // unscaledTime: sigue parpadeando aunque el juego esté en pausa (mochila abierta)
            float wave = (Mathf.Sin(Time.unscaledTime * blinkSpeed * 2f * Mathf.PI) + 1f) * 0.5f;
            Color c = infectionColor;
            c.a = Mathf.Lerp(blinkMinAlpha, 1f, wave);
            return c;
        }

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
}
