using UnityEngine;

// Animación del jugador por fotogramas (sin Animator Controller).
// Solo escucha al PlayerController: no toca la física ni la máquina de estados,
// así que se puede quitar o cambiar los sprites sin reprogramar nada.
// Los dibujos deben mirar hacia la DERECHA; hacia la izquierda se voltean solos.
[RequireComponent(typeof(PlayerController))]
public class PlayerAnimator : MonoBehaviour
{
    [Header("Referencias")]
    [Tooltip("SpriteRenderer que muestra al pingüino. Si se deja vacío, se busca en este objeto o en sus hijos.")]
    public SpriteRenderer spriteRenderer;

    [Header("Caminar")]
    [Tooltip("Fotogramas de caminar, en orden.")]
    public Sprite[] walkFrames;
    [Tooltip("Fotogramas por segundo de la animación de caminar.")]
    [Min(0.1f)] public float walkFps = 10f;
    [Tooltip("Fotogramas de andar (empezando en 1) en los que un pie toca el suelo: ahí suena cada paso.")]
    public int[] footstepFrames = { 3, 6 };
    // Aviso de cada pisada (lo usa GameAudio)
    public event System.Action OnFootstep;
    private int lastWalkFrame = -1;

    private void CheckFootstep()
    {
        if (frameIndex == lastWalkFrame) return;
        lastWalkFrame = frameIndex;
        if (footstepFrames != null && System.Array.IndexOf(footstepFrames, frameIndex + 1) >= 0) OnFootstep?.Invoke();
    }

    [Header("Quieto")]
    [Tooltip("Sprite cuando está quieto y no hay dibujos de respirar. Si se deja vacío, se usa el primer fotograma de caminar.")]
    public Sprite idleSprite;
    [Tooltip("Dibujos de respirar (quieto): Respirar_1..4. Se reproducen en bucle siguiendo Idle Sequence.")]
    public Sprite[] idleFrames;
    [Tooltip("Orden de los dibujos de respirar (empezando en 1). Ida y vuelta para no tener que dibujar más fotogramas.")]
    public int[] idleSequence = { 1, 1, 2, 2, 3, 3, 4, 4, 4, 4, 3, 3, 2, 2, 1, 1 };
    [Tooltip("Pasos de Idle Sequence por segundo. Con 8, cada respiración (16 pasos) dura 2 segundos.")]
    [Min(0.1f)] public float idleFps = 8f;

    [Header("Dormirse (quieto mucho rato)")]
    [Tooltip("Segundos quieto en el suelo antes de empezar a dormirse.")]
    [Min(0f)] public float secondsToFallAsleep = 15f;
    [Tooltip("Fotogramas de quedarse dormido. Se reproducen una vez.")]
    public Sprite[] fallAsleepFrames;
    [Tooltip("Fotogramas por segundo de quedarse dormido.")]
    [Min(0.1f)] public float fallAsleepFps = 8f;
    [Tooltip("Fotogramas de durmiendo (respira e inspira). Se repiten en bucle hasta que el jugador se mueva.")]
    public Sprite[] sleepFrames;
    [Tooltip("Fotogramas por segundo de durmiendo.")]
    [Min(0.1f)] public float sleepFps = 6f;
    [Tooltip("Fotogramas de despertarse (sobresalto). Se reproducen una vez cuando el jugador pulsa mover o saltar estando dormido. Mientras tanto no se puede mover.")]
    public Sprite[] wakeUpFrames;
    [Tooltip("Fotogramas por segundo de despertarse.")]
    [Min(0.1f)] public float wakeUpFps = 3f;
    [Tooltip("Segundos extra quieto (con el sprite de parado) después de despertarse, antes de poder moverse.")]
    [Min(0f)] public float wakeUpCooldown = 0.2f;

    [Header("Salto (en el aire)")]
    [Tooltip("Fotogramas al empezar el salto (agacharse y estirarse). Se reproducen una vez y se queda el último mientras sube.")]
    public Sprite[] jumpUpFrames;
    [Tooltip("Fotogramas por segundo del arranque del salto.")]
    [Min(0.1f)] public float jumpUpFps = 20f;
    [Tooltip("Sprite en lo alto del salto (cuando deja de subir).")]
    public Sprite apexSprite;
    [Tooltip("Sprite cayendo.")]
    public Sprite fallSprite;
    [Tooltip("Velocidad vertical (hacia abajo) a partir de la cual se usa el sprite de caída en vez del de lo alto.")]
    [Min(0f)] public float fallSpriteSpeed = 3f;

    [Header("Aterrizaje")]
    [Tooltip("Sprite al tocar el suelo después de estar en el aire.")]
    public Sprite landSprite;
    [Tooltip("Segundos que se ve el sprite de aterrizaje.")]
    [Min(0f)] public float landDuration = 0.1f;

    [Header("Pared (agarrado)")]
    [Tooltip("Fotogramas al agarrarse a la pared (clavar el piolet). Se reproducen una vez y se queda el último mientras sigue agarrado. Dibujados con la pared a la DERECHA.")]
    public Sprite[] wallGrabFrames;
    [Tooltip("Fotogramas por segundo al agarrarse.")]
    [Min(0.1f)] public float wallGrabFps = 12f;
    [Tooltip("Fotogramas de deslizarse por la pared. Se repiten en bucle después de los de agarrarse. Si se deja vacío, se queda el último de agarrarse. Dibujados con la pared a la DERECHA.")]
    public Sprite[] wallSlideFrames;
    [Tooltip("Fotogramas por segundo del deslizamiento.")]
    [Min(0.1f)] public float wallSlideFps = 10f;

