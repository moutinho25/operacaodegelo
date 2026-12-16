using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;

// Cámara que sigue al jugador mostrando más espacio por debajo que por encima,
// para anticipar la caída (sección 4: aprox. 70 % abajo y 30 % arriba).
// Manteniendo S (o flecha abajo) la cámara baja y se aleja un poco para ver las plataformas de abajo,
// sin perder nunca de vista al jugador. Mientras tanto el jugador no se puede mover.
// Colgado de un borde, la tecla contraria a la pared mueve la cámara un poco hacia un lado.
[RequireComponent(typeof(Camera))]
public class CameraFollow : MonoBehaviour
{
    [Tooltip("Objeto a seguir (el jugador).")]
    public Transform target;

    [Tooltip("Zoom: mitad de la altura que se ve, en unidades (el pingüino mide 1). Más bajo = más cerca. " +
             "Sustituye al Size del componente Camera, que se sobrescribe con este valor.")]
    [Min(1f)] public float cameraSize = 3f;

    [Tooltip("Parte de la pantalla que queda por debajo del jugador (0.7 = 70 % abajo, 30 % arriba). 0.5 = en el centro; menos de 0.5 = se ve más por arriba.")]
    [Range(0.1f, 0.95f)] public float viewBelowFraction = 0.7f;

    [Tooltip("Seguir también al jugador en horizontal.")]
    public bool followX = true;

    [Tooltip("Suavizado horizontal (segundos). 0 = sin suavizado.")]
    [Min(0f)] public float smoothTimeX = 0.15f;
    [Tooltip("Suavizado vertical (segundos). Valores bajos para no perder al jugador al caer rápido.")]
    [Min(0f)] public float smoothTimeY = 0.1f;

    [Header("Límites laterales")]
    [Tooltip("Si está marcado, la cámara no pasa de los bordes izquierdo y derecho del nivel.")]
    public bool limitX = true;
    [Tooltip("Cuánto se ve más allá del borde IZQUIERDO del nivel (unidades). 0 = el borde justo en el filo de la pantalla; negativo = la cámara se para antes (se ve menos). Se puede ajustar en Play.")]
    [Range(-5f, 5f)] public float visibleMarginLeft = 0f;
    [Tooltip("Cuánto se ve más allá del borde DERECHO del nivel (unidades). 0 = el borde justo en el filo de la pantalla; negativo = la cámara se para antes (se ve menos). Se puede ajustar en Play.")]
    [FormerlySerializedAs("visibleMargin")]
    [Range(-5f, 5f)] public float visibleMarginRight = 0.5f;
    [Tooltip("Si está marcado, los bordes se calculan solos al empezar con los dibujos que hay dentro de Level Root Name (Min X / Max X se rellenan y se ven en Play). " +
             "Desmarcado: se usan Min X y Max X tal cual.")]
    public bool autoLimitsFromLevel = true;
    [Tooltip("Objeto que contiene las piezas del nivel (sus SpriteRenderer marcan los bordes).")]
    public string levelRootName = "Arte Escenario 3";
    [Tooltip("Borde izquierdo del nivel (coordenada X del mundo).")]
    public float minX = -12f;
    [Tooltip("Borde derecho del nivel (coordenada X del mundo).")]
    public float maxX = 12f;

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

    [Header("Asomarse colgado del borde")]
    [Tooltip("Colgado de un borde, la tecla contraria a la pared (mirando a la derecha: A; a la izquierda: D) " +
             "mueve la cámara un poco hacia un lado, como S hacia abajo.")]
    public bool lookSideOnLedge = true;
    [Tooltip("Marcado: la cámara va hacia el lado de la tecla pulsada (para ver dónde se saltaría). " +
             "Desmarcado: va hacia el lado contrario (hacia la pared).")]
    public bool ledgeLookTowardKey = true;
    [Tooltip("Cuántas unidades se mueve la cámara hacia el lado.")]
    [Min(0f)] public float ledgeLookDistance = 2f;
    [Tooltip("Velocidad a la que se mueve hacia el lado y vuelve (unidades por segundo).")]
    [Min(0.1f)] public float ledgeLookSpeed = 6f;
    [Tooltip("Segundos que hay que mantener la tecla antes de que la cámara se mueva.")]
    [Min(0f)] public float ledgeLookDelay = 0.15f;

