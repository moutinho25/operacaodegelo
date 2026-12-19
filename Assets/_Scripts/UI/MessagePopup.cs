using UnityEngine;

// Mensaje suelto del Cientista Maluco, con el texto escrito en un evento del Inspector (p. ej. Checkpoint > On First Visit).
// Los diálogos de los checkpoints van aparte: ScientistDialog y Resources/Dialogos.
public class MessagePopup : MonoBehaviour
{
    private void Awake()
    {
        // El texto suelto del HUD que se usaba antes ya no hace falta
        TMPro.TMP_Text label = GetComponent<TMPro.TMP_Text>();
        if (label != null) label.enabled = false;
    }

    public void Show(string message) => ScientistDialog.Say(message);
}