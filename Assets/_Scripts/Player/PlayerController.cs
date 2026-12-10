using System;
using UnityEngine;
using UnityEngine.InputSystem;

// Estados posibles del jugador (sección 4 del documento de diseño).
public enum PlayerState
{
    Idle,       // Quieto sobre el suelo
    Walk,       // Caminando sobre el suelo
    Fall,       // En el aire (cayendo o subiendo tras un salto)
    WallSlide,  // Agarrado a una pared, deslizando frenado
    WallJump    // Impulso diagonal tras saltar desde la pared
}

// Controlador del jugador con máquina de estados.
// No depende de ningún sprite: funciona igual con un cuadrado (greybox) que con el arte final.
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
public class PlayerController : MonoBehaviour
{
    [Header("Movimiento horizontal")]
    [Tooltip("Velocidad al caminar (unidades por segundo).")]
    [Min(0f)] public float moveSpeed = 7f;
    [Tooltip("Control en el aire: cuánto puede cambiar la velocidad horizontal por segundo (unidades/s²). 0 = la dirección del salto no se puede cambiar. Con valores bajos, girar en el aire es lento.")]
    [Min(0f)] public float airAcceleration = 10f;

    [Header("Salto")]
    [Tooltip("Velocidad vertical al saltar desde el suelo.")]
    [Min(0f)] public float jumpForce = 12f;
    [Tooltip("Margen (segundos) para poder saltar justo después de salir del suelo.")]
    [Min(0f)] public float coyoteTime = 0.1f;
    [Tooltip("Margen (segundos) en el que se recuerda una pulsación de salto hecha un poco antes de tiempo.")]
    [Min(0f)] public float jumpBufferTime = 0.1f;

    [Header("Caída")]
    [Tooltip("Velocidad máxima de caída (unidades por segundo).")]
    [Min(0f)] public float maxFallSpeed = 15f;

    [Header("Pared")]
    [Tooltip("Velocidad a la que se desliza hacia abajo agarrado a la pared (equivale a slideFriction).")]
    [Min(0f)] public float wallSlideSpeed = 2f;
    [Tooltip("Impulso del salto de pared: X = alejándose de la pared, Y = hacia arriba.")]
    public Vector2 wallJumpForce = new Vector2(8f, 12f);
    [Tooltip("Tiempo (segundos) sin control horizontal tras el salto de pared, para que el impulso aleje de la pared.")]
    [Min(0f)] public float wallJumpControlLock = 0.2f;

    [Header("Detección de suelo y paredes")]
    [Tooltip("Capas que cuentan como suelo y pared. El jugador NO debe estar en estas capas.")]
    public LayerMask solidLayers;
    [Tooltip("Distancia a la que se buscan suelo y paredes alrededor del collider.")]
    [Min(0.01f)] public float checkDistance = 0.05f;

    [Header("Depuración (greybox)")]
    [Tooltip("Cambia el color del SpriteRenderer según el estado. Desactivar cuando haya sprites finales.")]
    public bool colorByState = true;
    public Color idleColor = Color.white;
    public Color walkColor = Color.cyan;
    public Color fallColor = Color.yellow;
    public Color wallSlideColor = new Color(1f, 0.5f, 0f);
    public Color wallJumpColor = Color.magenta;

    [Header("Estado actual (solo lectura)")]
    [SerializeField] private PlayerState currentState = PlayerState.Idle;

    // Datos públicos para otros sistemas (estamina, progresión, animaciones...).
    public PlayerState CurrentState => currentState;
    public bool IsGrounded { get; private set; }
    public int WallDirection { get; private set; }   // -1 = pared a la izquierda, 1 = a la derecha, 0 = ninguna
    public int FacingDirection { get; private set; } = 1;

    // Permiso para agarrarse a paredes. Lo controla otro sistema (la estamina física).
    // Si se pone a false durante un WALL_SLIDE, el jugador se suelta obligatoriamente.
    public bool GrabAllowed { get; set; } = true;

