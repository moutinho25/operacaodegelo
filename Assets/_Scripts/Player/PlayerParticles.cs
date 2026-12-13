using UnityEngine;

// Partículas del pingüino (solo visual):
//   - Nieve a los pies mientras CAMINA por el suelo.
//   - Escarcha en el lado de la pared mientras se DESLIZA por ella (WALL_SLIDE, Shift).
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

    private PlayerController player;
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
    }

    private void OnDestroy()
    {
        if (walkPs != null) Destroy(walkPs.gameObject);
        if (wallPs != null) Destroy(wallPs.gameObject);
    }

    private void OnDisable()
    {
        if (walkPs != null) walkEmission.rateOverTime = 0f;
        if (wallPs != null) wallEmission.rateOverTime = 0f;
    }

    private void LateUpdate()
    {
        Bounds b = col.bounds;
        Vector2 velocity = rb.linearVelocity;

        // ---- Caminar: a los pies, solo en el suelo y moviéndose ----
        bool walking = walkEnabled && player.CurrentState == PlayerState.Walk && player.IsGrounded
                       && Mathf.Abs(velocity.x) >= walkMinSpeed;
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
        walkEmission.rateOverTime = walking ? walkRate : 0f;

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
