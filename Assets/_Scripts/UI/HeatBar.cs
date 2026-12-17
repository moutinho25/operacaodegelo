using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Barra de calor. Solo lee los datos de HeatStamina. Desde el 17/12 SUBE: vacía = fresco, llena = cocido.
// Por dentro HeatStamina sigue igual (el aguante baja de 100 % a 0); aquí solo se enseña al revés.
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
    [Tooltip("Color cuando está a punto de llenarse (parpadea).")]
    public Color dangerColor = new Color(1f, 0.35f, 0.3f);
    [Tooltip("Marcado: la barra sube con el calor. Desmarcado: baja, como antes.")]
    public bool fillsUp = true;

    [Header("Aviso de peligro")]
    [Tooltip("Cuando falta esta parte o menos para cocerse (0.25 = 25 %), la barra avisa.")]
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
        filledMode = FillAnimation.PrepareFill(this, ref fillImage, out fillRect);
    }

    private void LateUpdate()
    {
        if (heat == null || fillImage == null) return;

        float t = Mathf.Clamp01(heat.Normalized);
        Color color = t <= lowThreshold ? FillAnimation.Blink(dangerColor, blinkSpeed, blinkMinAlpha) : normalColor;
        if (fillsUp) t = 1f - t;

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
