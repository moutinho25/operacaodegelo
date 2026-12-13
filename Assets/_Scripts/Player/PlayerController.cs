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
    [Min(0f)] public float ledgeReachAbove = 0.6f;   // 13/12: antes 0.3, había que ser muy preciso
    [Tooltip("Altura mínima del borde, en fracción del cuerpo desde los pies (0,3 = como mínimo al 30 % de la altura). Más bajo que esto, no se agarra.")]
    [Range(0f, 1f)] public float ledgeMinHeight = 0.3f;
    [Tooltip("Distancia máxima entre el jugador y la pared del borde para agarrarlo (unidades).")]
    [Min(0.01f)] public float ledgeProbeDistance = 0.35f;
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

    // Borde: lado del borde (-1 izquierda, 1 derecha) y si todavía está colgado (antes de pasar por encima).
    // Los usa el PlayerAnimator.
    public int LedgeDirection { get; private set; }
    public bool LedgeHanging => currentState == PlayerState.LedgeHang
                                || (currentState == PlayerState.LedgeClimb && ledgeTimer < ledgeClimbUpTime);

    // Aviso cuando cambia el estado (anterior, nuevo). Lo usará la estamina física en el paso 2.
    public event Action<PlayerState, PlayerState> OnStateChanged;

    private Rigidbody2D rb;
    private Collider2D col;
    private SpriteRenderer spriteRenderer;

    private InputAction moveAction;
    private InputAction jumpAction;
    private InputAction grabAction;
    private InputAction downAction;
    private InputAction upAction;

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
    private float wallJumpTimer;

    // Subida al borde: tres puntos (colgado, a la altura del borde, encima) en posiciones del Rigidbody
    private Vector2 ledgeStart, ledgeMid, ledgeHang, ledgeUp, ledgeTop;
    private float ledgeFaceX, ledgeSurfaceY;   // canto de la pared y altura de la parte de arriba del borde
    private float ledgeTimer;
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
    }

    private void OnEnable()
    {
        moveAction.Enable();
        jumpAction.Enable();
        grabAction.Enable();
        downAction.Enable();
        upAction.Enable();
    }

    private void OnDisable()
    {
        // Si muere colgado o a mitad de la subida, el Rigidbody vuelve a ser normal
        if (currentState == PlayerState.LedgeClimb || currentState == PlayerState.LedgeHang)
        {
            rb.bodyType = bodyTypeBeforeLedge;
            currentState = PlayerState.Fall;
        }

        moveAction.Disable();
        jumpAction.Disable();
        grabAction.Disable();
        downAction.Disable();
        upAction.Disable();
    }

    private void OnDestroy()
    {
        moveAction.Dispose();
        jumpAction.Dispose();
        grabAction.Dispose();
        downAction.Dispose();
        upAction.Dispose();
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
        downHeld = downAction.IsPressed();
        upHeld = upAction.IsPressed();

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

        // Caminando hacia un borde con caída: se descuelga en vez de caerse
        if (Mathf.Abs(moveInput) > 0.1f && TryHangFromGround(moveInput > 0f ? 1 : -1))
            return;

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
        if (IsGrounded && rb.linearVelocity.y <= 0.01f)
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
        if (Mathf.Abs(moveInput) > 0.1f) return moveInput > 0f ? 1 : -1;
        if (ledgeGrabWithoutInput && Mathf.Abs(rb.linearVelocity.x) > 0.5f) return rb.linearVelocity.x > 0f ? 1 : -1;
        return 0;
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

    // ---------- Bordes ----------

    // Caminando hacia un borde con caída debajo: en vez de caerse, se descuelga y queda colgado
    // de cara a la pared ('d' = hacia dónde camina; la pared queda detrás, en -d).
    private bool TryHangFromGround(int d)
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
        if (!top) return false;
        float ledgeY = top.point.y;

        const float skin = 0.02f;
        Vector2 offset = (Vector2)b.center - rb.position;
        Vector2 hangCenter = new Vector2(faceX + d * (b.extents.x + skin), ledgeY - b.extents.y + ledgeHangHeadAbove);
        Vector2 outCenter = new Vector2(hangCenter.x, ledgeY + b.extents.y + skin);   // ya fuera del borde, a la altura de antes

        Vector2 checkSize = (Vector2)b.size * 0.9f;
        if (Physics2D.OverlapBox(outCenter, checkSize, 0f, solidLayers)) return false;
        if (Physics2D.OverlapBox(hangCenter, checkSize, 0f, solidLayers)) return false;

        BeginHang(-d, faceX, ledgeY, rb.position, outCenter - offset, hangCenter - offset);
        return true;
    }

    // En el aire, empujando hacia un borde que queda a la altura de las manos: se cuelga de él
    private bool TryHangFromAir(int dir)
    {
        if (!ledgeClimbEnabled || ledgeCooldownTimer > 0f || IsGrounded) return false;
        if (rb.linearVelocity.y > ledgeMaxRiseSpeed) return false;

        Bounds b = col.bounds;
        float edgeX = dir > 0 ? b.max.x : b.min.x;
        float probeX = edgeX + dir * ledgeProbeDistance;
        float probeTop = b.max.y + ledgeReachAbove;
        float lowest = b.min.y + b.size.y * ledgeMinHeight;

        // Encima del borde tiene que haber aire (si no, la pared sigue más arriba: no es un borde)
        Vector2 probeStart = new Vector2(probeX, probeTop);
        if (Physics2D.OverlapPoint(probeStart, solidLayers)) return false;

        // Rayo hacia abajo: la parte de arriba del borde, plana
        RaycastHit2D top = Physics2D.Raycast(probeStart, Vector2.down, probeTop - lowest, solidLayers);
        if (!top || top.normal.y < 0.7f) return false;
        float ledgeY = top.point.y;

        // Rayo horizontal justo por debajo de la parte de arriba: el canto de la pared
        RaycastHit2D face = Physics2D.Raycast(new Vector2(b.center.x, ledgeY - 0.05f), Vector2.right * dir,
                                              b.extents.x + ledgeProbeDistance + 0.05f, solidLayers);
        if (!face || Mathf.Abs(face.normal.x) < 0.7f) return false;
        float faceX = face.point.x;

        const float skin = 0.02f;
        Vector2 offset = (Vector2)b.center - rb.position;
        Vector2 hangCenter = new Vector2(faceX - dir * (b.extents.x + skin), ledgeY - b.extents.y + ledgeHangHeadAbove);
        if (Physics2D.OverlapBox(hangCenter, (Vector2)b.size * 0.9f, 0f, solidLayers)) return false;

        Vector2 hang = hangCenter - offset;
        BeginHang(dir, faceX, ledgeY, rb.position, Vector2.Lerp(rb.position, hang, 0.5f), hang);
        return true;
    }

    // Empieza a colgarse: recorrido guiado start → mid → hang (en posiciones del Rigidbody)
    private void BeginHang(int wallDir, float faceX, float ledgeY, Vector2 start, Vector2 mid, Vector2 hang)
    {
        ledgeFaceX = faceX;
        ledgeSurfaceY = ledgeY;
        ledgeStart = start;
        ledgeMid = mid;
        ledgeHang = hang;
        ledgeTimer = 0f;
        LedgeDirection = wallDir;
        FacingDirection = wallDir;   // mira a la pared
        jumpBufferTimer = 0f;
        waitMoveRelease = Mathf.Abs(moveInput) > 0.1f;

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
        if (ledgeTimer < ledgeDropTime)
        {
            float half = ledgeDropTime * 0.5f;
            Vector2 target = ledgeTimer < half
                ? Vector2.Lerp(ledgeStart, ledgeMid, Smooth(ledgeTimer / half))
                : Vector2.Lerp(ledgeMid, ledgeHang, Smooth((ledgeTimer - half) / half));
            rb.MovePosition(target);
            return;
        }
        rb.MovePosition(ledgeHang);

        // Un instante colgado antes de aceptar teclas (la de caminar suele seguir pulsada)
        if (ledgeTimer < ledgeDropTime + ledgeHangTime) return;

        // La tecla con la que llegó caminando al borde no cuenta: hay que soltarla y volver a pulsar
        bool horizontal = Mathf.Abs(moveInput) > 0.1f;
        if (waitMoveRelease && !horizontal) waitMoveRelease = false;
        bool climbPressed = upHeld || (horizontal && !waitMoveRelease);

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
        const float skin = 0.02f;
        Vector2 offset = (Vector2)b.center - rb.position;
        int dir = LedgeDirection;
        Vector2 upCenter = new Vector2(b.center.x, ledgeSurfaceY + b.extents.y + skin);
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
        // Además de la caja, cuenta cualquier contacto real con suelo debajo (normal hacia arriba).
        // Así no se queda "en el aire" si se apoya en una esquina o en un punto que la caja no toca.
        bool groundBelow = Physics2D.OverlapBox(groundCenter, groundSize, 0f, solidLayers)
                           || rb.IsTouching(groundContactFilter);

        // Red de seguridad: si lleva un momento sin moverse en vertical y tocando el escenario,
        // está apoyado aunque las comprobaciones de arriba fallen (colliders con formas raras)
        if (!groundBelow && Mathf.Abs(rb.linearVelocity.y) < restingSpeed && rb.IsTouchingLayers(solidLayers))
            restingTimer += Time.fixedDeltaTime;
        else
            restingTimer = 0f;

        IsGrounded = groundBelow || restingTimer >= restingTime;

        // Cajas de pared algo más bajas que el jugador, para no confundir el suelo con pared
        Vector2 wallSize = new Vector2(checkDistance, b.size.y * 0.8f);
        bool wallRight = Physics2D.OverlapBox(new Vector2(b.max.x + checkDistance * 0.5f, b.center.y), wallSize, 0f, solidLayers);
        bool wallLeft = Physics2D.OverlapBox(new Vector2(b.min.x - checkDistance * 0.5f, b.center.y), wallSize, 0f, solidLayers);

        if (wallRight && wallLeft) WallDirection = FacingDirection;
        else if (wallRight) WallDirection = 1;
        else if (wallLeft) WallDirection = -1;
        else WallDirection = 0;
    }

    // Un Composite Collider 2D en "Outlines" es solo un contorno hueco: si el jugador lo atraviesa un poco al caer,
    // queda dentro, no detecta el suelo y la sombra se va a la línea de abajo. Tiene que estar en "Polygons".
    // Se corrige solo al empezar (solo durante esa partida) y se avisa para cambiarlo también en el Inspector.
    private void FixHollowComposites()
    {
        foreach (CompositeCollider2D composite in FindObjectsByType<CompositeCollider2D>(FindObjectsSortMode.None))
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

        Bounds b = c.bounds;
        Gizmos.color = Color.green;
        Gizmos.DrawWireCube(new Vector2(b.center.x, b.min.y - checkDistance * 0.5f), new Vector2(b.size.x * 0.9f, checkDistance));
        Gizmos.color = Color.red;
        Vector2 wallSize = new Vector2(checkDistance, b.size.y * 0.8f);
        Gizmos.DrawWireCube(new Vector2(b.max.x + checkDistance * 0.5f, b.center.y), wallSize);
        Gizmos.DrawWireCube(new Vector2(b.min.x - checkDistance * 0.5f, b.center.y), wallSize);
    }
}