    [Header("Salto de pared (WALL_JUMP)")]
    [Tooltip("Fotogramas del salto desde la pared (impulso y vuelo). Se reproducen una vez y se queda el último hasta tocar suelo o pared.")]
    public Sprite[] wallJumpFrames;
    [Tooltip("Fotogramas por segundo del salto de pared.")]
    [Min(0.1f)] public float wallJumpFps = 12f;
    [Tooltip("Marcar si estos dibujos miran hacia la IZQUIERDA (al revés que los demás).")]
    public bool wallJumpDrawnFacingLeft = true;

    [Header("Borde (agarrarse y subir)")]
    [Tooltip("Sprite colgado del borde. Si se deja vacío, se usa el último de agarrarse a la pared. Dibujado con el borde a la DERECHA.")]
    public Sprite ledgeHangSprite;
    [Tooltip("Fotogramas de pasar por encima del borde. Se reproducen una vez. Si se deja vacío, se usa el de aterrizar. Miran a la DERECHA.")]
    public Sprite[] ledgeClimbFrames;
    [Tooltip("Fotogramas por segundo de pasar por encima del borde.")]
    [Min(0.1f)] public float ledgeClimbFps = 12f;
    [Tooltip("Agarrarse al borde (dibujos 1–6 de \"agarre borde\"): resbala, pierde el equilibrio, se gira y se agarra. Se reproducen una vez al colgarse. Dibujados con la pared a la IZQUIERDA.")]
    public Sprite[] ledgeGrabFrames;
    [Tooltip("Fotogramas por segundo de agarrarse al borde. Con 20, los 6 dibujos duran 0,3 s (lo que tarda en descolgarse: Ledge Drop Time + Ledge Hang Time del PlayerController).")]
    [Min(0.1f)] public float ledgeGrabFps = 20f;
    [Tooltip("Desde qué dibujo de Ledge Grab Frames empieza (desde 1) si se agarra saltando, no caminando: los primeros son resbalar en el suelo.")]
    [Min(1)] public int ledgeGrabFromAirFirstFrame = 5;
    [Tooltip("Colgado del borde: solo el dibujo 8, quieto (con más de uno se repetirían en bucle). Dibujado con la pared a la IZQUIERDA.")]
    public Sprite[] ledgeHangFrames;
    [Tooltip("Subir desde colgado: los de agarrarse al revés (8, 7, 6, 5, 4), repartidos en lo que dura la subida (Ledge Climb Up Time + Ledge Climb Over Time del PlayerController). Pared a la IZQUIERDA. Si se deja vacío, se usan Ledge Hang Sprite / Ledge Climb Frames.")]
    public Sprite[] ledgeClimbUpFrames;
    [Tooltip("Fotogramas por segundo colgado.")]
    [Min(0.1f)] public float ledgeHangFps = 3f;

    [Header("Equilibrio en la esquina")]
    [Tooltip("Dibujos (Resources/Pinguino/Equilibrio_1..5) por segundo. Van y vuelven en bucle.")]
    [Min(0.1f)] public float balanceFps = 10f;
    [Tooltip("Grados que se echa hacia la caída, con el pie en la esquina. 0 = de pie; 50 = el cuerpo en diagonal, con la cabeza fuera del borde.")]
    [Range(-45f, 80f)] public float balanceLean = 50f;
    [Tooltip("Segundos que tarda en echarse hacia delante.")]
    [Min(0.01f)] public float balanceLeanTime = 0.25f;
    [Tooltip("Grados que se mece hacia delante y hacia atrás, apoyado en el pie.")]
    [Range(0f, 20f)] public float balanceRock = 5f;
    [Tooltip("Mueve el pie respecto a la esquina del suelo (en tamaños de pingüino). X positivo = más hacia la caída; Y negativo = más abajo, hasta la punta dibujada.")]
    public Vector2 balanceFoot = new Vector2(0.04f, -0.12f);

    [Header("Deslizarse por una rampa")]
    [Tooltip("Dibujos (Resources/Pinguino/Rampa_1..7) por segundo: los dos primeros al sentarse y el resto en bucle.")]
    [Min(0.1f)] public float slopeFps = 10f;
    [Tooltip("Cuánto se inclina el dibujo con la rampa (1 = igual que el suelo, 0 = recto).")]
    [Range(0f, 1f)] public float slopeTilt = 1f;
    [Tooltip("Cuánto se hunde en la rampa para que parezca apoyado (unidades).")]
    public float slopeSink = 0.03f;

    private const int SlopeIntroFrames = 2;
    private Sprite[] balanceFrames, slopeFrames;
    private SpriteRenderer slopeRenderer;   // dibujo aparte: girado dentro del Jugador (escala 0,4 × 0,5) se deformaría
    private float balanceTimer, slopeTimer, slopeGrace, slopeAngle;

    [Header("Muerte por caída")]
    [Tooltip("Fotogramas de morir al caer desde demasiado alto (susto, revienta, esqueleto). Se reproducen una vez y se queda el último hasta reaparecer. Miran a la DERECHA.")]
    public Sprite[] fallDeathFrames;
    [Tooltip("Fotogramas por segundo de la muerte por caída. El jugador reaparece al llegar al último fotograma (más Fall Death Extra Delay de PlayerRespawn).")]
    [Min(0.1f)] public float fallDeathFps = 12f;

    [Header("Muerte por pinchos")]
    [Tooltip("Fotogramas de morir en unos pinchos (se hincha, revienta, humo). Se reproducen una vez durante el zoom, antes del reloj; se queda el último hasta reaparecer. Miran a la DERECHA.")]
    public Sprite[] spikeDeathFrames;
    [Tooltip("Fotogramas por segundo de la muerte por pinchos.")]
    [Min(0.1f)] public float spikeDeathFps = 12f;

