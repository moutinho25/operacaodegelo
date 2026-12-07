using TMPro;
using UnityEngine;

// Aviso temporal en pantalla. De momento muestra el informe del Cientista Louco
// (Checkpoint > On First Visit > MessagePopup.Show, con el texto escrito en el Inspector).
// En el paso 7 lo sustituirán las cajas de diálogo.
[RequireComponent(typeof(TMP_Text))]
public class MessagePopup : MonoBehaviour
{
    [Tooltip("Segundos que se ve el mensaje. Cuenta en tiempo real (también con la mochila abierta).")]
    [Min(0.5f)] public float duration = 5f;

    private TMP_Text label;
    private float hideTime;

    private void Awake()
    {
        label = GetComponent<TMP_Text>();
        label.enabled = false;
    }

    public void Show(string message)
    {
        label.text = message;
        label.enabled = true;
        hideTime = Time.unscaledTime + duration;
    }

    private void Update()
    {
        if (label.enabled && Time.unscaledTime >= hideTime)
            label.enabled = false;
    }
}
