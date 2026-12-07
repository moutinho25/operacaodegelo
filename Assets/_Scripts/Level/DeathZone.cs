using UnityEngine;

// Zona de muerte (sección 10: caída mortal). Si el jugador la toca, muere y reaparece en el último checkpoint.
// Útil debajo del nivel (para no caer al vacío para siempre), en abismos o en pinchos.
// Necesita un Collider2D marcado como "Is Trigger".
[RequireComponent(typeof(Collider2D))]
public class DeathZone : MonoBehaviour
{
    // Al añadir el componente en el editor, marca el collider como trigger
    private void Reset()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        PlayerRespawn player = other.GetComponentInParent<PlayerRespawn>();
        if (player != null)
            player.Die();
    }
}
