using UnityEngine;

// Partículas del pingüino (solo visual):
//   - Nieve a los pies mientras CAMINA por el suelo.
//   - Escarcha en el lado de la pared mientras se DESLIZA por ella (WALL_SLIDE, Shift).
//   - Golpes de partículas en las acciones (17/12): pisadas, saltar, saltar desde la pared, aterrizar (más cuanto más
//     alto cae), agarrarse a la pared o a un borde, terminar de subir y guardar un pingüino (chispas turquesa).
// Escucha el estado de PlayerController; no cambia nada de la jugabilidad.
// Los ParticleSystem se crean por código al empezar, como objetos aparte (no hijos del jugador), para que
// la escala 0,4 × 0,5 del Jugador no los deforme. Todo se ajusta desde el Inspector (también en Play).
[DefaultExecutionOrder(60)]   // después de mover al jugador y de la sombra
[RequireComponent(typeof(PlayerController))]
public class PlayerParticles : MonoBehaviour
{
    [Header("Aspecto común")]
    [Tooltip("Material de las partículas. Si se deja vacío se usa un material sin luz creado por código.")]
    public Material particleMaterial;
    [Tooltip("Color de la nieve (blanco azulado). La transparencia se va apagando al final de la vida.")]
    public Color color = new Color(0.85f, 0.93f, 1f, 0.85f);
    [Tooltip("Orden de dibujo: el pingüino está en 0, la sombra en −3 y las piezas del nivel entre −6 y −4.")]
    public int sortingOrder = 1;

    [Header("Caminar")]
    public bool walkEnabled = true;
    [Tooltip("Partículas por segundo mientras camina.")]
    [Min(0f)] public float walkRate = 14f;
    [Tooltip("Velocidad horizontal mínima (unidades/s) para que salgan.")]
    [Min(0f)] public float walkMinSpeed = 0.5f;
    [Tooltip("Tamaño mínimo y máximo (unidades).")]
    public Vector2 walkSize = new Vector2(0.03f, 0.07f);
    [Tooltip("Vida mínima y máxima (segundos).")]
    public Vector2 walkLifetime = new Vector2(0.25f, 0.45f);
    [Tooltip("Velocidad hacia atrás (contraria a la marcha) y hacia arriba con la que salen.")]
    public Vector2 walkKick = new Vector2(0.6f, 0.8f);
    [Tooltip("Gravedad de las partículas (1 = la normal).")]
    [Min(0f)] public float walkGravity = 0.6f;

    [Header("Deslizar por la pared")]
    public bool wallEnabled = true;
    [Tooltip("Partículas por segundo mientras se desliza.")]
    [Min(0f)] public float wallRate = 22f;
    [Tooltip("Altura del punto de roce, en fracción del alto del collider desde el centro (0 = centro, 0,5 = arriba del todo). Es donde va el piolet.")]
    [Range(-0.5f, 0.5f)] public float wallContactHeight = 0.25f;
    public Vector2 wallSize = new Vector2(0.025f, 0.06f);
    public Vector2 wallLifetime = new Vector2(0.2f, 0.4f);
    [Tooltip("Velocidad con la que salen: X = separándose de la pared, Y = hacia arriba (se deslizan hacia abajo, así que la escarcha sube).")]
    public Vector2 wallKick = new Vector2(0.5f, 1.0f);
    [Min(0f)] public float wallGravity = 0.4f;

    [Header("Acciones")]
    public bool actionsEnabled = true;
    [Tooltip("Multiplica la cantidad de todas las acciones (2 = el doble, 0 = ninguna).")]
    [Range(0f, 4f)] public float actionAmount = 1f;
    [Tooltip("Partículas en cada pisada.")]
    [Min(0)] public int stepCount = 3;
    [Min(0)] public int jumpCount = 14;
    [Min(0)] public int wallJumpCount = 16;
    [Tooltip("Al aterrizar: mínimo (caída corta) y máximo (caída de landFullHeight o más).")]
    public Vector2 landCount = new Vector2(8f, 36f);
    [Tooltip("Altura de caída (unidades) con la que sale el máximo.")]
    [Min(0.5f)] public float landFullHeight = 5f;
    [Tooltip("Al agarrarse a la pared o a un borde: trocitos de hielo.")]
    [Min(0)] public int grabCount = 12;
    [Tooltip("Al guardar un pingüino: chispas de luz.")]
    [Min(0)] public int rescueCount = 26;
    public Color rescueColor = new Color(0.55f, 1f, 0.9f, 1f);
    public Vector2 actionSize = new Vector2(0.04f, 0.1f);
    public Vector2 actionLifetime = new Vector2(0.3f, 0.65f);
    [Min(0f)] public float actionGravity = 0.5f;