    [Header("Temblor al caer")]
    [Tooltip("Altura de caída (unidades) a partir de la cual la cámara tiembla al aterrizar. 0 = siempre.")]
    [Min(0f)] public float shakeMinFall = 4f;
    [Tooltip("Fuerza del temblor (unidades) con la caída mínima.")]
    [Min(0f)] public float shakeMinStrength = 0.04f;
    [Tooltip("Fuerza del temblor (unidades) con una caída casi mortal (la altura mortal está en PlayerRespawn).")]
    [Min(0f)] public float shakeMaxStrength = 0.18f;
    [Tooltip("Fuerza del temblor al morir por caída.")]
    [Min(0f)] public float shakeDeathStrength = 0.35f;
    [Tooltip("Segundos que dura el temblor (se va apagando).")]
    [Min(0.01f)] public float shakeDuration = 0.35f;
    [Tooltip("Rapidez de las sacudidas (más alto = más nervioso).")]
    [Min(1f)] public float shakeFrequency = 25f;

    private Camera cam;
    private float velocityX;
    private float velocityY;
    private Vector3 basePosition;   // posición de seguimiento, sin el temblor
    private PlayerRespawn respawn;
    private float shakeTimer;
    private float shakeStrength;
    private float shakeLength;      // duración del temblor actual (el del Inspector no se toca)
    private float shakeSeed;

    private InputAction lookDownAction;
    private PlayerController player;
    private Collider2D targetCollider;
    private float lookDownHeld;     // segundos que lleva pulsada la tecla
    private float wallTime;         // segundos que lleva agarrado a la pared
    private bool waitForRelease;    // la tecla venía pulsada de antes: hay que soltarla y volver a pulsar
    private float lookProgress;     // 0 = posición normal, 1 = mirando abajo del todo
    private float sideHeld;         // segundos que lleva pulsada la tecla contraria colgado del borde
    private int sideDirection;      // último lado pedido (-1 / 1)
    private float sideProgress;     // -1 a 1: cuánto se ha movido la cámara hacia un lado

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

    private void OnDestroy()
    {
        lookDownAction.Dispose();
        if (respawn != null)
        {
            respawn.OnLanded -= HandleLanded;
            respawn.OnDied -= HandleDied;
        }
    }

    private void Start()
    {
        if (target != null)
        {
            player = target.GetComponent<PlayerController>();
            targetCollider = target.GetComponent<Collider2D>();
            respawn = target.GetComponent<PlayerRespawn>();
            if (respawn != null)
            {
                respawn.OnLanded += HandleLanded;
                respawn.OnDied += HandleDied;
            }
        }

        zones = FindObjectsByType<CameraLimits>(FindObjectsInactive.Exclude);
        if (zones.Length == 0 && limitX && autoLimitsFromLevel) FindLevelLimits();

        // Empezar ya colocada sobre el jugador, sin deslizarse al principio
        SnapToTarget();
    }

    // ---------- Límites laterales ----------

    // Bordes izquierdo y derecho = unión de los dibujos del nivel
    private void FindLevelLimits()
    {
        GameObject root = GameObject.Find(levelRootName);
        if (root == null)
        {
            Debug.LogWarning($"CameraFollow: no se encuentra \"{levelRootName}\" para calcular los límites; se usan Min X / Max X del Inspector.", this);
            return;
        }

        bool any = false;
        float min = 0f, max = 0f;
        foreach (SpriteRenderer sr in root.GetComponentsInChildren<SpriteRenderer>())
        {
            if (!sr.enabled || sr.sprite == null) continue;
            Bounds b = sr.bounds;
            if (!any) { min = b.min.x; max = b.max.x; any = true; }
            else { min = Mathf.Min(min, b.min.x); max = Mathf.Max(max, b.max.x); }
        }
        if (any) { minX = min; maxX = max; }
    }