    [Header("Muerte por calor")]
    [Tooltip("Fotogramas de morir de calor (arde en llamas). Se ponen con el menú Degelo → Montar muerte por calor del pingüino.")]
    public Sprite[] heatDeathFrames;
    [Tooltip("Fotogramas por segundo de la muerte por calor.")]
    [Min(0.1f)] public float heatDeathFps = 12f;

    [Header("Guardar pingüino en el saco")]
    [Tooltip("Fotogramas de meter a un pingüino rescatado en el saco. Solo en el suelo; mientras dura no se puede mover. Se ponen con el menú Degelo → Montar muerte por calor y guardar pingüino.")]
    public Sprite[] rescueFrames;
    [Tooltip("Fotogramas por segundo de guardar pingüino (antes rescueFramesPerSecond).")]
    [Min(0.1f)] public float rescueAnimFps = 10f;
    // Dónde va el pingüino rescatado en un dibujo concreto de guardar, para que siempre encaje con el saco
    [System.Serializable]
    public struct RescuePenguinPose
    {
        [Tooltip("X = distancia por delante del protagonista (se invierte sola al mirar a la izquierda). Y = altura sobre sus pies. En unidades.")]
        public Vector2 offset;
        [Tooltip("Tamaño del pingüino en este dibujo (1 = el suyo normal). Un poco menos cuando el saco lo aprieta.")]
        [Min(0.05f)] public float scale;

        public RescuePenguinPose(float x, float y, float scale)
        {
            offset = new Vector2(x, y);
            this.scale = scale;
        }
    }

    [Tooltip("Posición del pingüino en cada dibujo de guardar (Element 0 = dibujo 1). Si hay menos que dibujos, se repite la última. El saco lo tapa entero en el dibujo 8 (Element 7).")]
    public RescuePenguinPose[] rescuePenguinPoses =
    {
        new RescuePenguinPose(0.71f, 0f, 1f),
        new RescuePenguinPose(0.71f, 0f, 1f),
        new RescuePenguinPose(0.71f, 0f, 1f),
        new RescuePenguinPose(0.71f, 0f, 1f),
        new RescuePenguinPose(0.71f, 0f, 1f),
        new RescuePenguinPose(0.71f, 0f, 1f),
        new RescuePenguinPose(0.71f, 0.03f, 0.95f),
        new RescuePenguinPose(0.71f, 0.06f, 0.9f),
    };
    [Tooltip("Primer dibujo (empezando en 1) en el que el pingüino YA NO está. Con 9, pasa todo el dibujo 8 escondido debajo del saco y desaparece al recogerlo.")]
    [Min(2)] public int rescuePenguinGoneFrame = 9;
    [Tooltip("Orden de capa del pingüino respecto al protagonista mientras lo guarda. Negativo = por debajo del saco.")]
    public int rescuePenguinOrder = -1;
    [Tooltip("Segundos que tarda el pingüino en ir de su sitio a la posición del dibujo (suaviza si el suelo no está igual).")]
    [Min(0f)] public float rescuePenguinBlendTime = 0.15f;
    private float rescueTimer = -1f;   // -1 = no está guardando

    public bool HasRescueAnimation => HasFrames(rescueFrames);
    public float RescueDuration => HasRescueAnimation ? rescueFrames.Length / rescueAnimFps : 0f;
    public bool IsRescuing => rescueTimer >= 0f;
    // Dibujo de guardar que se ve ahora mismo (empezando en 1)
    public int RescueFrame { get; private set; } = 1;
    // Distancia a la que se coloca el protagonista: la del primer dibujo, así el pingüino no se mueve de su sitio
    public float RescueStandDistance => RescuePose(1).offset.x;

    private RescuePenguinPose RescuePose(int frame)
    {
        if (rescuePenguinPoses == null || rescuePenguinPoses.Length == 0) return new RescuePenguinPose(0.71f, 0f, 1f);
        return rescuePenguinPoses[Mathf.Clamp(frame - 1, 0, rescuePenguinPoses.Length - 1)];
    }

    // Posición en el mundo y tamaño del pingüino para el dibujo que se está viendo
    public void GetRescuePenguinPose(out Vector2 position, out float scale)
    {
        RescuePenguinPose pose = RescuePose(RescueFrame);
        Vector2 feet = spriteRenderer.transform.position;   // el pivote de los dibujos está en los pies
        position = feet + new Vector2(pose.offset.x * controller.FacingDirection, pose.offset.y);
        scale = pose.scale;
    }

    // Lo llama PenguinPickup (ya colocado al lado del pingüino y en el suelo)
    public void PlayRescue()
    {
        if (!HasRescueAnimation || controller == null) return;
        rescueTimer = 0f;
        RescueFrame = 1;
        controller.LockMovement(RescueDuration);
    }

    // El menú "Degelo → Montar sprites del pingüino" ya iguala el tamaño de todas las animaciones
    // midiendo los dibujos; estos valores son solo para retoques finos (el menú los vuelve a poner a 1).
    [Header("Retoque de tamaño de cada animación (1 = sin cambios)")]
    [Tooltip("Tamaño de los dibujos del salto normal (subir, lo alto, caer, aterrizar).")]
    [Min(0.1f)] public float jumpScale = 1f;
    [Tooltip("Tamaño de los dibujos de agarrarse a la pared.")]
    [Min(0.1f)] public float wallGrabScale = 1f;
    [Tooltip("Tamaño de los dibujos del salto de pared.")]
    [Min(0.1f)] public float wallJumpScale = 1f;

    [Header("Dirección en el aire")]
    [Tooltip("En el aire, el dibujo mira hacia donde se mueve si la velocidad horizontal pasa de este valor. Por debajo, mira hacia la última tecla pulsada.")]
    [Min(0f)] public float airFacingMinSpeed = 0.5f;

