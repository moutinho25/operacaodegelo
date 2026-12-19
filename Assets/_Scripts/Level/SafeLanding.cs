using UnityEngine;

// Cubo de aterrizaje seguro (14/12, a petición del usuario): si el jugador cae ENCIMA, no muere por la caída
// aunque venga de muy alto (como un montón de nieve blanda). Tampoco tiembla la cámara.
// Necesita un Collider2D (no trigger) y estar en una capa de "Solid Layers" del PlayerController (p. ej. Escenario).
[RequireComponent(typeof(Collider2D))]
public class SafeLanding : MonoBehaviour
{
    private Collider2D col;

    private void Awake() => col = GetComponent<Collider2D>();

    // Al tocarlo por arriba se borra la altura de caída acumulada, antes de que PlayerRespawn compruebe el aterrizaje
    private void OnCollisionEnter2D(Collision2D collision) => Cushion(collision);
    private void OnCollisionStay2D(Collision2D collision) => Cushion(collision);

    private void Cushion(Collision2D collision)
    {
        PlayerRespawn respawn = collision.collider.GetComponentInParent<PlayerRespawn>();
        if (respawn == null || respawn.IsDead) return;
        if (collision.collider.bounds.min.y < col.bounds.max.y - 0.1f) return;   // solo por arriba
        respawn.ResetFall();
    }
}
