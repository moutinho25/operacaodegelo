using UnityEngine;
using UnityEngine.InputSystem;

// Cámara que sigue al jugador mostrando más espacio por debajo que por encima,
// para anticipar la caída (sección 4: aprox. 70 % abajo y 30 % arriba).
// Manteniendo S (o flecha abajo) la cámara baja y se aleja un poco para ver las plataformas de abajo,
// sin perder nunca de vista al jugador. Mientras tanto el jugador no se puede mover.
[RequireComponent(typeof(Camera))]
public class CameraFollow : MonoBehaviour
{
    [Tooltip("Objeto a seguir (el jugador).")]
    public Transform target;

    [Tooltip("Zoom: mitad de la altura que se ve, en unidades (el pingüino mide 1). Más bajo = más cerca. " +
             "Sustituye al Size del componente Camera, que se sobrescribe con este valor.")]
    [Min(1f)] public float cameraSize = 3f;

    [Tooltip("Parte de la pantalla que queda por debajo del jugador (0.7 = 70 % abajo, 30 % arriba).")]
    [Range(0.5f, 0.95f)] public float viewBelowFraction = 0.7f;

    [Tooltip("Seguir también al jugador en horizontal.")]
    public bool followX = true;

    [Tooltip("Suavizado horizontal (segundos). 0 = sin suavizado.")]
    [Min(0f)] public float smoothTimeX = 0.15f;
    [Tooltip("Suavizado vertical (segundos). Valores bajos para no perder al jugador al caer rápido.")]
    [Min(0f)] public float smoothTimeY = 0.1f;

    [Header("Mirar abajo (tecla S)")]
    [Tooltip("Cuántas unidades baja la cámara como máximo. Nunca baja tanto como para que el jugador salga de la pantalla.")]
    [Min(0f)] public float lookDownDistance = 4f;
    [Tooltip("Cuánto se aleja la cámara al mirar abajo (se suma al Camera Size). 0 = no se aleja.")]
    [Min(0f)] public float lookDownExtraZoom = 0.5f;
    [Tooltip("Espacio mínimo (unidades) entre la cabeza del jugador y el borde de arriba de la pantalla.")]
    [Min(0f)] public float topMargin = 0.3f;
    [Tooltip("Velocidad a la que baja y vuelve la cámara (unidades por segundo).")]
    [Min(0.1f)] public float lookDownSpeed = 8f;
    [Tooltip("Segundos que hay que mantener la tecla antes de que la cámara empiece a bajar (evita movimientos sin querer).")]
    [Min(0f)] public float lookDownDelay = 0.15f;
    [Tooltip("Si está marcado, solo se puede mirar abajo con el jugador quieto en el suelo. " +
             "Además, la tecla tiene que pulsarse ya en el suelo: si venía pulsada desde el aire o la pared, no cuenta.")]
    public bool onlyWhenGrounded = true;
    [Tooltip("Mando: cuánto hay que bajar el stick (0-1) para mirar abajo. Alto = hay que bajarlo casi del todo, " +
             "así no se activa sin querer al mover el stick en diagonal.")]
    [Range(0.3f, 1f)] public float stickThreshold = 0.8f;
    [Tooltip("Si está marcado, el jugador no se puede mover mientras mira abajo.")]
    public bool freezePlayerWhileLooking = true;

    [Header("Mirar abajo en la pared")]
    [Tooltip("Si está marcado, la cámara baja sola mientras el jugador está agarrado a una pared (igual que con S). " +
             "En la pared el jugador NO se congela, para poder hacer el salto de pared.")]
    public bool lookDownOnWallSlide = true;
    [Tooltip("Segundos agarrado a la pared antes de que la cámara empiece a bajar (evita que dé saltos al agarrarse un momento).")]
    [Min(0f)] public float wallLookDelay = 0.15f;

    private Camera cam;
    private float velocityX;
    private float velocityY;

    private InputAction lookDownAction;
    private PlayerController player;
    private Collider2D targetCollider;
    private float lookDownHeld;     // segundos que lleva pulsada la tecla
    private float wallTime;         // segundos que lleva agarrado a la pared
    private bool waitForRelease;    // la tecla venía pulsada de antes: hay que soltarla y volver a pulsar
    private float lookProgress;     // 0 = posición normal, 1 = mirando abajo del todo

    private void Awake()
    {
        cam = GetComponent<Camera>();
        if (!cam.orthographic)
            Debug.LogWarning("CameraFollow: la cámara debería ser Orthographic para un juego 2D.", this);

        // Controles para mirar abajo. Para cambiar teclas, editar las rutas aquí.
        lookDownAction = new InputAction("MirarAbajo", InputActionType.Button);
        lookDownAction.AddBinding("<Keyboard>/s");
        lookDownAction.AddBinding("<Keyboard>/downArrow");
        lookDownAction.AddBinding("<Gamepad>/dpad/down");
        // El stick del mando se lee aparte (IsLookDownPressed) para ignorar las diagonales
    }