    [Header("Ajustes")]
    [Tooltip("Desactiva los colores de depuración del PlayerController para que no tiñan el sprite.")]
    public bool disableDebugColors = true;

    private PlayerController controller;
    private Rigidbody2D body;
    private float frameTimer;
    private int frameIndex;
    private bool jumpStartedGoingUp;   // true si entró en el aire subiendo (salto), false si se cayó de un borde
    private bool airFromWallJump;      // true si está en el aire por un salto de pared
    private bool showingWallJumpFrame; // true si el sprite actual es del salto de pared (mira al otro lado)
    private Vector3 baseVisualScale;   // escala original del objeto del dibujo (hijo Visual)
    private bool canScaleVisual;       // solo se escala si el dibujo está en un hijo (si no, se escalaría el collider)
    private float landTimer;
    private bool wallSlideLooping;     // true cuando en la pared ya acabó de agarrarse y se está deslizando
    private float idleTimer;           // segundos seguidos quieto en el suelo
    private float idleAnimTimer;       // reloj de la animación de respirar (empieza en 0 al quedarse quieto)
    private float ledgeAnimTimer;      // reloj de agarrarse/colgarse del borde
    private bool ledgeFromGround;      // se colgó caminando hasta el borde (true) o saltando (false)
    private bool sleepLooping;         // true cuando ya acabó de dormirse y está durmiendo en bucle
    private float wakeTimer = -1f;     // tiempo desde que empezó a despertarse (-1 = no se está despertando)
    private PlayerRespawn respawn;
    private float deathTimer = -1f;    // tiempo desde la muerte con animación (-1 = no está muriendo)
    private Sprite[] deathFrames;      // animación de muerte en marcha (caída o pinchos)
    private float deathFps = 12f;

    // PlayerRespawn lo consulta para dejar el dibujo a la vista al morir por caída
    public bool HasFallDeathAnimation => HasFrames(fallDeathFrames);
    // Segundos hasta que aparece el último fotograma de la muerte por caída (ahí reaparece el jugador)
    public float FallDeathDuration => HasFallDeathAnimation ? (fallDeathFrames.Length - 1) / fallDeathFps : 0f;
    public bool HasSpikeDeathAnimation => HasFrames(spikeDeathFrames);

    // Segundos de la animación de muerte para esa causa, o -1 si no tiene animación (la usa PlayerRespawn)
    public float DeathAnimationDuration(DeathCause cause)
    {
        if (cause == DeathCause.Fall && HasFallDeathAnimation) return FallDeathDuration;
        if (cause == DeathCause.Spikes && HasSpikeDeathAnimation) return (spikeDeathFrames.Length - 1) / spikeDeathFps;
        if (cause == DeathCause.Heat && HasFrames(heatDeathFrames)) return (heatDeathFrames.Length - 1) / heatDeathFps;
        return -1f;
    }

    private void Awake()
    {
        controller = GetComponent<PlayerController>();
        body = GetComponent<Rigidbody2D>();
        respawn = GetComponent<PlayerRespawn>();
        if (spriteRenderer == null)
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();

        if (spriteRenderer != null)
        {
            canScaleVisual = spriteRenderer.transform != transform;
            baseVisualScale = spriteRenderer.transform.localScale;

            // Si el dibujo se ha movido de lado (p. ej. arrastrando "Visual" en la Scene), ya no coincide con la hitbox
            if (canScaleVisual && Mathf.Abs(spriteRenderer.transform.localPosition.x) > 0.01f)
                Debug.LogWarning($"El dibujo del jugador ('{spriteRenderer.name}') está desplazado {spriteRenderer.transform.localPosition.x} en X " +
                                 "respecto a su hitbox. Pon su Position X a 0 o usa el menú Degelo → Montar sprites del pingüino.", spriteRenderer);
        }

        // Píxeles por unidad medidos como los demás grupos (área visible frente a la de andar), a mitad de tamaño
        balanceFrames = ResourceSprites.Load("Pinguino/Equilibrio", 427f, i => new Vector2(i == 3 ? 293f : 307f, 353f));   // apoyo: los dedos del pie de delante
        slopeFrames = ResourceSprites.Load("Pinguino/Rampa", 325f, i => new Vector2(165f, i <= SlopeIntroFrames ? 306f : 288.5f));

        if (disableDebugColors)
        {
            controller.colorByState = false;
            if (spriteRenderer != null) spriteRenderer.color = Color.white;
        }
    }

    private void OnEnable()
    {
        controller.OnStateChanged += HandleStateChanged;
        controller.OnWakeRequested += HandleWakeRequested;
        if (respawn != null)
        {
            respawn.OnDied += HandleDied;
            respawn.OnRespawned += HandleRespawned;
        }
    }

    private void OnDestroy()
    {
        ResourceSprites.Release(balanceFrames);
        ResourceSprites.Release(slopeFrames);
        if (slopeRenderer != null) Destroy(slopeRenderer.gameObject);
    }

    // ---------- Rampa y equilibrio ----------

    private void HideSlope()
    {
        if (slopeRenderer != null) slopeRenderer.enabled = false;
        if (spriteRenderer != null) spriteRenderer.forceRenderingOff = false;
    }