    // Bloqueo del movimiento. Lo controla otro sistema (la cámara al mirar abajo).
    // Mientras es true no se puede caminar ni saltar (la gravedad sigue funcionando).
    public bool MovementLocked { get; set; }

    // Dormido: lo pone el PlayerAnimator. Mientras es true, la primera pulsación (mover o saltar)
    // no mueve al jugador: lanza OnWakeRequested para que se despierte primero.
    public bool IsAsleep { get; set; }
    public event Action OnWakeRequested;

    // Bloqueo temporal (p. ej. mientras se despierta). Aparte de MovementLocked para no pisarse con la cámara.
    private float lockTimer;
    public void LockMovement(float seconds) => lockTimer = Mathf.Max(lockTimer, seconds);

    // Aviso cuando cambia el estado (anterior, nuevo). Lo usará la estamina física en el paso 2.
    public event Action<PlayerState, PlayerState> OnStateChanged;

    private Rigidbody2D rb;
    private Collider2D col;
    private SpriteRenderer spriteRenderer;

    private InputAction moveAction;
    private InputAction jumpAction;
    private InputAction grabAction;

    private float moveInput;
    private bool grabHeld;
    private float jumpBufferTimer;
    private float coyoteTimer;
    private float wallJumpTimer;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();

        // Ajustes de física recomendados para un personaje de plataformas
        rb.freezeRotation = true;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        if (solidLayers.value == 0)
            Debug.LogWarning("PlayerController: 'Solid Layers' está vacío. Asigna la capa del escenario o el jugador nunca detectará suelo ni paredes.", this);

