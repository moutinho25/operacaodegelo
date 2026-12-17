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
    WallJump,   // Impulso diagonal tras saltar desde la pared
    LedgeClimb, // Subiendo desde colgado hasta quedar de pie encima del borde
    LedgeHang   // Colgado de un borde, de cara a la pared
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
    [Tooltip("Al agarrarse a la pared mientras todavía se sube (p. ej. tras un salto de pared), se termina la subida antes de empezar a deslizar. Desmarcado = se frena en seco al agarrarse (como antes del 12/12).")]
    public bool keepRiseOnGrab = true;

    [Header("Colgarse de bordes")]
    [Tooltip("Activa colgarse de los bordes. Colgado: A / D / W = subir, S = soltarse, Shift = bajar deslizando por la pared, Espacio = salto de pared.")]
    public bool ledgeClimbEnabled = true;
    [Tooltip("Al llegar caminando a un borde con caída, se descuelga y queda colgado en vez de caerse.")]
    public bool grabLedgeWhenWalking = true;
    [Tooltip("Profundidad mínima de la caída para colgarse al caminar (unidades). Si el escalón es menos profundo, se baja andando.")]
    [Min(0f)] public float ledgeMinDrop = 1f;
    [Tooltip("Segundos que tarda en descolgarse desde el suelo (o en engancharse desde el aire).")]
    [Min(0.02f)] public float ledgeDropTime = 0.2f;
    [Tooltip("Cuánto asoma la cabeza por encima del borde estando colgado (unidades).")]
    public float ledgeHangHeadAbove = 0.15f;
    [Tooltip("Hasta cuánto por ENCIMA de la cabeza puede estar el borde para agarrarlo (unidades).")]
    [Min(0f)] public float ledgeReachUp = 0.3f;   // 17/12: antes ledgeGrabAbove 0,45 (ayudaba demasiado)
    [Tooltip("Altura mínima del borde, en fracción del cuerpo desde los pies (0,3 = como mínimo al 30 % de la altura). Más bajo que esto, no se agarra.")]
    [Range(0f, 1f)] public float ledgeMinHeight = 0.3f;
    [Tooltip("Saltando: distancia máxima (unidades) entre el jugador y la pared del borde para que el borde lo atraiga y se agarre.")]
    [Min(0.01f)] public float ledgeReachSide = 0.3f;   // 17/12: antes ledgeGrabDistance 0,45 (ayudaba demasiado)
    [Tooltip("Saltando: segundos que tarda en ser atraído hasta el borde (más = se ve más cómo lo atrae).")]
    [Min(0.02f)] public float ledgeAirPullTime = 0.3f;
    [Tooltip("Saltando: segundos colgado sin poder hacer nada después de agarrarse, para que se entienda que se ha agarrado.")]
    [Min(0f)] public float ledgeAirGrabLockTime = 1f;
    [Tooltip("Solo se agarra si no sube más deprisa que esto (unidades/s). Más alto = se engancha antes, aún subiendo.")]
    public float ledgeMaxRiseSpeed = 6f;
    [Tooltip("En el aire también se agarra sin pulsar dirección, si va moviéndose hacia el borde (por ejemplo, tras un salto con carrerilla o un salto de pared).")]
    public bool ledgeGrabWithoutInput = true;
    [Tooltip("Segundos colgado antes de aceptar teclas (para que la tecla de caminar no lo suelte nada más colgarse).")]
    [Min(0f)] public float ledgeHangTime = 0.12f;
    [Tooltip("Segundos que tarda en subir el cuerpo hasta la altura del borde.")]
    [Min(0.01f)] public float ledgeClimbUpTime = 0.6f;   // 13/12: más despacio, para que case con los dibujos 8,7,6,5,4
    [Tooltip("Segundos que tarda en pasar por encima del borde hasta quedar de pie.")]
    [Min(0.01f)] public float ledgeClimbOverTime = 0.3f;
    [Tooltip("Cuánto entra el jugador sobre el borde al terminar (unidades, desde el canto).")]
    [Min(0f)] public float ledgeStandInset = 0.05f;
    [Tooltip("Segundos sin poder agarrar otro borde después de subir.")]
    [Min(0f)] public float ledgeCooldown = 0.15f;

    [Header("Equilibrio en la esquina")]
    [Tooltip("Al llegar caminando a un borde con caída, primero se para y se balancea (puede saltar o volver). Si se suelta la flecha y se vuelve a pulsar hacia el borde, se cuelga.")]
    public bool balanceOnEdge = true;

    [Header("Rampas (deslizarse)")]
    [Tooltip("En suelos muy inclinados (p. ej. plataformas a 45°) el pingüino se desliza cuesta abajo sin poder pararse. Puede saltar.")]
    public bool slideOnSlopes = true;
    [Tooltip("Inclinación mínima (grados) para deslizarse. Por debajo se camina normal.")]
    [Range(5f, 89f)] public float slopeMinAngle = 30f;
    [Tooltip("Inclinación máxima (grados). Por encima cuenta como pared.")]
    [Range(5f, 89f)] public float slopeMaxAngle = 70f;
    [Tooltip("Velocidad máxima deslizando (unidades por segundo).")]
    [Min(0.5f)] public float slopeSlideSpeed = 8f;
    [Tooltip("Lo rápido que coge velocidad al empezar a deslizarse (unidades por segundo²).")]
    [Min(0.5f)] public float slopeSlideAcceleration = 25f;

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
    public Color ledgeClimbColor = Color.green;

    [Header("Estado actual (solo lectura)")]
    [SerializeField] private PlayerState currentState = PlayerState.Idle;

    // Datos públicos para otros sistemas (estamina, progresión, animaciones...).
    public PlayerState CurrentState => currentState;
    public bool IsGrounded { get; private set; }
    // Apoyado en una rampa muy inclinada (se desliza). Normal del suelo de debajo.
    public bool OnSteepSlope { get; private set; }
    private Vector2 groundNormal = Vector2.up;
    public Vector2 GroundNormal => groundNormal;

    // Balanceándose en una esquina (estado Idle): lado de la caída (-1 / 1). Lo usa el PlayerAnimator.
    public bool Balancing { get; private set; }
    public int BalanceDirection { get; private set; } = 1;
    public Vector2 BalanceCorner { get; private set; }   // punto exacto de la esquina
    private bool balanceReleased;   // ya balanceándose, se soltó la flecha: la próxima pulsación lo cuelga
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

    // Debilitado por el contagio (lo pone Contagion): menos de 1 = anda a esa parte de su velocidad y no puede saltar
    public float WeakenedSpeed { get; set; } = 1f;
    public bool IsWeakened => WeakenedSpeed < 1f;

    // Bloqueo temporal (p. ej. mientras se despierta). Aparte de MovementLocked para no pisarse con la cámara.
    private float lockTimer;
    public void LockMovement(float seconds) => lockTimer = Mathf.Max(lockTimer, seconds);

    // Para guardar un pingüino: coloca el centro del cuerpo en x, mirando a dir, y lo para en seco
    public void PlaceForAction(float centerX, int dir)
    {
        if (rb == null) rb = GetComponent<Rigidbody2D>();
        Collider2D col = GetComponent<Collider2D>();
        float currentX = col != null ? col.bounds.center.x : transform.position.x;
        Vector2 p = rb.position;
        p.x += centerX - currentX;
        rb.position = p;
        transform.position = new Vector3(p.x, p.y, transform.position.z);
        rb.linearVelocity = Vector2.zero;
        FacingDirection = dir >= 0 ? 1 : -1;
    }

    // Bajada automática por la pared (cambio de nivel, LevelTransition): sin control del jugador, se pega a la pared
    // de ese lado (-1 izquierda, 1 derecha) y desliza a AutoSlideSpeed. 0 = desactivada. No gasta ni mira la estamina.
    public int AutoSlideDirection { get; set; }
    public float AutoSlideSpeed { get; set; } = 4f;

    // Borde: lado del borde (-1 izquierda, 1 derecha) y si todavía está colgado (antes de pasar por encima).
    // Los usa el PlayerAnimator.
    public int LedgeDirection { get; private set; }
    public bool LedgeHanging => currentState == PlayerState.LedgeHang
                                || (currentState == PlayerState.LedgeClimb && ledgeTimer < ledgeClimbUpTime);

    // Colgado y pulsando la tecla contraria a la pared: lado hacia el que se pulsa (-1 / 1). 0 = nada.
    // La usa la cámara para asomarse un poco hacia ese lado.
    public int LedgeLookDirection
    {
        get
        {
            if (currentState != PlayerState.LedgeHang || waitMoveRelease) return 0;
            if (ledgeTimer < ledgeMoveTime + ledgeLockTime) return 0;
            if (Mathf.Abs(moveInput) <= InputDeadzone) return 0;
            int dir = (int)Mathf.Sign(moveInput);
            return dir == -LedgeDirection ? dir : 0;
        }
    }

    // Aviso cuando cambia el estado (anterior, nuevo). Lo usan la estamina, la reaparición y la animación.
    public event Action<PlayerState, PlayerState> OnStateChanged;
    // Aviso de cada salto (suelo, pared o en el margen tras salir del borde). Lo usa el sonido.
    public event Action OnJumped;

    // Por debajo de esto, el stick o las teclas cuentan como "sin pulsar"
    private const float InputDeadzone = 0.1f;
    // Hueco entre el collider y la pared al colgarse o subir a un borde
    private const float LedgeSkin = 0.02f;

    private Rigidbody2D rb;
    private Collider2D col;
    private SpriteRenderer spriteRenderer;

    private InputAction moveAction;
    private InputAction jumpAction;
    private InputAction grabAction;
    private InputAction downAction;
    private InputAction upAction;
    private InputAction[] allActions;

    // Contactos con el suelo: solo cuentan superficies que empujan hacia arriba (normal entre 45° y 135°)
    private ContactFilter2D groundContactFilter;

    // Red de seguridad contra quedarse "en el aire" estando apoyado
    private const float restingSpeed = 0.05f;   // velocidad vertical por debajo de la cual se considera quieto
    private const float restingTime = 0.12f;    // segundos quieto tocando el escenario para contar como suelo
    private float restingTimer;

    private float moveInput;
    private bool grabHeld;
    private bool downHeld;
    private bool upHeld;
    private bool waitMoveRelease;   // colgado: la tecla de caminar sigue pulsada desde antes de colgarse
    private float jumpBufferTimer;
    private float coyoteTimer;
    // Justo después de saltar no cuenta como apoyado (evita dobles saltos al pulsar muy rápido)
    private const float jumpGroundIgnore = 0.12f;
    private float jumpIgnoreTimer;
    private float wallJumpTimer;

    // Recorridos guiados del borde, en posiciones del Rigidbody:
    // colgarse = start → mid → hang; subir = hang → up (a la altura del borde) → top (de pie encima)
    private Vector2 ledgeStart, ledgeMid, ledgeHang, ledgeUp, ledgeTop;
    private float ledgeFaceX, ledgeSurfaceY;   // canto de la pared y altura de la parte de arriba del borde
    private float ledgeTimer;
    private float ledgeMoveTime;   // duración del recorrido guiado hasta quedar colgado (caminando o saltando)
    private float ledgeLockTime;   // segundos colgado sin aceptar teclas
    private float ledgeCooldownTimer;
    private RigidbodyType2D bodyTypeBeforeLedge;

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

        groundContactFilter = new ContactFilter2D();
        groundContactFilter.SetLayerMask(solidLayers);
        groundContactFilter.SetNormalAngle(45f, 135f);
        groundContactFilter.useTriggers = false;

        FixHollowComposites();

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
        moveAction.AddBinding("<Gamepad>/dpad/x");

        jumpAction = new InputAction("Saltar", InputActionType.Button);
        jumpAction.AddBinding("<Keyboard>/space");
        jumpAction.AddBinding("<Gamepad>/buttonSouth");

        grabAction = new InputAction("Agarrar", InputActionType.Button);
        grabAction.AddBinding("<Keyboard>/leftShift");
        grabAction.AddBinding("<Gamepad>/rightShoulder");

        // Abajo: soltarse de un borde (la cámara lee esta misma tecla por su cuenta para mirar abajo)
        downAction = new InputAction("Abajo", InputActionType.Button);
        downAction.AddBinding("<Keyboard>/s");
        downAction.AddBinding("<Keyboard>/downArrow");
        downAction.AddBinding("<Gamepad>/leftStick/down");
        downAction.AddBinding("<Gamepad>/dpad/down");

        // Arriba: subir desde colgado de un borde
        upAction = new InputAction("Arriba", InputActionType.Button);
        upAction.AddBinding("<Keyboard>/w");
        upAction.AddBinding("<Keyboard>/upArrow");
        upAction.AddBinding("<Gamepad>/leftStick/up");
        upAction.AddBinding("<Gamepad>/dpad/up");

        allActions = new[] { moveAction, jumpAction, grabAction, downAction, upAction };
    }

    private void OnEnable()
    {
        foreach (InputAction action in allActions) action.Enable();
    }

    private void OnDisable()
    {
        // Si muere colgado o a mitad de la subida, el Rigidbody vuelve a ser normal
        if (currentState == PlayerState.LedgeClimb || currentState == PlayerState.LedgeHang)
        {
            rb.bodyType = bodyTypeBeforeLedge;
            currentState = PlayerState.Fall;
        }

        foreach (InputAction action in allActions) action.Disable();
    }

    private void OnDestroy()
    {
        foreach (InputAction action in allActions) action.Dispose();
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

        // Bajada automática: no se lee la entrada
        if (AutoSlideDirection != 0)
        {
            moveInput = 0f;
            jumpBufferTimer = 0f;
            grabHeld = downHeld = upHeld = false;
            FacingDirection = AutoSlideDirection;
            return;
        }

        // Movimiento bloqueado (mirando abajo): se queda quieto y no se guardan saltos
        if (MovementLocked || lockTimer > 0f)
        {
            if (lockTimer > 0f) lockTimer -= Time.deltaTime;
            moveInput = 0f;
            jumpBufferTimer = 0f;
            return;
        }

        // Dormido: la primera pulsación solo lo despierta
        if (IsAsleep && (Mathf.Abs(moveAction.ReadValue<float>()) > InputDeadzone || jumpAction.WasPressedThisFrame()))
        {
            IsAsleep = false;
            moveInput = 0f;
            jumpBufferTimer = 0f;
            OnWakeRequested?.Invoke();
            return;
        }

        moveInput = moveAction.ReadValue<float>();
        grabHeld = grabAction.IsPressed();
        downHeld = downAction.IsPressed();
        upHeld = upAction.IsPressed();

        if (IsWeakened)
        {
            moveInput *= WeakenedSpeed;
            jumpBufferTimer = 0f;
        }
        else if (jumpAction.WasPressedThisFrame())
            jumpBufferTimer = jumpBufferTime;
        else
            jumpBufferTimer -= Time.deltaTime;

        // Colgado o subiendo sigue mirando a la pared: la tecla contraria solo mueve la cámara
        bool onLedge = currentState == PlayerState.LedgeHang || currentState == PlayerState.LedgeClimb;
        if (!onLedge)
        {
            if (moveInput > InputDeadzone) FacingDirection = 1;
            else if (moveInput < -InputDeadzone) FacingDirection = -1;
        }
    }

    // La física y la máquina de estados se actualizan en FixedUpdate.
    private void FixedUpdate()
    {
        if (ledgeCooldownTimer > 0f)
            ledgeCooldownTimer -= Time.fixedDeltaTime;

        // Colgado o subiendo a un borde: movimiento guiado, sin física
        if (currentState == PlayerState.LedgeHang)
        {
            UpdateLedgeHang();
            return;
        }
        if (currentState == PlayerState.LedgeClimb)
        {
            UpdateLedgeClimb();
            return;
        }

        if (jumpIgnoreTimer > 0f)
            jumpIgnoreTimer -= Time.fixedDeltaTime;

        CheckSurroundings();

        // El coyote time solo se recarga al estar apoyado (no mientras se sube tras un salto)
        if (IsStandingOnGround)
            coyoteTimer = coyoteTime;
        else
            coyoteTimer -= Time.fixedDeltaTime;

        if (wallJumpTimer > 0f)
            wallJumpTimer -= Time.fixedDeltaTime;

        if (AutoSlideDirection != 0)
        {
            UpdateAutoSlide();
            return;
        }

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
        // Solo salta si de verdad está apoyado (o acaba de salir del borde)
        if (jumpBufferTimer > 0f && jumpIgnoreTimer <= 0f && (IsGrounded || coyoteTimer > 0f))
        {
            // Desde el equilibrio sale parado: la tecla pulsada da la dirección del salto
            if (Balancing) SetHorizontalVelocity(Mathf.Abs(moveInput) > InputDeadzone ? moveInput * moveSpeed : 0f);
            Jump();
            return;
        }

        if (!IsGrounded)
        {
            ChangeState(PlayerState.Fall);
            return;
        }

        // En una rampa muy inclinada se desliza (sin control; saltar sí se puede, arriba)
        if (OnSteepSlope)
        {
            Balancing = false;
            SlideOnSlope();
            return;
        }

        if (balanceOnEdge && UpdateBalance()) return;

        // Caminando hacia un borde con caída: se descuelga en vez de caerse
        if (!balanceOnEdge && Mathf.Abs(moveInput) > InputDeadzone && TryHangFromGround(moveInput > 0f ? 1 : -1))
            return;

        SetHorizontalVelocity(moveInput * moveSpeed);
        ChangeState(Mathf.Abs(moveInput) > InputDeadzone ? PlayerState.Walk : PlayerState.Idle);
    }

    // Equilibrio: parado en la esquina. Devuelve true si este paso ya está resuelto (balanceándose o colgándose).
    private bool UpdateBalance()
    {
        bool pressing = Mathf.Abs(moveInput) > InputDeadzone;
        int dir = pressing ? (moveInput > 0f ? 1 : -1) : (Balancing ? BalanceDirection : FacingDirection);
        if (!TryHangFromGround(dir, true))
        {
            Balancing = false;
            return false;
        }

        if (!Balancing || BalanceDirection != dir) balanceReleased = false;
        Balancing = true;
        BalanceDirection = dir;
        FacingDirection = dir;
        SetHorizontalVelocity(0f);
        ChangeState(PlayerState.Idle);

        // La primera pulsación lo deja balanceándose; soltar y volver a pulsar lo cuelga al momento
        if (!pressing) balanceReleased = true;
        else if (balanceReleased) TryHangFromGround(dir);
        return true;
    }

    // FALL: en el aire. Velocidad de caída limitada.
    private void UpdateFall()
    {
        if (jumpBufferTimer > 0f && coyoteTimer > 0f)
        {
            Jump();
            return;
        }

        if (IsStandingOnGround)
        {
            ChangeState(PlayerState.Idle);
            return;
        }

        // Empujando hacia un borde a la altura de las manos: se cuelga de él
        int grabDir = AirGrabDirection();
        if (grabDir != 0 && TryHangFromAir(grabDir))
            return;

        if (WallDirection != 0 && grabHeld && GrabAllowed)
        {
            ChangeState(PlayerState.WallSlide);
            return;
        }

        // Sin pulsar nada se conserva la dirección del salto; pulsando, se cambia poco a poco
        if (Mathf.Abs(moveInput) > InputDeadzone)
        {
            float targetSpeed = moveInput * moveSpeed;
            SetHorizontalVelocity(Mathf.MoveTowards(rb.linearVelocity.x, targetSpeed, airAcceleration * Time.fixedDeltaTime));
        }
        ClampFallSpeed();
    }

    // Bajada automática: pegado a la pared de su lado, deslizando; sin pared, se acerca a ella mientras cae.
    private void UpdateAutoSlide()
    {
        int dir = AutoSlideDirection;
        // Si estaba colgado de un borde, se suelta (el Rigidbody vuelve a ser Dynamic)
        if (currentState == PlayerState.LedgeHang || currentState == PlayerState.LedgeClimb)
            ReleaseLedge(PlayerState.Fall);
        if (IsStandingOnGround)
        {
            SetHorizontalVelocity(0f);
            ChangeState(PlayerState.Idle);
            return;
        }
        if (WallDirection == dir)
        {
            ChangeState(PlayerState.WallSlide);
            rb.linearVelocity = new Vector2(0f, -AutoSlideSpeed);
            return;
        }
        ChangeState(PlayerState.Fall);
        SetHorizontalVelocity(dir * moveSpeed * 0.5f);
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

        // Subiendo y rozando un saliente no cuenta como suelo (si no, podría volver a saltar en el aire)
        if (IsStandingOnGround)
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

        // Pegado a la pared bajando a velocidad constante (la estamina se gasta en PhysicalStamina).
        // Con keepRiseOnGrab, si aún sube, la gravedad termina la subida; al bajar se limita a wallSlideSpeed.
        // Así, encadenando saltos de pared en una chimenea se gana toda la altura de cada salto.
        float vy = rb.linearVelocity.y;
        if (!keepRiseOnGrab || vy < -wallSlideSpeed) vy = -wallSlideSpeed;
        rb.linearVelocity = new Vector2(0f, vy);
    }

    // WALL_JUMP: impulso diagonal alejándose de la pared. Sin control horizontal durante un instante.
    private void UpdateWallJump()
    {
        if (IsStandingOnGround)
        {
            ChangeState(PlayerState.Idle);
            return;
        }

        // Saltando de una pared hacia un borde: también se puede agarrar
        int grabDir = AirGrabDirection();
        if (grabDir != 0 && TryHangFromAir(grabDir))
            return;

        ClampFallSpeed();

        if (wallJumpTimer <= 0f)
            ChangeState(PlayerState.Fall);
    }

    // Hacia qué lado buscar un borde en el aire: la tecla pulsada o, sin pulsar, hacia donde se mueve (0 = ninguno)
    private int AirGrabDirection()
    {
        if (Mathf.Abs(moveInput) > InputDeadzone) return moveInput > 0f ? 1 : -1;
        if (ledgeGrabWithoutInput && Mathf.Abs(rb.linearVelocity.x) > 0.5f) return rb.linearVelocity.x > 0f ? 1 : -1;
        return 0;
    }

    // ---------- Acciones ----------

    private void Jump()
    {
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
        jumpBufferTimer = 0f;
        coyoteTimer = 0f;
        jumpIgnoreTimer = jumpGroundIgnore;
        ChangeState(PlayerState.Fall);
        OnJumped?.Invoke();
    }

    private void WallJump()
    {
        int away = -WallDirection;
        rb.linearVelocity = new Vector2(away * wallJumpForce.x, wallJumpForce.y);
        FacingDirection = away;
        jumpBufferTimer = 0f;
        coyoteTimer = 0f;
        jumpIgnoreTimer = jumpGroundIgnore;
        wallJumpTimer = wallJumpControlLock;
        ChangeState(PlayerState.WallJump);
        OnJumped?.Invoke();
    }

    // ---------- Bordes ----------

    // Caminando hacia un borde con caída debajo: en vez de caerse, se descuelga y queda colgado
    // de cara a la pared ('d' = hacia dónde camina; la pared queda detrás, en -d).
    // onlyCheck: solo dice si podría, sin colgarse (lo usa el equilibrio).
    private bool TryHangFromGround(int d, bool onlyCheck = false)
    {
        if (!ledgeClimbEnabled || !grabLedgeWhenWalking || ledgeCooldownTimer > 0f) return false;

        Bounds b = col.bounds;
        float front = d > 0 ? b.max.x : b.min.x;

        // Justo delante del pie: aire, y sin suelo cerca debajo (si hay suelo cerca es un escalón: se baja andando)
        Vector2 probe = new Vector2(front + d * 0.05f, b.min.y + 0.05f);
        if (Physics2D.OverlapPoint(probe, solidLayers)) return false;
        if (Physics2D.Raycast(probe, Vector2.down, ledgeMinDrop + 0.05f, solidLayers)) return false;

        // El canto: rayo hacia atrás, un poco por debajo de los pies
        RaycastHit2D face = Physics2D.Raycast(new Vector2(front + d * 0.1f, b.min.y - 0.05f), Vector2.right * -d,
                                              b.size.x + 0.2f, solidLayers);
        if (!face || Mathf.Abs(face.normal.x) < 0.7f) return false;
        float faceX = face.point.x;

        // La parte de arriba del borde (donde estaba de pie)
        RaycastHit2D top = Physics2D.Raycast(new Vector2(faceX - d * 0.03f, b.min.y + 0.2f), Vector2.down, 0.5f, solidLayers);
        if (!top || NoGrab(face.collider) || NoGrab(top.collider)) return false;
        float ledgeY = top.point.y;

        Vector2 offset = (Vector2)b.center - rb.position;
        Vector2 hangCenter = new Vector2(faceX + d * (b.extents.x + LedgeSkin), ledgeY - b.extents.y + ledgeHangHeadAbove);
        Vector2 outCenter = new Vector2(hangCenter.x, ledgeY + b.extents.y + LedgeSkin);   // ya fuera del borde, a la altura de antes

        Vector2 checkSize = (Vector2)b.size * 0.9f;
        if (Physics2D.OverlapBox(outCenter, checkSize, 0f, solidLayers)) return false;
        if (Physics2D.OverlapBox(hangCenter, checkSize, 0f, solidLayers)) return false;

        if (onlyCheck)
        {
            BalanceCorner = new Vector2(faceX, ledgeY);
            return true;
        }
        BeginHang(-d, faceX, ledgeY, rb.position, outCenter - offset, hangCenter - offset, ledgeDropTime, ledgeHangTime);
        return true;
    }

    // Bordes de los que no se puede colgar (plataformas que se caen)
    private static bool NoGrab(Collider2D c) => c != null && c.GetComponentInParent<FallingPlatform>() != null;

    // En el aire, empujando hacia un borde que queda a la altura de las manos: se cuelga de él
    private bool TryHangFromAir(int dir)
    {
        if (!ledgeClimbEnabled || ledgeCooldownTimer > 0f || IsGrounded) return false;
        if (rb.linearVelocity.y > ledgeMaxRiseSpeed) return false;

        Bounds b = col.bounds;
        float probeTop = b.max.y + ledgeReachUp;
        float lowest = b.min.y + b.size.y * ledgeMinHeight;
        float reach = b.extents.x + ledgeReachSide;   // desde el centro del cuerpo

        // 1. La pared del borde: rayos horizontales de arriba abajo; el primero que choca con una pared vertical
        RaycastHit2D face = default;
        for (float y = probeTop; y >= lowest; y -= 0.1f)
        {
            RaycastHit2D hit = Physics2D.Raycast(new Vector2(b.center.x, y), Vector2.right * dir, reach, solidLayers);
            if (hit && Mathf.Abs(hit.normal.x) >= 0.7f) { face = hit; break; }
        }
        if (!face) return false;
        float faceX = face.point.x;

        // 2. Encima del canto tiene que haber aire (si no, la pared sigue más arriba: no es un borde)
        Vector2 probeStart = new Vector2(faceX + dir * 0.05f, probeTop);
        if (Physics2D.OverlapPoint(probeStart, solidLayers)) return false;

        // 3. Rayo hacia abajo justo dentro del canto: la parte de arriba del borde, plana
        RaycastHit2D top = Physics2D.Raycast(probeStart, Vector2.down, probeTop - lowest + 0.1f, solidLayers);
        if (!top || top.normal.y < 0.7f || NoGrab(face.collider) || NoGrab(top.collider)) return false;
        float ledgeY = top.point.y;

        Vector2 offset = (Vector2)b.center - rb.position;
        Vector2 hangCenter = new Vector2(faceX - dir * (b.extents.x + LedgeSkin), ledgeY - b.extents.y + ledgeHangHeadAbove);
        if (Physics2D.OverlapBox(hangCenter, (Vector2)b.size * 0.9f, 0f, solidLayers)) return false;

        // Lo atrae hasta el borde y lo deja un momento colgado sin poder hacer nada
        Vector2 hang = hangCenter - offset;
        BeginHang(dir, faceX, ledgeY, rb.position, Vector2.Lerp(rb.position, hang, 0.5f), hang,
                  ledgeAirPullTime, ledgeAirGrabLockTime);
        return true;
    }

    // Empieza a colgarse: recorrido guiado start → mid → hang (en posiciones del Rigidbody) que dura moveTime;
    // después, lockTime segundos colgado antes de aceptar teclas
    private void BeginHang(int wallDir, float faceX, float ledgeY, Vector2 start, Vector2 mid, Vector2 hang,
                           float moveTime, float lockTime)
    {
        ledgeMoveTime = Mathf.Max(0.02f, moveTime);
        ledgeLockTime = lockTime;
        ledgeFaceX = faceX;
        ledgeSurfaceY = ledgeY;
        ledgeStart = start;
        ledgeMid = mid;
        ledgeHang = hang;
        ledgeTimer = 0f;
        LedgeDirection = wallDir;
        FacingDirection = wallDir;   // mira a la pared
        jumpBufferTimer = 0f;
        waitMoveRelease = Mathf.Abs(moveInput) > InputDeadzone;

        bodyTypeBeforeLedge = rb.bodyType;
        rb.linearVelocity = Vector2.zero;
        rb.bodyType = RigidbodyType2D.Kinematic;   // sin gravedad ni empujones mientras está colgado

        ChangeState(PlayerState.LedgeHang);
    }

    // LEDGE_HANG: colgado del borde de cara a la pared.
    // A / D / W = subir · S = soltarse · Shift = bajar deslizando · Espacio = salto de pared (como Shift + Espacio).
    private void UpdateLedgeHang()
    {
        ledgeTimer += Time.fixedDeltaTime;

        // Descolgándose: primero sale del borde y después baja hasta colgar
        if (ledgeTimer < ledgeMoveTime)
        {
            float half = ledgeMoveTime * 0.5f;
            Vector2 target = ledgeTimer < half
                ? Vector2.Lerp(ledgeStart, ledgeMid, Smooth(ledgeTimer / half))
                : Vector2.Lerp(ledgeMid, ledgeHang, Smooth((ledgeTimer - half) / half));
            rb.MovePosition(target);
            return;
        }
        rb.MovePosition(ledgeHang);

        // Un rato colgado antes de aceptar teclas (caminando: la tecla suele seguir pulsada; saltando: que se vea que se agarró).
        // Lo único que no espera es W (subir): se puede subir enseguida.
        if (ledgeTimer < ledgeMoveTime + ledgeLockTime)
        {
            jumpBufferTimer = 0f;   // lo pulsado mientras tanto no se guarda para después
            if (upHeld) StartClimbFromHang();
            return;
        }

        // La tecla con la que llegó caminando al borde no cuenta: hay que soltarla y volver a pulsar
        bool horizontal = Mathf.Abs(moveInput) > InputDeadzone;
        if (waitMoveRelease && !horizontal) waitMoveRelease = false;
        // Sube con W o con la tecla hacia la pared (mirando a la derecha: D; a la izquierda: A).
        // La tecla contraria no sube: la cámara se asoma hacia ese lado (LedgeLookDirection).
        bool towardWall = horizontal && (int)Mathf.Sign(moveInput) == LedgeDirection;
        bool climbPressed = upHeld || (towardWall && !waitMoveRelease);

        // Espacio: salto de pared alejándose (igual que Shift + Espacio en la pared)
        if (jumpBufferTimer > 0f)
        {
            jumpBufferTimer = 0f;
            if (GrabAllowed)
            {
                ReleaseLedge(null);   // sin pasar por FALL, para que la animación del salto de pared arranque bien
                WallJump();
                return;
            }
        }

        if (climbPressed)
        {
            StartClimbFromHang();
            return;
        }

        if (downHeld)
        {
            ReleaseLedge(PlayerState.Fall);
            return;
        }

        if (grabHeld && GrabAllowed)
            ReleaseLedge(PlayerState.WallSlide);
    }

    private void ReleaseLedge(PlayerState? next)
    {
        rb.bodyType = bodyTypeBeforeLedge;
        rb.linearVelocity = Vector2.zero;
        WallDirection = LedgeDirection;
        ledgeCooldownTimer = ledgeCooldown;
        if (next.HasValue) ChangeState(next.Value);
    }

    // Desde colgado: sube el cuerpo y pasa por encima del borde
    private void StartClimbFromHang()
    {
        Bounds b = col.bounds;
        Vector2 offset = (Vector2)b.center - rb.position;
        int dir = LedgeDirection;
        Vector2 upCenter = new Vector2(b.center.x, ledgeSurfaceY + b.extents.y + LedgeSkin);
        Vector2 topCenter = new Vector2(ledgeFaceX + dir * (b.extents.x + ledgeStandInset), upCenter.y);

        Vector2 checkSize = (Vector2)b.size * 0.9f;
        if (Physics2D.OverlapBox(upCenter, checkSize, 0f, solidLayers) || Physics2D.OverlapBox(topCenter, checkSize, 0f, solidLayers))
        {
            jumpBufferTimer = 0f;   // no cabe: sigue colgado
            return;
        }

        ledgeHang = rb.position;
        ledgeUp = upCenter - offset;
        ledgeTop = topCenter - offset;
        ledgeTimer = 0f;
        jumpBufferTimer = 0f;
        FacingDirection = dir;
        ChangeState(PlayerState.LedgeClimb);
    }

    // LEDGE_CLIMB: sube el cuerpo y pasa por encima del borde hasta quedar de pie
    private void UpdateLedgeClimb()
    {
        ledgeTimer += Time.fixedDeltaTime;
        float t = ledgeTimer;
        Vector2 target;

        if (t < ledgeClimbUpTime)
            target = Vector2.Lerp(ledgeHang, ledgeUp, Smooth(t / ledgeClimbUpTime));
        else if ((t -= ledgeClimbUpTime) < ledgeClimbOverTime)
            target = Vector2.Lerp(ledgeUp, ledgeTop, Smooth(t / ledgeClimbOverTime));
        else
        {
            // Terminado: de pie encima del borde
            rb.position = ledgeTop;
            rb.bodyType = bodyTypeBeforeLedge;
            rb.linearVelocity = Vector2.zero;
            ledgeCooldownTimer = ledgeCooldown;
            IsGrounded = true;
            coyoteTimer = coyoteTime;
            ChangeState(PlayerState.Idle);
            return;
        }

        rb.MovePosition(target);
    }

    // Apoyado en el suelo y sin subir (justo después de saltar todavía toca el suelo, pero ya sube)
    private bool IsStandingOnGround => jumpIgnoreTimer <= 0f && IsGrounded && rb.linearVelocity.y <= 0.01f;

    private static float Smooth(float x) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(x));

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
        if (newState != PlayerState.Idle) Balancing = false;
        ApplyDebugColor();
        OnStateChanged?.Invoke(previous, newState);
    }

    // ---------- Detección ----------

    // Busca suelo debajo y paredes a los lados con cajas finas pegadas al collider.
    private void CheckSurroundings()
    {
        Bounds b = col.bounds;

        // Además de la caja, cuenta cualquier contacto real con suelo debajo (normal hacia arriba).
        // Así no se queda "en el aire" si se apoya en una esquina o en un punto que la caja no toca.
        GroundCheckBox(b, out Vector2 groundCenter, out Vector2 groundSize);
        bool groundBelow = Physics2D.OverlapBox(groundCenter, groundSize, 0f, solidLayers)
                           || rb.IsTouching(groundContactFilter);

        // Red de seguridad: si lleva un momento sin moverse en vertical y tocando el escenario,
        // está apoyado aunque las comprobaciones de arriba fallen (colliders con formas raras)
        // Empujando contra una pared no cuenta: el roce puede frenarlo en el aire y no es suelo
        bool pushingWall = WallDirection != 0 && moveInput * WallDirection > InputDeadzone;
        if (!groundBelow && !pushingWall && Mathf.Abs(rb.linearVelocity.y) < restingSpeed && rb.IsTouchingLayers(solidLayers))
            restingTimer += Time.fixedDeltaTime;
        else
            restingTimer = 0f;

        IsGrounded = groundBelow || restingTimer >= restingTime;
        UpdateSlope(b);

        WallCheckBoxes(b, out Vector2 rightCenter, out Vector2 leftCenter, out Vector2 wallSize);
        bool wallRight = Physics2D.OverlapBox(rightCenter, wallSize, 0f, solidLayers);
        bool wallLeft = Physics2D.OverlapBox(leftCenter, wallSize, 0f, solidLayers);

        if (wallRight && wallLeft) WallDirection = FacingDirection;
        else if (wallRight) WallDirection = 1;
        else if (wallLeft) WallDirection = -1;
        else WallDirection = 0;
    }

    // Inclinación del suelo de debajo: rayo hacia abajo desde el centro de los pies (y, si no da, desde las esquinas)
    private void UpdateSlope(Bounds b)
    {
        OnSteepSlope = false;
        if (!slideOnSlopes || !IsGrounded) return;

        float startY = b.min.y + 0.05f;
        float length = 0.05f + Mathf.Max(0.3f, b.size.x * 0.6f);   // a 45° la esquina toca antes que el centro
        float inset = b.size.x * 0.45f;
        RaycastHit2D hit = Physics2D.Raycast(new Vector2(b.center.x, startY), Vector2.down, length, solidLayers);
        if (!hit) hit = Physics2D.Raycast(new Vector2(b.center.x - inset, startY), Vector2.down, length, solidLayers);
        if (!hit) hit = Physics2D.Raycast(new Vector2(b.center.x + inset, startY), Vector2.down, length, solidLayers);
        if (!hit) return;

        groundNormal = hit.normal;
        float angle = Vector2.Angle(groundNormal, Vector2.up);
        OnSteepSlope = angle >= slopeMinAngle && angle <= slopeMaxAngle;
    }

    // Deslizarse cuesta abajo: la velocidad va hacia abajo por la rampa, cada vez más rápido hasta el máximo
    private void SlideOnSlope()
    {
        Vector2 downhill = new Vector2(groundNormal.y, -groundNormal.x);
        if (downhill.y > 0f) downhill = -downhill;
        rb.linearVelocity = Vector2.MoveTowards(rb.linearVelocity, downhill * slopeSlideSpeed,
                                                slopeSlideAcceleration * Time.fixedDeltaTime);
        FacingDirection = downhill.x >= 0f ? 1 : -1;
        ChangeState(PlayerState.Idle);
    }

    // Caja de suelo, algo más estrecha que el jugador para no confundir paredes con suelo
    private void GroundCheckBox(Bounds b, out Vector2 center, out Vector2 size)
    {
        center = new Vector2(b.center.x, b.min.y - checkDistance * 0.5f);
        size = new Vector2(b.size.x * 0.9f, checkDistance);
    }

    // Cajas de pared, algo más bajas que el jugador para no confundir el suelo con pared
    private void WallCheckBoxes(Bounds b, out Vector2 rightCenter, out Vector2 leftCenter, out Vector2 size)
    {
        rightCenter = new Vector2(b.max.x + checkDistance * 0.5f, b.center.y);
        leftCenter = new Vector2(b.min.x - checkDistance * 0.5f, b.center.y);
        size = new Vector2(checkDistance, b.size.y * 0.8f);
    }

    // Un Composite Collider 2D en "Outlines" es solo un contorno hueco: si el jugador lo atraviesa un poco al caer,
    // queda dentro, no detecta el suelo y la sombra se va a la línea de abajo. Tiene que estar en "Polygons".
    // Se corrige solo al empezar (solo durante esa partida) y se avisa para cambiarlo también en el Inspector.
    private void FixHollowComposites()
    {
        foreach (CompositeCollider2D composite in FindObjectsByType<CompositeCollider2D>())
        {
            if (composite.geometryType != CompositeCollider2D.GeometryType.Outlines) continue;
            if ((solidLayers.value & (1 << composite.gameObject.layer)) == 0) continue;
            composite.geometryType = CompositeCollider2D.GeometryType.Polygons;
            composite.GenerateGeometry();
            Debug.LogWarning($"El Composite Collider 2D de '{composite.name}' estaba en Geometry Type = Outlines (hueco por dentro) " +
                             "y se ha pasado a Polygons para esta partida. Cámbialo también en su Inspector y guarda la escena.", composite);
        }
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
            case PlayerState.LedgeClimb:
            case PlayerState.LedgeHang: spriteRenderer.color = ledgeClimbColor; break;
        }
    }

    // Dibuja en la vista Scene las cajas de detección (con el jugador seleccionado)
    private void OnDrawGizmosSelected()
    {
        Collider2D c = col != null ? col : GetComponent<Collider2D>();
        if (c == null) return;

        GroundCheckBox(c.bounds, out Vector2 groundCenter, out Vector2 groundSize);
        WallCheckBoxes(c.bounds, out Vector2 rightCenter, out Vector2 leftCenter, out Vector2 wallSize);
        Gizmos.color = Color.green;
        Gizmos.DrawWireCube(groundCenter, groundSize);
        Gizmos.color = Color.red;
        Gizmos.DrawWireCube(rightCenter, wallSize);
        Gizmos.DrawWireCube(leftCenter, wallSize);
    }
}