    // Sentado cuesta abajo, apoyado en la rampa e inclinado con ella. Devuelve false si no está en una.
    private bool UpdateSlope(PlayerState state, float dt)
    {
        bool onSlope = controller.OnSteepSlope && IsOnGround(state);
        slopeGrace = onSlope ? 0.08f : slopeGrace - dt;   // pequeños baches: no corta la animación
        if (!IsOnGround(state) || slopeGrace <= 0f || !HasFrames(slopeFrames))
        {
            slopeTimer = 0f;
            return false;
        }

        Vector2 normal = controller.GroundNormal;
        int dir = normal.x >= 0f ? 1 : -1;   // hacia abajo de la rampa
        float angle = -Mathf.Atan2(normal.x, normal.y) * Mathf.Rad2Deg * slopeTilt;
        slopeAngle = slopeTimer <= 0f ? angle : Mathf.LerpAngle(slopeAngle, angle, 1f - Mathf.Exp(-dt * 15f));
        slopeTimer += dt;

        int frame = (int)(slopeTimer * slopeFps);
        int loop = slopeFrames.Length - SlopeIntroFrames;
        if (frame >= SlopeIntroFrames && loop > 0) frame = SlopeIntroFrames + (frame - SlopeIntroFrames) % loop;
        frame = Mathf.Min(frame, slopeFrames.Length - 1);

        // Punto de la rampa justo debajo del cuerpo
        Vector2 feet = spriteRenderer.transform.position;
        RaycastHit2D hit = Physics2D.Raycast(feet + Vector2.up * 0.5f, Vector2.down, 1.5f, controller.solidLayers);
        Vector2 at = (hit ? hit.point : feet) - normal * slopeSink;

        DrawTilted(slopeFrames[frame], at, slopeAngle, dir < 0);
        StayAwake();
        return true;
    }

    // Muestra un dibujo girado en un punto del mundo, en lugar del normal
    private void DrawTilted(Sprite sprite, Vector2 at, float angle, bool flip)
    {
        if (slopeRenderer == null)
        {
            slopeRenderer = new GameObject("Pingüino inclinado (auto)").AddComponent<SpriteRenderer>();
            slopeRenderer.gameObject.layer = spriteRenderer.gameObject.layer;
        }
        Transform t = slopeRenderer.transform;
        float size = Mathf.Abs(spriteRenderer.transform.lossyScale.y);
        t.SetPositionAndRotation(new Vector3(at.x, at.y, spriteRenderer.transform.position.z), Quaternion.Euler(0f, 0f, angle));
        t.localScale = new Vector3(size, size, 1f);
        slopeRenderer.sprite = sprite;
        slopeRenderer.flipX = flip;
        slopeRenderer.color = spriteRenderer.color;
        slopeRenderer.sharedMaterial = spriteRenderer.sharedMaterial;
        slopeRenderer.sortingLayerID = spriteRenderer.sortingLayerID;
        slopeRenderer.sortingOrder = spriteRenderer.sortingOrder;
        slopeRenderer.enabled = spriteRenderer.enabled;
        spriteRenderer.forceRenderingOff = true;
    }

    // En la esquina, agitando las aletas (dibujos de ida y vuelta): el pie en el canto y el cuerpo en diagonal hacia la caída
    private bool UpdateBalance(float dt)
    {
        if (!controller.Balancing || !HasFrames(balanceFrames)) { balanceTimer = 0f; return false; }
        balanceTimer += dt;
        int cycle = Mathf.Max(1, balanceFrames.Length * 2 - 2);
        int frame = (int)(balanceTimer * balanceFps) % cycle;
        if (frame >= balanceFrames.Length) frame = cycle - frame;
        int dir = controller.BalanceDirection;
        float tilt = balanceLean * Mathf.SmoothStep(0f, 1f, balanceTimer / balanceLeanTime) + balanceRock * Mathf.Sin(balanceTimer * 5f);
        Vector2 at = controller.BalanceCorner + new Vector2(balanceFoot.x * dir, balanceFoot.y) * Mathf.Abs(spriteRenderer.transform.lossyScale.y);
        DrawTilted(balanceFrames[frame], at, -tilt * dir, dir < 0);
        StayAwake();
        return true;
    }

    // Ni se duerme ni guarda nada de la animación de quieto mientras hace otra cosa
    private void StayAwake()
    {
        controller.IsAsleep = false;
        idleTimer = 0f;
        idleAnimTimer = 0f;
        wakeTimer = -1f;
        landTimer = 0f;
        lastWalkFrame = -1;
    }

    private void OnDisable()
    {
        HideSlope();
        controller.OnStateChanged -= HandleStateChanged;
        controller.OnWakeRequested -= HandleWakeRequested;
        controller.IsAsleep = false;
        if (respawn != null)
        {
            respawn.OnDied -= HandleDied;
            respawn.OnRespawned -= HandleRespawned;
        }
    }

    private void HandleDied()
    {
        if (respawn.LastDeathCause == DeathCause.Fall && HasFallDeathAnimation)
        {
            deathFrames = fallDeathFrames;
            deathFps = fallDeathFps;
            deathTimer = 0f;
        }
        else if (respawn.LastDeathCause == DeathCause.Spikes && HasSpikeDeathAnimation)
        {
            deathFrames = spikeDeathFrames;
            deathFps = spikeDeathFps;
            deathTimer = 0f;
        }
        else if (respawn.LastDeathCause == DeathCause.Heat && HasFrames(heatDeathFrames))
        {
            deathFrames = heatDeathFrames;
            deathFps = heatDeathFps;
            deathTimer = 0f;
        }
    }

    // Al reaparecer vuelve todo a empezar (quieto, despierto)
    private void HandleRespawned()
    {
        deathTimer = -1f;
        wakeTimer = -1f;
        rescueTimer = -1f;
        idleTimer = 0f;
        idleAnimTimer = 0f;
        sleepLooping = false;
        landTimer = 0f;
        frameTimer = 0f;
        frameIndex = 0;
    }