    private void OnEnable() => lookDownAction.Enable();

    private void OnDisable()
    {
        lookDownAction.Disable();
        if (player != null) player.MovementLocked = false;
    }

    private void OnDestroy() => lookDownAction.Dispose();

    private void Start()
    {
        if (target != null)
        {
            player = target.GetComponent<PlayerController>();
            targetCollider = target.GetComponent<Collider2D>();
        }

        // Empezar ya colocada sobre el jugador, sin deslizarse al principio
        SnapToTarget();
    }

    // Coloca la cámara de golpe sobre el objetivo (al empezar y al reaparecer)
    public void SnapToTarget()
    {
        if (target == null) return;

        lookDownHeld = 0f;
        wallTime = 0f;
        lookProgress = 0f;
        cam.orthographicSize = cameraSize;
        transform.position = GetTargetPosition();
        velocityX = 0f;
        velocityY = 0f;
    }

    // LateUpdate: después de que el jugador se haya movido en este frame
    private void LateUpdate()
    {
        if (target == null) return;

        UpdateLookDown();
        cam.orthographicSize = cameraSize + lookDownExtraZoom * lookProgress;

        Vector3 desired = GetTargetPosition();
        Vector3 pos = transform.position;
        pos.x = Mathf.SmoothDamp(pos.x, desired.x, ref velocityX, smoothTimeX);
        pos.y = Mathf.SmoothDamp(pos.y, desired.y, ref velocityY, smoothTimeY);
        transform.position = pos;
    }

    // Baja la cámara poco a poco mientras se mantiene la tecla; al soltarla vuelve
    private void UpdateLookDown()
    {
        // Time.deltaTime vale 0 con la mochila abierta, así que esto también se pausa
        float dt = Time.deltaTime;

        bool pressed = IsLookDownPressed();
        bool looking = lookDownHeld > 0f && lookDownHeld >= lookDownDelay;

        // Quieto en el suelo (o ya mirando abajo: al congelar al jugador sigue quieto)
        bool canLook = !onlyWhenGrounded || player == null
                       || player.CurrentState == PlayerState.Idle
                       || (looking && player.CurrentState == PlayerState.Walk);

        // Si la tecla está pulsada cuando todavía no se puede mirar (en el aire, en la pared, caminando),
        // no cuenta hasta que se suelte y se vuelva a pulsar
        if (!pressed) waitForRelease = false;
        else if (!canLook) waitForRelease = true;

        if (pressed && canLook && !waitForRelease)
            lookDownHeld += dt;
        else
            lookDownHeld = 0f;

        looking = lookDownHeld > 0f && lookDownHeld >= lookDownDelay;

        // Solo la tecla congela al jugador; en la pared tiene que poder saltar
        if (player != null)
            player.MovementLocked = looking && freezePlayerWhileLooking;

        // Agarrado a la pared: la cámara baja sola
        if (lookDownOnWallSlide && player != null && player.CurrentState == PlayerState.WallSlide)
            wallTime += dt;
        else
            wallTime = 0f;
        bool wallLooking = wallTime > 0f && wallTime >= wallLookDelay;

        // lookProgress va de 0 a 1 a la velocidad indicada (medida sobre la distancia máxima)
        float duration = Mathf.Max(lookDownDistance, 0.5f) / lookDownSpeed;
        lookProgress = Mathf.MoveTowards(lookProgress, (looking || wallLooking) ? 1f : 0f, dt / duration);
    }

    // Teclado (S, flecha abajo), cruceta, o stick claramente hacia abajo (no en diagonal)
    private bool IsLookDownPressed()
    {
        if (lookDownAction.IsPressed()) return true;

        Gamepad pad = Gamepad.current;
        if (pad == null) return false;
        Vector2 stick = pad.leftStick.ReadValue();
        return stick.y <= -stickThreshold && Mathf.Abs(stick.x) < 0.5f;
    }

    private Vector3 GetTargetPosition()
    {
        float size = cam.orthographicSize;

        // La altura visible es 2 * size. Para dejar un X % de pantalla por debajo
        // del jugador, el centro de la cámara se baja (X - 0.5) * altura visible.
        float offsetY = -(viewBelowFraction - 0.5f) * 2f * size;

        // Cuánto se puede bajar sin que la cabeza del jugador se acerque al borde de arriba más que topMargin
        float headAbove = targetCollider != null ? targetCollider.bounds.max.y - target.position.y : 0.5f;
        float spaceAbove = 2f * size * (1f - viewBelowFraction) - headAbove - topMargin;
        float lookOffset = Mathf.Min(lookDownDistance, Mathf.Max(0f, spaceAbove)) * lookProgress;

        float x = followX ? target.position.x : transform.position.x;
        return new Vector3(x, target.position.y + offsetY - lookOffset, transform.position.z);
    }
}
