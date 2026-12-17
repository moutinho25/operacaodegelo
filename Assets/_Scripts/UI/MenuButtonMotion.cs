using UnityEngine;
using UnityEngine.UI;

// Movimiento de los botones de piedra: aparecen uno detrás de otro y crecen un poco al estar marcados.
public class MenuButtonMotion : MonoBehaviour
{
    [Min(1f)] public float selectedScale = 1.05f;
    [Min(0.02f)] public float enterTime = 0.22f;
    [Tooltip("Segundos que espera antes de aparecer (cada botón un poco más que el anterior).")]
    [Min(0f)] public float delay;

    private Image image;
    private Button button;
    private float clock, marked;

    private void Awake()
    {
        image = GetComponent<Image>();
        button = GetComponent<Button>();
    }

    private void OnEnable()
    {
        clock = marked = 0f;
        transform.localScale = Vector3.zero;
    }

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;
        clock += dt;
        // Marcado = el botón enseña su dibujo "Encima", sea por el ratón o por el mando
        Sprite over = button.spriteState.highlightedSprite;
        bool on = over != null && image.overrideSprite == over;
        marked = Mathf.MoveTowards(marked, on ? 1f : 0f, dt / 0.1f);
        float enter = Mathf.SmoothStep(0f, 1f, (clock - delay) / enterTime);
        transform.localScale = Vector3.one * (enter * Mathf.Lerp(1f, selectedScale, marked));
    }
}