    // Muerte por caída o por pinchos: una vez y se queda en el último (el esqueleto / el humo).
    // Mantiene hacia dónde miraba; los dibujos miran a la derecha.
    private void UpdateFallDeath(float dt)
    {
        deathTimer += dt;
        int index = Mathf.Min((int)(deathTimer * deathFps), deathFrames.Length - 1);
        spriteRenderer.sprite = deathFrames[index];
        spriteRenderer.flipX = controller.FacingDirection < 0;
        if (canScaleVisual) spriteRenderer.transform.localScale = baseVisualScale;
    }

    // El jugador ha pulsado algo estando dormido: animación de despertar y, mientras dura
    // (más wakeUpCooldown con el sprite de parado), no se puede mover. Así no se desliza.
    private void HandleWakeRequested()
    {
        idleTimer = 0f;
        sleepLooping = false;
        frameTimer = 0f;
        frameIndex = 0;

        float duration = wakeUpCooldown;
        if (HasFrames(wakeUpFrames))
        {
            wakeTimer = 0f;
            duration += wakeUpFrames.Length / wakeUpFps;
        }
        controller.LockMovement(duration);
    }

    private static bool IsAirborne(PlayerState s) => s == PlayerState.Fall || s == PlayerState.WallJump;
    private static bool IsOnGround(PlayerState s) => s == PlayerState.Idle || s == PlayerState.Walk;

    // Al cambiar de estado, la animación empieza desde el primer fotograma
    // (las comprobaciones de abajo dependen de que PlayerController cambie la velocidad ANTES que el estado)
    private void HandleStateChanged(PlayerState previous, PlayerState current)
    {
        // Pasar de WallJump a Fall es seguir en el aire: no reinicia la animación del salto
        if (IsAirborne(current) && IsAirborne(previous))
            return;

        frameTimer = 0f;
        frameIndex = 0;
        wallSlideLooping = false;
        sleepLooping = false;
        idleTimer = 0f;   // cualquier cambio de estado (caminar, saltar...) lo despierta

        if (current == PlayerState.LedgeClimb) ledgeAnimTimer = 0f;
        if (current == PlayerState.LedgeHang)
        {
            ledgeAnimTimer = 0f;
            ledgeFromGround = IsOnGround(previous);   // caminando hasta el borde (si no, saltando)
        }

        if (IsAirborne(current))
        {
            jumpStartedGoingUp = VerticalSpeed() > 0.1f || current == PlayerState.WallJump;
            airFromWallJump = current == PlayerState.WallJump;
        }

        // Aterrizaje: solo si venía del aire
        if (IsOnGround(current) && IsAirborne(previous))
            landTimer = landDuration;
    }

    private float VerticalSpeed() => body != null ? body.linearVelocity.y : 0f;

    private void Update()
    {
        if (spriteRenderer == null) return;
        HideSlope();

        if (deathTimer >= 0f)
        {
            UpdateFallDeath(Time.deltaTime);
            return;
        }

        PlayerState state = controller.CurrentState;

        // Guardando un pingüino en el saco: una vez y vuelve a lo normal (si cae o salta, se corta)
        if (rescueTimer >= 0f)
        {
            int index = (int)(rescueTimer * rescueAnimFps);
            if (!IsOnGround(state) || index >= rescueFrames.Length) rescueTimer = -1f;
            else
            {
                rescueTimer += Time.deltaTime;
                RescueFrame = index + 1;
                spriteRenderer.sprite = rescueFrames[index];
                spriteRenderer.flipX = controller.FacingDirection < 0;
                if (canScaleVisual) spriteRenderer.transform.localScale = baseVisualScale;
                return;
            }
        }

        if (state == PlayerState.LedgeClimb || state == PlayerState.LedgeHang)
        {
            UpdateLedgeSprite(Time.deltaTime);
            return;
        }

        if (UpdateSlope(state, Time.deltaTime) || UpdateBalance(Time.deltaTime)) return;

        if (state != PlayerState.Walk) lastWalkFrame = -1;

        bool onWall = state == PlayerState.WallSlide && (HasFrames(wallGrabFrames) || HasFrames(wallSlideFrames));

        // Time.deltaTime vale 0 con la mochila abierta, así que la animación también se pausa
        float dt = Time.deltaTime;
        Sprite sprite = null;
        showingWallJumpFrame = false;

        // Despertarse: solo en el suelo; si salta o se agarra, mandan esas animaciones
        if (wakeTimer >= 0f && !IsOnGround(state))
            wakeTimer = -1f;

        if (wakeTimer >= 0f)
        {
            wakeTimer += dt;
            int index = (int)(wakeTimer * wakeUpFps);
            if (index < wakeUpFrames.Length) sprite = wakeUpFrames[index];
            else wakeTimer = -1f;
        }

        if (sprite != null)
        {
            // ya está elegido (despertándose)
        }
        else if (onWall)
        {
            sprite = WallSprite(dt);
        }
        else if (IsAirborne(state))
        {
            sprite = AirSprite(dt);
        }
        else if (IsOnGround(state) && landTimer > 0f && landSprite != null)
        {
            landTimer -= dt;
            sprite = landSprite;
        }
        else if (state == PlayerState.Walk && HasFrames(walkFrames))
        {
            sprite = Loop(walkFrames, controller.IsWeakened ? walkFps * Mathf.Max(0.35f, controller.WeakenedSpeed) : walkFps, dt);
            CheckFootstep();
        }
        else if (state == PlayerState.Idle)
        {
            sprite = SleepSprite(dt);   // null mientras no lleva bastante rato quieto
        }

        if (state != PlayerState.Idle || ScientistDialog.Busy)   // no se duerme mientras le habla el cientista
            idleTimer = 0f;

        // Dormido (o durmiéndose): el controlador no se moverá con la primera pulsación
        controller.IsAsleep = state == PlayerState.Idle && wakeTimer < 0f
                              && idleTimer >= secondsToFallAsleep
                              && (HasFrames(fallAsleepFrames) || HasFrames(sleepFrames));

        // Quieto y todavía despierto: respirar en bucle
        if (state == PlayerState.Idle) idleAnimTimer += dt;
        else idleAnimTimer = 0f;
        if (sprite == null && state == PlayerState.Idle)
            sprite = BreatheSprite();

        // Resto de estados (pared sin dibujos...): sprite fijo
        if (sprite == null) sprite = DefaultSprite();

        if (sprite != null) spriteRenderer.sprite = sprite;

        // Tamaño según la animación (el pivote está en los pies o en la pared, así que no se despega)
        if (canScaleVisual)
        {
            float scale = 1f;
            if (showingWallJumpFrame) scale = wallJumpScale;
            else if (onWall) scale = wallGrabScale;
            else if (IsJumpSprite(sprite)) scale = jumpScale;
            spriteRenderer.transform.localScale = baseVisualScale * scale;
        }

        // Los dibujos miran a la derecha: se voltean al mirar a la izquierda.
        // En la pared manda el lado de la pared (el piolet siempre va hacia ella).
        // Los del salto de pared pueden estar dibujados al revés (mirando a la izquierda).
        int facing = VisualFacing(state);
        if (onWall && controller.WallDirection != 0)
            spriteRenderer.flipX = controller.WallDirection < 0;
        else if (showingWallJumpFrame && wallJumpDrawnFacingLeft)
            spriteRenderer.flipX = facing > 0;
        else
            spriteRenderer.flipX = facing < 0;
    }

