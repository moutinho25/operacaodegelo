using UnityEngine;
using UnityEngine.UI;

// Animación del relleno de una barra hecha con una imagen de tipo "Filled" (barra horizontal o anillo):
//  - el relleno no salta: se mueve suave hasta el valor real,
//  - un "rastro" (otra imagen igual, detrás) enseña lo que se acaba de perder y baja un momento después,
//  - un brillo que sube y baja para que la barra parezca viva (irregular como una llama, o una onda suave).
// Usa tiempo sin escalar, así que sigue animando con la mochila abierta (juego en pausa).
// Solo es visual: no cambia ningún valor del juego.
[System.Serializable]
public class FillAnimation
{
    [Tooltip("Imagen del rastro: mismo sprite, tipo Filled, colocada DETRÁS del relleno. Opcional.")]
    public Image trailImage;

    [Header("Movimiento")]
    [Tooltip("Rapidez con la que el relleno alcanza el valor real (barras enteras por segundo). 0 = instantáneo.")]
    [Min(0f)] public float fillSpeed = 1.5f;
    [Tooltip("Segundos que el rastro espera antes de bajar.")]
    [Min(0f)] public float trailDelay = 0.45f;
    [Tooltip("Rapidez con la que baja el rastro (barras enteras por segundo).")]
    [Min(0f)] public float trailSpeed = 0.7f;

    [Header("Brillo")]
    [Tooltip("Cuánto se oscurece el relleno en la parte baja del brillo (0 = sin brillo).")]
    [Range(0f, 0.6f)] public float shimmerAmount = 0.12f;
    [Tooltip("Velocidad del brillo.")]
    [Min(0f)] public float shimmerSpeed = 1.2f;
    [Tooltip("Marcado: brillo irregular, como una llama. Sin marcar: onda suave, como una respiración.")]
    public bool flicker;

    public float Shown { get; private set; }
    public float Trail { get; private set; }

    private bool initialized;
    private float trailWait;

    // Llamar cada frame con el valor real (0..1) y el color que toca (aviso, agotado...)
    public void Apply(Image fill, float target, Color color)
    {
        float dt = Time.unscaledDeltaTime;
        target = Mathf.Clamp01(target);

        if (!initialized)
        {
            Shown = Trail = target;
            initialized = true;
        }

        Shown = fillSpeed > 0f ? Mathf.MoveTowards(Shown, target, fillSpeed * dt) : target;

        // El rastro sube a la vez que el valor; al bajar, espera un poco y luego lo alcanza
        if (Trail <= target + 0.001f)
        {
            Trail = target;
            trailWait = trailDelay;
        }
        else if (trailWait > 0f)
        {
            trailWait -= dt;
        }
        else
        {
            Trail = Mathf.MoveTowards(Trail, target, trailSpeed * dt);
        }

        fill.fillAmount = Shown;
        if (trailImage != null)
            trailImage.fillAmount = Mathf.Max(Trail, Shown);

        // Brillo: multiplica el color entre (1 - shimmerAmount) y 1
        float wave01 = flicker
            ? Mathf.PerlinNoise(Time.unscaledTime * shimmerSpeed * 3f, 0.37f)
            : (Mathf.Sin(Time.unscaledTime * shimmerSpeed * 2f * Mathf.PI) + 1f) * 0.5f;
        float k = 1f - shimmerAmount * (1f - wave01);
        fill.color = new Color(color.r * k, color.g * k, color.b * k, color.a);
    }

    // Para empezar de nuevo sin animación (p. ej. al reaparecer)
    public void Snap(float value)
    {
        Shown = Trail = Mathf.Clamp01(value);
        initialized = true;
    }
}