        CreateInputActions();
    }

    // Controles (sección 4). Para cambiar teclas, editar las rutas aquí.
    private void CreateInputActions()
    {
        moveAction = new InputAction("Mover", InputActionType.Value);
        moveAction.AddCompositeBinding("1DAxis")
            .With("Negative", "<Keyboard>/a")
            .With("Positive", "<Keyboard>/d");
        moveAction.AddCompositeBinding("1DAxis")
            .With("Negative", "<Keyboard>/leftArrow")
            .With("Positive", "<Keyboard>/rightArrow");
        moveAction.AddBinding("<Gamepad>/leftStick/x");

        jumpAction = new InputAction("Saltar", InputActionType.Button);
        jumpAction.AddBinding("<Keyboard>/space");
        jumpAction.AddBinding("<Gamepad>/buttonSouth");

        grabAction = new InputAction("Agarrar", InputActionType.Button);
        grabAction.AddBinding("<Keyboard>/leftShift");
        grabAction.AddBinding("<Gamepad>/rightShoulder");
    }

    private void OnEnable()
    {
        moveAction.Enable();
        jumpAction.Enable();
        grabAction.Enable();
    }

    private void OnDisable()
    {
        moveAction.Disable();
        jumpAction.Disable();
        grabAction.Disable();
    }

    private void OnDestroy()
    {
        moveAction.Dispose();
        jumpAction.Dispose();
        grabAction.Dispose();
    }

    private void Start()
    {
        ApplyDebugColor();
    }

    // La entrada se lee en Update (cada frame) para no perder pulsaciones.
    private void Update()
    {
        // Con el juego en pausa (mochila abierta) no se lee la entrada
        if (Time.timeScale == 0f) return;

        // Movimiento bloqueado (mirando abajo): se queda quieto y no se guardan saltos
        if (MovementLocked || lockTimer > 0f)
        {
            if (lockTimer > 0f) lockTimer -= Time.deltaTime;
            moveInput = 0f;
            jumpBufferTimer = 0f;
            return;
        }

        // Dormido: la primera pulsación solo lo despierta
        if (IsAsleep && (Mathf.Abs(moveAction.ReadValue<float>()) > 0.1f || jumpAction.WasPressedThisFrame()))
        {
            IsAsleep = false;
            moveInput = 0f;
            jumpBufferTimer = 0f;
            OnWakeRequested?.Invoke();
            return;
        }

        moveInput = moveAction.ReadValue<float>();
        grabHeld = grabAction.IsPressed();

        if (jumpAction.WasPressedThisFrame())
            jumpBufferTimer = jumpBufferTime;
        else
            jumpBufferTimer -= Time.deltaTime;

        if (moveInput > 0.1f) FacingDirection = 1;
        else if (moveInput < -0.1f) FacingDirection = -1;
    }

    // La física y la máquina de estados se actualizan en FixedUpdate.
    private void FixedUpdate()
    {
        CheckSurroundings();

        // El coyote time solo se recarga al estar apoyado (no mientras se sube tras un salto)
        if (IsGrounded && rb.linearVelocity.y <= 0.01f)
            coyoteTimer = coyoteTime;
        else
            coyoteTimer -= Time.fixedDeltaTime;

        if (wallJumpTimer > 0f)
            wallJumpTimer -= Time.fixedDeltaTime;

        switch (currentState)
        {
            case PlayerState.Idle:
            case PlayerState.Walk:
                UpdateGrounded();
                break;
            case PlayerState.Fall:
                UpdateFall();
                break;
            case PlayerState.WallSlide:
                UpdateWallSlide();
                break;
            case PlayerState.WallJump:
                UpdateWallJump();
                break;
        }
    }

    // ---------- Estados ----------

    // IDLE / WALK: sobre superficie horizontal sólida.
    private void UpdateGrounded()
    {
        if (jumpBufferTimer > 0f)
        {
            Jump();
            return;
        }

        if (!IsGrounded)
        {
            ChangeState(PlayerState.Fall);
            return;
        }

        SetHorizontalVelocity(moveInput * moveSpeed);
        ChangeState(Mathf.Abs(moveInput) > 0.1f ? PlayerState.Walk : PlayerState.Idle);
    }

    // FALL: en el aire. Velocidad de caída limitada.
    private void UpdateFall()
    {
        if (jumpBufferTimer > 0f && coyoteTimer > 0f)
        {
            Jump();
            return;
        }

        if (IsGrounded && rb.linearVelocity.y <= 0.01f)
        {
            ChangeState(PlayerState.Idle);
            return;
        }

        if (WallDirection != 0 && grabHeld && GrabAllowed)
        {
            ChangeState(PlayerState.WallSlide);
            return;
        }

        // Sin pulsar nada se conserva la dirección del salto; pulsando, se cambia poco a poco
        if (Mathf.Abs(moveInput) > 0.1f)
        {
            float targetSpeed = moveInput * moveSpeed;
            SetHorizontalVelocity(Mathf.MoveTowards(rb.linearVelocity.x, targetSpeed, airAcceleration * Time.fixedDeltaTime));
        }
        ClampFallSpeed();
    }

    // WALL_SLIDE: contacto con pared + tecla de agarre. Desliza frenado.
    private void UpdateWallSlide()
    {
        // Sin permiso de agarre (estamina agotada): se suelta sin poder saltar desde la pared
        if (!GrabAllowed)
        {
            ChangeState(PlayerState.Fall);
            return;
        }

        if (jumpBufferTimer > 0f)
        {
            WallJump();
            return;
        }

        if (IsGrounded)
        {
            ChangeState(PlayerState.Idle);
            return;
        }

        // Al soltar la tecla (o si se acaba la pared) vuelve a FALL
        if (!grabHeld || WallDirection == 0)
        {
            ChangeState(PlayerState.Fall);
            return;
        }

        // Pegado a la pared bajando a velocidad constante (la estamina se gasta en PhysicalStamina)
        rb.linearVelocity = new Vector2(0f, -wallSlideSpeed);
    }

    // WALL_JUMP: impulso diagonal alejándose de la pared. Sin control horizontal durante un instante.
    private void UpdateWallJump()
    {
        if (IsGrounded && rb.linearVelocity.y <= 0.01f)
        {
            ChangeState(PlayerState.Idle);
            return;
        }

        ClampFallSpeed();

        if (wallJumpTimer <= 0f)
            ChangeState(PlayerState.Fall);
    }

    // ---------- Acciones ----------

    private void Jump()
    {
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
        jumpBufferTimer = 0f;
        coyoteTimer = 0f;
        ChangeState(PlayerState.Fall);
    }

    private void WallJump()
    {
        int away = -WallDirection;
        rb.linearVelocity = new Vector2(away * wallJumpForce.x, wallJumpForce.y);
        FacingDirection = away;
        jumpBufferTimer = 0f;
        wallJumpTimer = wallJumpControlLock;
        ChangeState(PlayerState.WallJump);
    }

    private void SetHorizontalVelocity(float x)
    {
        rb.linearVelocity = new Vector2(x, rb.linearVelocity.y);
    }

    private void ClampFallSpeed()
    {
        if (rb.linearVelocity.y < -maxFallSpeed)
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, -maxFallSpeed);
    }

    private void ChangeState(PlayerState newState)
    {
        if (newState == currentState) return;

        PlayerState previous = currentState;
        currentState = newState;
        ApplyDebugColor();
        OnStateChanged?.Invoke(previous, newState);
    }

    // ---------- Detección ----------

    // Busca suelo debajo y paredes a los lados con cajas finas pegadas al collider.
    private void CheckSurroundings()
    {
        Bounds b = col.bounds;

        // Caja de suelo algo más estrecha que el jugador, para no confundir paredes con suelo
        Vector2 groundCenter = new Vector2(b.center.x, b.min.y - checkDistance * 0.5f);
        Vector2 groundSize = new Vector2(b.size.x * 0.9f, checkDistance);
        IsGrounded = Physics2D.OverlapBox(groundCenter, groundSize, 0f, solidLayers);

        // Cajas de pared algo más bajas que el jugador, para no confundir el suelo con pared
        Vector2 wallSize = new Vector2(checkDistance, b.size.y * 0.8f);
        bool wallRight = Physics2D.OverlapBox(new Vector2(b.max.x + checkDistance * 0.5f, b.center.y), wallSize, 0f, solidLayers);
        bool wallLeft = Physics2D.OverlapBox(new Vector2(b.min.x - checkDistance * 0.5f, b.center.y), wallSize, 0f, solidLayers);

        if (wallRight && wallLeft) WallDirection = FacingDirection;
        else if (wallRight) WallDirection = 1;
        else if (wallLeft) WallDirection = -1;
        else WallDirection = 0;
    }

    private void ApplyDebugColor()
    {
        if (!colorByState || spriteRenderer == null) return;

        switch (currentState)
        {
            case PlayerState.Idle: spriteRenderer.color = idleColor; break;
            case PlayerState.Walk: spriteRenderer.color = walkColor; break;
            case PlayerState.Fall: spriteRenderer.color = fallColor; break;
            case PlayerState.WallSlide: spriteRenderer.color = wallSlideColor; break;
            case PlayerState.WallJump: spriteRenderer.color = wallJumpColor; break;
        }
    }

    // Dibuja en la vista Scene las cajas de detección (con el jugador seleccionado)
    private void OnDrawGizmosSelected()
    {
        Collider2D c = col != null ? col : GetComponent<Collider2D>();
        if (c == null) return;

        Bounds b = c.bounds;
        Gizmos.color = Color.green;
        Gizmos.DrawWireCube(new Vector2(b.center.x, b.min.y - checkDistance * 0.5f), new Vector2(b.size.x * 0.9f, checkDistance));
        Gizmos.color = Color.red;
        Vector2 wallSize = new Vector2(checkDistance, b.size.y * 0.8f);
        Gizmos.DrawWireCube(new Vector2(b.max.x + checkDistance * 0.5f, b.center.y), wallSize);
        Gizmos.DrawWireCube(new Vector2(b.min.x - checkDistance * 0.5f, b.center.y), wallSize);
    }
}
