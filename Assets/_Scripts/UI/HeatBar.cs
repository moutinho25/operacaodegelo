using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Barra de estamina de calor. Solo lee los datos de HeatStamina. Cuando queda poco calor, cambia de color y parpadea.
// Dos formas de uso:
//  - Greybox: relleno rectangular cuyo ancho se ajusta.
//  - Arte (HUD): relleno con Image Type = Filled; se anima con FillAnimation (suave, rastro, brillo de llama).
public class HeatBar : MonoBehaviour
{
    [Header("Referencias")]
    [Tooltip("Estamina de calor del jugador.")]
    public HeatStamina heat;
    [Tooltip("Imagen de relleno (hija de esta barra). Si su Image Type es Filled, se usa fillAmount y la animación; si no, se ajusta su ancho.")]
    public Image fillImage;
    [Tooltip("Animación del relleno (solo con Image Type = Filled).")]
    public FillAnimation fillAnimation = new FillAnimation { flicker = true };
    [Tooltip("Texto de la barra (opcional).")]
    public TMP_Text label;

    [Header("Texto (pt-PT)")]
    public string labelText = "Calor";

    [Header("Colores")]
    public Color normalColor = new Color(1f, 0.55f, 0.1f);
    [Tooltip("Color cuando queda poco calor.")]
    public Color lowColor = new Color(0.4f, 0.75f, 1f);

    [Header("Aviso de frío")]
    [Tooltip("Por debajo de esta fracción (0.25 = 25 %) la barra avisa.")]
    [Range(0f, 1f)] public float lowThreshold = 0.25f;
    [Tooltip("Parpadeos por segundo durante el aviso.")]
    [Min(0f)] public float blinkSpeed = 2f;
    [Tooltip("Transparencia mínima durante el parpadeo.")]
    [Range(0f, 1f)] public float blinkMinAlpha = 0.3f;

    private RectTransform fillRect;
    private int shownPercent = -1;
    private bool filledMode;

    private void Awake()
    {
        // El relleno debe ser HIJO del fondo; si no, se estiraría por toda la pantalla
        if (fillImage != null && fillImage.transform.parent != transform)
        {
            Debug.LogError($"HeatBar: 'Fill Image' debe ser una imagen HIJA de '{name}' (el Relleno), no el fondo ni otra barra.", this);
            fillImage = null;
        }

        filledMode = fillImage != null && fillImage.type == Image.Type.Filled;
        if (fillImage != null && !filledMode)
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
        if (heat == null || fillImage == null) return;

        float t = Mathf.Clamp01(heat.Normalized);
        Color color = t <= lowThreshold ? GetBlinkColor() : normalColor;

        if (filledMode)
        {
            fillAnimation.Apply(fillImage, t, color);
        }
        else
        {
            fillRect.anchorMax = new Vector2(t, 1f);
            fillImage.color = color;
        }
        UpdateLabel(t);
    }

    private Color GetBlinkColor()
    {
        float wave = (Mathf.Sin(Time.unscaledTime * blinkSpeed * 2f * Mathf.PI) + 1f) * 0.5f;
        Color c = lowColor;
        c.a = Mathf.Lerp(blinkMinAlpha, 1f, wave);
        return c;
    }

    // Solo reescribe el texto cuando cambia el porcentaje
    private void UpdateLabel(float t)
    {
        if (label == null) return;

        int percent = Mathf.CeilToInt(t * 100f);
        if (percent == shownPercent) return;

        shownPercent = percent;
        label.text = $"{labelText} {percent}%";
    }
}