    // Rectángulos CameraLimits de la escena. Manda el que contiene al jugador (el más pequeño si hay varios);
    // si no está en ninguno, sigue el último.
    private CameraLimits[] zones = new CameraLimits[0];
    private CameraLimits zone;

    private void UpdateZone()
    {
        Vector2 p = target.position;
        if (zone != null && zone.isActiveAndEnabled && zone.Area.Contains(p)) return;
        CameraLimits best = null;
        foreach (CameraLimits z in zones)
            if (z != null && z.isActiveAndEnabled && z.Area.Contains(p)
                && (best == null || z.size.x * z.size.y < best.size.x * best.size.y)) best = z;
        if (best != null) zone = best;
        else if (zone == null && zones.Length > 0) zone = zones[0];
    }

    // Centro de la cámara dentro de los límites de la escena (o de los laterales de siempre si no hay CameraLimits)
    private Vector2 ClampToLimits(Vector2 center)
    {
        if (zone == null) return new Vector2(ClampX(center.x), center.y);
        float half = cam.orthographicSize;
        return zone.Clamp(center, new Vector2(half * cam.aspect, half));
    }

    // X de la cámara dentro de los límites, según lo que se ve a cada lado (depende del zoom y de la pantalla)
    private float ClampX(float x)
    {
        if (!limitX) return x;
        float halfWidth = cam.orthographicSize * cam.aspect;
        float left = minX - visibleMarginLeft + halfWidth;
        float right = maxX + visibleMarginRight - halfWidth;
        if (left > right) return (minX + maxX) * 0.5f;   // nivel más estrecho que la pantalla: centrado
        return Mathf.Clamp(x, left, right);
    }

    // Con la cámara seleccionada, la vista Scene muestra los bordes (rojo) y hasta dónde se ve (amarillo)
    private void OnDrawGizmosSelected()
    {
        if (!limitX) return;
        float y = transform.position.y;
        Gizmos.color = Color.red;
        Gizmos.DrawLine(new Vector3(minX, y - 50f, 0f), new Vector3(minX, y + 50f, 0f));
        Gizmos.DrawLine(new Vector3(maxX, y - 50f, 0f), new Vector3(maxX, y + 50f, 0f));
        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(new Vector3(minX - visibleMarginLeft, y - 50f, 0f), new Vector3(minX - visibleMarginLeft, y + 50f, 0f));
        Gizmos.DrawLine(new Vector3(maxX + visibleMarginRight, y - 50f, 0f), new Vector3(maxX + visibleMarginRight, y + 50f, 0f));
    }

    // ---------- Temblor ----------

    // Hace temblar la cámara (se puede llamar desde otros sistemas: golpes, explosiones...)
    public void Shake(float strength, float duration)
    {
        if (strength <= 0f) return;
        // Si ya está temblando más fuerte, no se reduce
        float current = shakeTimer > 0f ? shakeStrength * (shakeTimer / shakeLength) : 0f;
        if (strength < current) return;
        shakeStrength = strength;
        shakeLength = Mathf.Max(0.01f, duration);
        shakeTimer = shakeLength;
        shakeSeed = Random.value * 100f;
    }

    // Aterrizaje: cuanto más alta la caída, más fuerte (las mortales tiemblan en HandleDied)
    private void HandleLanded(float fallen)
    {
        if (fallen < shakeMinFall) return;
        float fatal = respawn.fatalFallHeight > shakeMinFall ? respawn.fatalFallHeight : shakeMinFall + 10f;
        float t = Mathf.Clamp01((fallen - shakeMinFall) / (fatal - shakeMinFall));
        Shake(Mathf.Lerp(shakeMinStrength, shakeMaxStrength, t), shakeDuration);
    }

    private void HandleDied()
    {
        if (respawn.LastDeathCause == DeathCause.Fall)
            Shake(shakeDeathStrength, shakeDuration * 1.5f);
    }