    private PlayerController player;
    private PlayerRespawn respawn;
    private PlayerAnimator animator;
    private Backpack backpack;
    private ParticleSystem actionPs, sparkPs;
    private float ledgeBurstTimer = -1f;   // cuenta atrás hasta que las manos llegan al borde
    private Rigidbody2D rb;
    private Collider2D col;
    private ParticleSystem walkPs, wallPs;
    private ParticleSystem.EmissionModule walkEmission, wallEmission;

    private void Awake()
    {
        player = GetComponent<PlayerController>();
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();

        Material mat = CreateMaterial();
        walkPs = CreateSystem("Partículas caminar", mat);
        wallPs = CreateSystem("Partículas pared", mat);
        walkEmission = walkPs.emission;
        wallEmission = wallPs.emission;

        // Golpes sueltos: la velocidad la lleva cada partícula
        actionPs = CreateSystem("Partículas acciones", mat);
        sparkPs = CreateSystem("Partículas chispas", mat);
        foreach (ParticleSystem ps in new[] { actionPs, sparkPs })
        {
            var vel = ps.velocityOverLifetime;
            vel.enabled = false;
        }
        respawn = GetComponent<PlayerRespawn>();
        animator = GetComponentInChildren<PlayerAnimator>(true);
        backpack = GetComponent<Backpack>();
    }

    private void OnEnable()
    {
        player.OnJumped += HandleJumped;
        player.OnStateChanged += HandleStateChanged;
        if (respawn != null) respawn.OnLanded += HandleLanded;
        if (animator != null) animator.OnFootstep += HandleFootstep;
        if (backpack != null) backpack.OnPenguinAdded += HandlePenguinAdded;
    }

    // ---------- Acciones ----------

    private void HandleFootstep()
    {
        Bounds b = col.bounds;
        Burst(actionPs, stepCount, new Vector2(b.center.x, b.min.y + 0.03f), new Vector2(b.size.x * 0.3f, 0f),
              new Vector2(-player.FacingDirection * 0.5f, 0.7f), 0.4f, color);
    }

    private void HandleJumped()
    {
        Bounds b = col.bounds;
        if (player.CurrentState == PlayerState.WallJump)
        {
            // Sale de la pared, hacia donde salta
            int away = player.FacingDirection;
            Vector2 at = new Vector2(away > 0 ? b.min.x : b.max.x, b.min.y + b.size.y * 0.3f);
            Burst(actionPs, wallJumpCount, at, new Vector2(0f, b.size.y * 0.25f), new Vector2(away * 1.2f, -0.3f), 1.1f, color);
            return;
        }
        // Dos nubes a los lados de los pies
        Vector2 feet = new Vector2(b.center.x, b.min.y + 0.03f);
        Burst(actionPs, jumpCount / 2, feet, new Vector2(b.size.x * 0.3f, 0f), new Vector2(-1.1f, 0.5f), 0.6f, color);
        Burst(actionPs, jumpCount - jumpCount / 2, feet, new Vector2(b.size.x * 0.3f, 0f), new Vector2(1.1f, 0.5f), 0.6f, color);
    }

    private void HandleLanded(float fallen)
    {
        if (fallen < 0.3f) return;
        Bounds b = col.bounds;
        float k = Mathf.Clamp01(fallen / landFullHeight);
        int side = Mathf.RoundToInt(Mathf.Lerp(landCount.x, landCount.y, k) * 0.5f);
        Vector2 feet = new Vector2(b.center.x, b.min.y + 0.03f);
        float push = Mathf.Lerp(0.9f, 2.4f, k), up = Mathf.Lerp(0.5f, 1.3f, k);
        Burst(actionPs, side, feet, new Vector2(b.size.x * 0.4f, 0f), new Vector2(-push, up), push * 0.6f, color);
        Burst(actionPs, side, feet, new Vector2(b.size.x * 0.4f, 0f), new Vector2(push, up), push * 0.6f, color);
    }