    // Hacia dónde mira el dibujo (1 = derecha, -1 = izquierda).
    // En el aire manda hacia dónde se mueve de verdad, no la tecla pulsada:
    // así, al saltar de la pared a la derecha con A pulsada, no se voltea al revés.
    // Si casi no se mueve en horizontal, se usa la dirección del PlayerController.
    private int VisualFacing(PlayerState state)
    {
        if (IsAirborne(state) && body != null && Mathf.Abs(body.linearVelocity.x) > airFacingMinSpeed)
            return body.linearVelocity.x > 0f ? 1 : -1;
        return controller.FacingDirection;
    }

    // Borde: colgado (como en la pared) mientras sube el cuerpo, y después pasa por encima.
    // Los dibujos tienen el borde a la derecha: se voltean si está a la izquierda.
    private void UpdateLedgeSprite(float dt)
    {
        Sprite sprite;
        bool hanging = controller.LedgeHanging;

        // Subir desde colgado con dibujos propios (los de agarrarse al revés): repartidos en toda la subida
        if (controller.CurrentState == PlayerState.LedgeClimb && HasFrames(ledgeClimbUpFrames))
        {
            ledgeAnimTimer += dt;
            float duration = Mathf.Max(0.01f, controller.ledgeClimbUpTime + controller.ledgeClimbOverTime);
            int index = Mathf.Min((int)(ledgeAnimTimer / duration * ledgeClimbUpFrames.Length), ledgeClimbUpFrames.Length - 1);
            if (ledgeClimbUpFrames[index] != null) spriteRenderer.sprite = ledgeClimbUpFrames[index];
            if (canScaleVisual) spriteRenderer.transform.localScale = baseVisualScale;
            spriteRenderer.flipX = controller.LedgeDirection > 0;
            controller.IsAsleep = false;
            return;
        }

        // Dibujos propios de agarrarse/colgarse (pared a la izquierda en el dibujo)
        if (hanging && (HasFrames(ledgeGrabFrames) || HasFrames(ledgeHangFrames)))
        {
            ledgeAnimTimer += dt;
            sprite = null;
            int firstGrab = LedgeGrabFirstIndex();
            if (HasFrames(ledgeGrabFrames))
            {
                int index = firstGrab + (int)(ledgeAnimTimer * ledgeGrabFps);
                if (index < ledgeGrabFrames.Length) sprite = ledgeGrabFrames[index];
                else if (!HasFrames(ledgeHangFrames)) sprite = ledgeGrabFrames[ledgeGrabFrames.Length - 1];
            }
            if (sprite == null)
            {
                float grabTime = HasFrames(ledgeGrabFrames) ? (ledgeGrabFrames.Length - firstGrab) / ledgeGrabFps : 0f;
                int h = (int)(Mathf.Max(0f, ledgeAnimTimer - grabTime) * ledgeHangFps) % ledgeHangFrames.Length;
                sprite = ledgeHangFrames[h];
            }
            if (sprite != null) spriteRenderer.sprite = sprite;
            if (canScaleVisual) spriteRenderer.transform.localScale = baseVisualScale;
            spriteRenderer.flipX = controller.LedgeDirection > 0;
            controller.IsAsleep = false;
            return;
        }

        if (hanging)
        {
            sprite = ledgeHangSprite != null ? ledgeHangSprite
                   : HasFrames(wallGrabFrames) ? wallGrabFrames[wallGrabFrames.Length - 1] : null;
            frameTimer = 0f;
        }
        else if (HasFrames(ledgeClimbFrames))
        {
            frameTimer += dt;
            sprite = ledgeClimbFrames[Mathf.Min((int)(frameTimer * ledgeClimbFps), ledgeClimbFrames.Length - 1)];
        }
        else
        {
            sprite = landSprite;
        }

        if (sprite == null) sprite = DefaultSprite();
        if (sprite != null) spriteRenderer.sprite = sprite;

        if (canScaleVisual)
        {
            float scale = hanging ? wallGrabScale : (IsJumpSprite(sprite) ? jumpScale : 1f);
            spriteRenderer.transform.localScale = baseVisualScale * scale;
        }

        spriteRenderer.flipX = controller.LedgeDirection < 0;
        controller.IsAsleep = false;
    }

