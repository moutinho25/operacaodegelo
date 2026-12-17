using UnityEngine;

// Salida del nivel (13/12, a petición del usuario): el Nivel 1 termina al EMPEZAR a bajar por el pozo. Al tocar este
// trigger bajando, el jugador pierde el control y el pingüino se pega a la pared y se desliza solo; enseguida la cámara
// baja muy rápido con mucho desenfoque, se funde a negro y se carga la escena siguiente. Allí el pingüino aparece
// deslizándose por la pared al final del recorrido, la cámara llega desde arriba y, al tocar suelo (la repisa del
// checkpoint), recupera el control. La mochila y los rasgos desbloqueados pasan al nivel siguiente (LevelTransition).
// Necesita un Collider2D con "Is Trigger".
[RequireComponent(typeof(Collider2D))]
public class LevelExit : MonoBehaviour
{
    [Tooltip("Nombre de la escena siguiente (tiene que estar en Build Settings).")]
    public string nextScene = "Nivel2";

    [Header("Deslizamiento automático")]
    [Tooltip("Pared por la que se desliza: -1 = la de la izquierda, 1 = la de la derecha (la columna).")]
    public int slideSide = 1;
    [Tooltip("Lado de la pared al aparecer en el nivel siguiente.")]
    public int nextSlideSide = 1;
    [Tooltip("Velocidad del deslizamiento automático (unidades por segundo).")]
    [Min(0.5f)] public float slideSpeed = 4f;
    [Tooltip("Segundos deslizando (con la cámara siguiéndolo) antes de que la cámara baje sola.")]
    [Min(0f)] public float slideBeforeDrop = 0.5f;

    [Header("Bajada de cámara (salida)")]
    [Tooltip("Segundos de bajada antes del corte.")]
    [Min(0.1f)] public float dropTime = 0.7f;
    [Tooltip("Velocidad máxima de la bajada (unidades por segundo).")]
    [Min(1f)] public float dropSpeed = 45f;

    [Header("Bajada de cámara (llegada al nivel siguiente)")]
    [Tooltip("Segundos que tarda la cámara en llegar al jugador.")]
    [Min(0.1f)] public float arriveTime = 0.8f;
    [Tooltip("Desde cuántas unidades por encima del jugador empieza a bajar.")]
    [Min(0f)] public float arriveDistance = 25f;

    [Header("Desenfoque y negro")]
    [Tooltip("Copias de la imagen para el desenfoque vertical (más = más suave).")]
    [Range(2, 16)] public int blurSamples = 10;
    [Tooltip("Largo del desenfoque, en parte de la altura de la pantalla (0.15 = 15 %).")]
    [Range(0f, 0.5f)] public float blurLength = 0.15f;
    [Tooltip("Parte final de la salida (y primera de la llegada) en la que se funde a negro.")]
    [Range(0.05f, 1f)] public float blackFraction = 0.35f;

    [Header("Pantalla de profundidad (entre los dos niveles)")]
    public string depthTitle = "NÍVEL 2";
    [Tooltip("Metros de los que sale y a los que llega (en positivo). Iguales = sin pantalla.")]
    public float depthFrom = 350f;
    public float depthTo = 600f;

    [Header("Final de la demo")]
    [Tooltip("Marcado: en vez de cargar otro nivel, sale \"FIM DA DEMO\" y se vuelve al menú (DemoEndScreen).")]
    public bool endOfDemo = false;

    [Tooltip("Escribe en la Consola cuándo entra el jugador en la zona y por qué no salta (para ajustar).")]
    public bool debugLog = false;

    private Collider2D zone;
    private PlayerController player;
    private Collider2D playerCollider;
    private Rigidbody2D playerBody;
    private PlayerRespawn playerRespawn;
    private bool wasInside;

    private void Reset()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    private void Awake()
    {
        zone = GetComponent<Collider2D>();
        zone.isTrigger = true;
    }

    private void Start()
    {
        player = FindAnyObjectByType<PlayerController>();
        if (player == null) { Debug.LogWarning("LevelExit: no hay jugador en la escena.", this); return; }
        playerCollider = player.GetComponent<Collider2D>();
        playerBody = player.GetComponent<Rigidbody2D>();
        playerRespawn = player.GetComponent<PlayerRespawn>();
    }

    // Se comprueba a mano (rectángulos que se tocan) y no con OnTrigger: así funciona aunque el jugador esté
    // colgado (Kinematic) o en capas que no chocan, y en el pozo estrecho no importa si "toca suelo" en las paredes.
    private void FixedUpdate()
    {
        if (player == null || playerCollider == null || LevelTransition.Busy) return;

        // Solo X e Y: si la zona está a otra Z que el jugador, Bounds.Intersects diría siempre que no
        Bounds z = zone.bounds, p = playerCollider.bounds;
        bool inside = z.min.x <= p.max.x && z.max.x >= p.min.x && z.min.y <= p.max.y && z.max.y >= p.min.y;
        if (debugLog && inside != wasInside)
            Debug.Log($"LevelExit: jugador {(inside ? "dentro" : "fuera")} (estado {player.CurrentState}).", this);
        wasInside = inside;
        if (!inside) return;

        if (!player.enabled || (playerRespawn != null && playerRespawn.IsDead)) return;

        // Que esté bajando: cayendo o deslizando por la pared (no al pasar andando por encima ni colgado del borde)
        PlayerState state = player.CurrentState;
        bool goingDown = state == PlayerState.Fall || state == PlayerState.WallSlide
                         || (playerBody != null && playerBody.linearVelocity.y < -0.1f && state != PlayerState.LedgeHang);
        if (!goingDown) return;

        if (debugLog) Debug.Log("LevelExit: empieza la transición al " + nextScene + ".", this);
        LevelTransition.Go(this, player);
    }

    // En la vista Scene: la zona de salida en naranja
    private void OnDrawGizmos()
    {
        Collider2D c = GetComponent<Collider2D>();
        if (c == null) return;
        Gizmos.color = new Color(1f, 0.5f, 0f, 0.8f);
        Gizmos.DrawWireCube(c.bounds.center, c.bounds.size);
    }
}