    private void HandleStateChanged(PlayerState previous, PlayerState next)
    {
        Bounds b = col.bounds;
        if (next == PlayerState.LedgeHang)
            ledgeBurstTimer = previous == PlayerState.Fall || previous == PlayerState.WallJump ? player.ledgeAirPullTime : player.ledgeDropTime;
        else ledgeBurstTimer = -1f;

        if (next == PlayerState.WallSlide && previous != PlayerState.LedgeHang && player.WallDirection != 0)
        {
            int wall = player.WallDirection;
            Vector2 at = new Vector2(wall > 0 ? b.max.x : b.min.x, b.center.y + b.size.y * wallContactHeight);
            Burst(actionPs, grabCount, at, new Vector2(0f, b.size.y * 0.15f), new Vector2(-wall * 0.8f, 0.5f), 0.8f, color);
        }
        else if (previous == PlayerState.LedgeClimb && next == PlayerState.Idle)
            Burst(actionPs, grabCount / 2, new Vector2(b.center.x, b.min.y + 0.03f), new Vector2(b.size.x * 0.4f, 0f), new Vector2(0f, 0.5f), 0.7f, color);
    }

    private void HandlePenguinAdded(PenguinData penguin)
    {
        if (backpack.Restoring) return;   // al cargar la partida no es un rescate
        Bounds b = col.bounds;
        Burst(sparkPs, rescueCount, b.center, b.size * 0.4f, new Vector2(0f, 0.9f), 1.3f, rescueColor);
    }

    // Suelta partículas de golpe: zona (mitad del ancho y alto), empuje principal y cuánto se abren al azar
    private void Burst(ParticleSystem ps, int amount, Vector2 at, Vector2 area, Vector2 push, float randomPush, Color tint)
    {
        if (!actionsEnabled || !isActiveAndEnabled || ps == null) return;
        int total = Mathf.RoundToInt(amount * actionAmount);
        var main = ps.main;
        main.gravityModifier = ps == sparkPs ? -0.05f : actionGravity;   // las chispas flotan hacia arriba
        ps.GetComponent<ParticleSystemRenderer>().sortingOrder = sortingOrder;
        for (int i = 0; i < total; i++)
        {
            Vector2 p = at + new Vector2(Random.Range(-area.x, area.x), Random.Range(-area.y, area.y));
            Vector2 v = push * Random.Range(0.4f, 1.1f) + Random.insideUnitCircle * randomPush;
            var e = new ParticleSystem.EmitParams
            {
                position = new Vector3(p.x, p.y, 0f),
                velocity = new Vector3(v.x, v.y, 0f),
                startSize = Random.Range(actionSize.x, actionSize.y),
                startLifetime = Random.Range(actionLifetime.x, actionLifetime.y) * (ps == sparkPs ? 1.8f : 1f),
                startColor = tint
            };
            ps.Emit(e, 1);
        }
    }

    private void OnDestroy()
    {
        if (walkPs != null) Destroy(walkPs.gameObject);
        if (wallPs != null) Destroy(wallPs.gameObject);
        if (actionPs != null) Destroy(actionPs.gameObject);
        if (sparkPs != null) Destroy(sparkPs.gameObject);
    }

    private void OnDisable()
    {
        player.OnJumped -= HandleJumped;
        player.OnStateChanged -= HandleStateChanged;
        if (respawn != null) respawn.OnLanded -= HandleLanded;
        if (animator != null) animator.OnFootstep -= HandleFootstep;
        if (backpack != null) backpack.OnPenguinAdded -= HandlePenguinAdded;
        ledgeBurstTimer = -1f;
        if (walkPs != null) walkEmission.rateOverTime = 0f;
        if (wallPs != null) wallEmission.rateOverTime = 0f;
    }

