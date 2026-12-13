using UnityEngine;

// Zona de caída segura (13/12, a petición del usuario: el nivel baja y en algunos huecos la caída no debe matar).
// Mientras el jugador está dentro de este trigger, la caída se cuenta desde su posición actual
// (PlayerRespawn.ResetFall): caer por aquí no mata, aunque la altura sea mayor que "Fatal Fall Height".
// La caída vuelve a contar al salir por abajo; para que no mate, la zona tiene que llegar casi hasta el suelo donde aterriza.
// Necesita un Collider2D con "Is Trigger". Fuera de estas zonas, la caída mortal sigue igual.
[RequireComponent(typeof(Collider2D))]
public class SafeFallZone : MonoBehaviour
{
    private void Reset()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        PlayerRespawn respawn = other.GetComponentInParent<PlayerRespawn>();
        if (respawn != null && !respawn.IsDead) respawn.ResetFall();
    }

    private void OnDrawGizmos()
    {
        var box = GetComponent<BoxCollider2D>();
        if (box == null) return;
        Gizmos.color = new Color(0.2f, 1f, 0.4f, 0.25f);
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawCube(box.offset, box.size);
    }
}