    // Sprite en la pared: primero clavar el piolet (una vez) y después deslizarse en bucle.
    // Sin dibujos de deslizar, se queda el último de agarrarse.
    private Sprite WallSprite(float dt)
    {
        bool hasGrab = HasFrames(wallGrabFrames);
        bool hasSlide = HasFrames(wallSlideFrames);

        if (hasGrab && !wallSlideLooping)
        {
            frameTimer += dt;
            int index = (int)(frameTimer * wallGrabFps);
            if (index < wallGrabFrames.Length || !hasSlide)
                return wallGrabFrames[Mathf.Min(index, wallGrabFrames.Length - 1)];

            // Acabó el agarre: el bucle de deslizar empieza desde su primer fotograma
            wallSlideLooping = true;
            frameTimer = 0f;
            frameIndex = 0;
            return wallSlideFrames[0];
        }

        return Loop(wallSlideFrames, wallSlideFps, dt);
    }

    // Respirar: idleSequence en bucle (números desde 1). Null si no hay dibujos (se usa idleSprite).
    private Sprite BreatheSprite()
    {
        if (!HasFrames(idleFrames)) return null;
        if (idleSequence == null || idleSequence.Length == 0)
            return idleFrames[(int)(idleAnimTimer * idleFps) % idleFrames.Length];
        int step = (int)(idleAnimTimer * idleFps) % idleSequence.Length;
        int index = Mathf.Clamp(idleSequence[step] - 1, 0, idleFrames.Length - 1);
        return idleFrames[index] != null ? idleFrames[index] : null;
    }

    // Quieto: al pasar secondsToFallAsleep, se duerme (una vez) y después duerme en bucle.
    // Devuelve null mientras todavía no toca (se usa el sprite de quieto).
    private Sprite SleepSprite(float dt)
    {
        bool hasFallAsleep = HasFrames(fallAsleepFrames);
        bool hasSleep = HasFrames(sleepFrames);
        if (!hasFallAsleep && !hasSleep) return null;

        if (idleTimer < secondsToFallAsleep)
        {
            idleTimer += dt;
            if (idleTimer < secondsToFallAsleep) return null;
            frameTimer = 0f;
            frameIndex = 0;
        }

        if (hasFallAsleep && !sleepLooping)
        {
            frameTimer += dt;
            int index = (int)(frameTimer * fallAsleepFps);
            if (index < fallAsleepFrames.Length || !hasSleep)
                return fallAsleepFrames[Mathf.Min(index, fallAsleepFrames.Length - 1)];

            // Ya se durmió: el bucle empieza desde su primer fotograma
            sleepLooping = true;
            frameTimer = 0f;
            frameIndex = 0;
            return sleepFrames[0];
        }

        return Loop(sleepFrames, sleepFps, dt);
    }

    // Sprite en el aire: arranque del salto mientras sube, luego lo alto y la caída
    private Sprite AirSprite(float dt)
    {
        float vy = VerticalSpeed();

        // Salto de pared: impulso y vuelo una vez, y se queda el último.
        // Si al acabar ya cae deprisa, pasa al sprite de caída normal.
        if (airFromWallJump && HasFrames(wallJumpFrames))
        {
            frameTimer += dt;
            int frame = (int)(frameTimer * wallJumpFps);
            bool finished = frame >= wallJumpFrames.Length - 1;
            if (!(finished && vy < -fallSpriteSpeed && fallSprite != null))
            {
                showingWallJumpFrame = true;
                return wallJumpFrames[Mathf.Min(frame, wallJumpFrames.Length - 1)];
            }
        }

        if (vy > 0f && jumpStartedGoingUp && HasFrames(jumpUpFrames))
        {
            // Se reproduce una vez y se queda en el último fotograma
            frameTimer += dt;
            int index = Mathf.Min((int)(frameTimer * jumpUpFps), jumpUpFrames.Length - 1);
            return jumpUpFrames[index];
        }

        if (vy < -fallSpriteSpeed && fallSprite != null) return fallSprite;
        if (apexSprite != null) return apexSprite;
        return fallSprite;
    }

    private Sprite Loop(Sprite[] frames, float fps, float dt)
    {
        frameTimer += dt;
        float frameDuration = 1f / fps;
        while (frameTimer >= frameDuration)
        {
            frameTimer -= frameDuration;
            frameIndex = (frameIndex + 1) % frames.Length;
        }
        return frames[frameIndex];
    }

    private static bool HasFrames(Sprite[] frames) => frames != null && frames.Length > 0;

    // Sprite de quieto: idleSprite o, si no hay, el primero de caminar
    private Sprite DefaultSprite() => idleSprite != null ? idleSprite : (HasFrames(walkFrames) ? walkFrames[0] : null);

    // Primer dibujo de agarrarse al borde: desde el aire se saltan los de resbalar en el suelo
    private int LedgeGrabFirstIndex() =>
        ledgeFromGround || !HasFrames(ledgeGrabFrames) ? 0 : Mathf.Clamp(ledgeGrabFromAirFirstFrame - 1, 0, ledgeGrabFrames.Length - 1);

    // ¿Es uno de los dibujos del salto normal?
    private bool IsJumpSprite(Sprite s)
    {
        if (s == null) return false;
        if (s == apexSprite || s == fallSprite || s == landSprite) return true;
        return HasFrames(jumpUpFrames) && System.Array.IndexOf(jumpUpFrames, s) >= 0;
    }
}