    private void LateUpdate()
    {
        Bounds b = col.bounds;
        Vector2 velocity = rb.linearVelocity;

        // ---- Manos en el borde: cuando acaba de llegar ----
        if (ledgeBurstTimer >= 0f)
        {
            ledgeBurstTimer -= Time.deltaTime;
            if (ledgeBurstTimer < 0f)
            {
                int d = player.LedgeDirection;
                Burst(actionPs, grabCount, new Vector2(d > 0 ? b.max.x : b.min.x, b.max.y - 0.05f), new Vector2(0.08f, 0.04f),
                      new Vector2(-d * 0.5f, 0.6f), 0.7f, color);
            }
        }

        // ---- Caminar: a los pies, solo en el suelo y moviéndose ----
        bool walking = walkEnabled && player.CurrentState == PlayerState.Walk && player.IsGrounded
                       && Mathf.Abs(velocity.x) >= walkMinSpeed;
        // Deslizándose por una rampa: la misma nieve, mucha más
        bool sloping = actionsEnabled && player.OnSteepSlope && player.IsGrounded && Mathf.Abs(velocity.x) >= walkMinSpeed;
        walking |= sloping;
        walkPs.transform.position = new Vector3(b.center.x, b.min.y + 0.02f, 0f);
        if (walking)
        {
            float back = -Mathf.Sign(velocity.x);   // la nieve sale hacia atrás
            ApplyLook(walkPs, walkSize, walkLifetime, walkGravity);
            var vel = walkPs.velocityOverLifetime;
            vel.x = new ParticleSystem.MinMaxCurve(back * walkKick.x * 0.4f, back * walkKick.x);
            vel.y = new ParticleSystem.MinMaxCurve(walkKick.y * 0.4f, walkKick.y);
            vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            var shape = walkPs.shape;
            shape.scale = new Vector3(b.size.x * 0.6f, 0.02f, 0.01f);
        }
        walkEmission.rateOverTime = walking ? (sloping ? walkRate * 3f : walkRate) : 0f;

        // ---- Pared: en el lado de la pared, a la altura del piolet ----
        int wall = player.WallDirection;
        bool sliding = wallEnabled && player.CurrentState == PlayerState.WallSlide && wall != 0
                       && velocity.y < -0.1f;   // solo al bajar (tras un salto de pared puede seguir subiendo un poco)
        if (sliding)
        {
            float x = wall > 0 ? b.max.x : b.min.x;
            wallPs.transform.position = new Vector3(x, b.center.y + b.size.y * wallContactHeight, 0f);
            ApplyLook(wallPs, wallSize, wallLifetime, wallGravity);
            var vel = wallPs.velocityOverLifetime;
            vel.x = new ParticleSystem.MinMaxCurve(-wall * wallKick.x * 0.3f, -wall * wallKick.x);   // se separa de la pared
            vel.y = new ParticleSystem.MinMaxCurve(wallKick.y * 0.4f, wallKick.y);
            vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            var shape = wallPs.shape;
            shape.scale = new Vector3(0.02f, b.size.y * 0.15f, 0.01f);
        }
        wallEmission.rateOverTime = sliding ? wallRate : 0f;
    }

    // Tamaño, vida, gravedad y color (se aplican cada frame para poder ajustarlos en Play)
    private void ApplyLook(ParticleSystem ps, Vector2 size, Vector2 lifetime, float gravity)
    {
        var main = ps.main;
        main.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y);
        main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime.x, lifetime.y);
        main.gravityModifier = gravity;
        main.startColor = color;
        ps.GetComponent<ParticleSystemRenderer>().sortingOrder = sortingOrder;
    }

    private ParticleSystem CreateSystem(string name, Material mat)
    {
        GameObject go = new GameObject(name);
        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.loop = true;
        main.playOnAwake = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;   // la nieve se queda donde cae
        main.scalingMode = ParticleSystemScalingMode.Shape;
        main.startSpeed = 0f;                                         // la velocidad la da velocityOverLifetime
        main.maxParticles = 200;

        var emission = ps.emission;
        emission.rateOverTime = 0f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;

        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.World;

        // Se encogen y se apagan al final
        var sizeOverLife = ps.sizeOverLifetime;
        sizeOverLife.enabled = true;
        sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0.3f));
        var colorOverLife = ps.colorOverLifetime;
        colorOverLife.enabled = true;
        Gradient fade = new Gradient();
        fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                     new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.5f), new GradientAlphaKey(0f, 1f) });
        colorOverLife.color = fade;

        ParticleSystemRenderer psr = go.GetComponent<ParticleSystemRenderer>();
        psr.renderMode = ParticleSystemRenderMode.Billboard;
        psr.sharedMaterial = mat;
        psr.sortingOrder = sortingOrder;

        ps.Play();
        return ps;
    }

    // Material con un punto redondo difuminado
    private Material CreateMaterial()
    {
        Material mat;
        if (particleMaterial != null) mat = new Material(particleMaterial);
        else
        {
            Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            mat = new Material(shader);
        }
        mat.mainTexture = CreateDotTexture();
        return mat;
    }

    private static Texture2D CreateDotTexture()
    {
        const int s = 32;
        Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        Color32[] px = new Color32[s * s];
        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float dx = (x + 0.5f) / s * 2f - 1f, dy = (y + 0.5f) / s * 2f - 1f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01((1f - d) / 0.6f);
                px[y * s + x] = new Color32(255, 255, 255, (byte)(a * a * 255));
            }
        tex.SetPixels32(px);
        tex.Apply();
        return tex;
    }
}