    // Desplazamiento del temblor en este frame (ruido suave que se va apagando)
    private Vector3 ShakeOffset(float dt)
    {
        if (shakeTimer <= 0f) return Vector3.zero;
        shakeTimer -= dt;
        float fade = Mathf.Clamp01(shakeTimer / shakeLength);
        fade *= fade;   // se apaga rápido al final
        float time = Time.time * shakeFrequency;
        float x = (Mathf.PerlinNoise(shakeSeed, time) - 0.5f) * 2f;
        float y = (Mathf.PerlinNoise(shakeSeed + 37.1f, time) - 0.5f) * 2f;
        return new Vector3(x, y, 0f) * shakeStrength * fade;
    }

    // Coloca la cámara de golpe sobre el objetivo (al empezar y al reaparecer)
    public void SnapToTarget()
    {
        if (target == null) return;

        lookDownHeld = 0f;
        wallTime = 0f;
        lookProgress = 0f;
        sideHeld = 0f;
        sideProgress = 0f;
        deathZoomAmount = 0f;
        cam.orthographicSize = cameraSize;
        basePosition = transform.position;   // para que GetTargetPosition use la posición actual
        basePosition = GetTargetPosition();
        transform.position = basePosition;
        velocityX = 0f;
        velocityY = 0f;
        shakeTimer = 0f;
    }

    // LateUpdate: después de que el jugador se haya movido en este frame
    private void LateUpdate()
    {
        if (target == null) return;

        UpdateLookDown();
        UpdateLedgeLook();
        cam.orthographicSize = cameraSize + lookDownExtraZoom * lookProgress;

        // El seguimiento se calcula sin el temblor, y el temblor se suma al final
        Vector3 desired = GetTargetPosition();
        Vector3 pos = basePosition;
        pos.x = Mathf.SmoothDamp(pos.x, desired.x, ref velocityX, smoothTimeX);
        pos.y = Mathf.SmoothDamp(pos.y, desired.y, ref velocityY, smoothTimeY);
        basePosition = pos;
        transform.position = pos + ShakeOffset(Time.deltaTime);

        // Zoom al morir (DeathScreenTransition): se acerca al pingüino sin salirse de los límites laterales
        if (deathZoomAmount > 0f)
        {
            cam.orthographicSize = Mathf.Lerp(cam.orthographicSize, deathZoomSize, deathZoomAmount);
            Vector2 limited = ClampToLimits(deathFocus);
            Vector3 focus = new Vector3(limited.x, limited.y, transform.position.z);
            transform.position = Vector3.Lerp(transform.position, focus, deathZoomAmount);
        }
    }

    // ---------- Zoom al morir (lo maneja DeathScreenTransition) ----------
    private float deathZoomAmount;     // 0 = normal, 1 = acercada del todo
    private Vector2 deathFocus;
    private float deathZoomSize;

    public void SetDeathZoom(float amount, Vector2 focus, float size)
    {
        deathZoomAmount = Mathf.Clamp01(amount);
        deathFocus = focus;
        deathZoomSize = size;
    }

    public void ClearDeathZoom() => deathZoomAmount = 0f;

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

    // Colgado del borde con la tecla contraria pulsada: la cámara se mueve poco a poco hacia un lado; al soltar vuelve
    private void UpdateLedgeLook()
    {
        float dt = Time.deltaTime;
        int dir = lookSideOnLedge && player != null ? player.LedgeLookDirection : 0;

        if (dir != 0 && dir == sideDirection) sideHeld += dt;
        else sideHeld = dir != 0 ? dt : 0f;
        if (dir != 0) sideDirection = dir;

        float goal = 0f;
        if (dir != 0 && sideHeld >= ledgeLookDelay)
            goal = ledgeLookTowardKey ? dir : -dir;

        float duration = Mathf.Max(ledgeLookDistance, 0.5f) / ledgeLookSpeed;
        sideProgress = Mathf.MoveTowards(sideProgress, goal, dt / duration);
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

        float baseX = followX ? target.position.x : basePosition.x;
        UpdateZone();
        Vector2 center = ClampToLimits(new Vector2(baseX + ledgeLookDistance * sideProgress, target.position.y + offsetY - lookOffset));
        return new Vector3(center.x, center.y, basePosition.z);
    }
}
