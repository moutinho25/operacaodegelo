using UnityEngine;

// Pinchos. Por defecto matan al tocarlos (decidido el 11/12).
// Con "Kills" desmarcado solo restan estamina física: una cantidad al tocarlos, que se repite mientras el jugador siga encima.
// Necesita un Collider2D marcado como "Is Trigger".
[RequireComponent(typeof(Collider2D))]
public class SpikeHazard : MonoBehaviour
{
    [Tooltip("Marcado: tocar los pinchos mata. Desmarcado: solo restan estamina.")]
    public bool kills = true;

    [Header("Solo si no matan")]
    [Tooltip("Estamina que quita cada pinchazo.")]
    [Min(0f)] public float staminaDamage = 25f;
    [Tooltip("Segundos entre pinchazos mientras el jugador sigue tocando los pinchos.")]
    [Min(0.05f)] public float damageInterval = 0.5f;

    private PhysicalStamina target;
    private float timer;

    // Al añadir el componente en el editor, marca el collider como trigger
    private void Reset()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        PlayerRespawn respawn = other.GetComponentInParent<PlayerRespawn>();
        if (kills)
        {
            if (respawn != null) respawn.Die(DeathCause.Spikes);
            return;
        }

        PhysicalStamina stamina = other.GetComponentInParent<PhysicalStamina>();
        if (stamina == null) return;
        target = stamina;

        // Caer sobre pinchos que no matan no cuenta como caída mortal
        if (respawn != null) respawn.ResetFall();

        // Si sale y vuelve a entrar enseguida, no se cobra dos veces seguidas
        if (timer <= 0f) Hit();
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (target != null && other.GetComponentInParent<PhysicalStamina>() == target)
            target = null;
    }

    private void Update()
    {
        if (timer > 0f) timer -= Time.deltaTime;
        else if (target != null) Hit();
    }

    private void Hit()
    {
        target.Drain(staminaDamage);
        timer = damageInterval;
    }
}
