using UnityEngine;
using UnityEngine.SceneManagement;

// Oscuridad del mapa y mosquitas de luz que acompañan al protagonista (17/12, a petición del usuario).
//  - Todo el nivel se ve oscuro menos un círculo suave alrededor de las mosquitas.
//  - Las mosquitas revolotean en bucle cerca del pingüino, lo siguen con un poco de retraso y se adelantan
//    hacia donde mira, para alumbrar el camino.
// Solo es visual: no cambia nada del juego. La interfaz no se oscurece.
// Se crea solo en los niveles con jugador. Para ajustarlo en el Inspector: Degelo → Poner mosquitas del jugador en el nivel.
[DefaultExecutionOrder(120)]   // después del jugador, la cámara y el parallax
public class PlayerFireflies : MonoBehaviour
{
    // Oscuridad por delante del escenario, por detrás del aviso "[E]" (100). Las mosquitas del jugador van justo detrás
    // de su dibujo; MoteOrder es el de las lucecitas del fondo (LightMotes), encima de la oscuridad
    private const int DarknessOrder = 60;
    public const int MoteOrder = 61;

    // true mientras hay oscuridad en el nivel (lo mira LightMotes)
    public static bool DarknessActive { get; private set; }

    [Header("Oscuridad")]
    [Tooltip("Cuánto se oscurece el resto del mapa (0 = nada, 1 = negro del todo).")]
    [Range(0f, 1f)] public float darkness = 0.75f;
    public Color darkColor = new Color(0.01f, 0.02f, 0.06f);

    [Header("Luz")]
    [Tooltip("Radio que se ve claro del todo (unidades; la pantalla mide unas 6 de alto).")]
    [Min(0f)] public float clearRadius = 0.6f;
    [Tooltip("Radio hasta donde llega la luz, apagándose poco a poco.")]
    [Min(0.1f)] public float lightRadius = 4.3f;
    [Tooltip("Cuánto tiembla el tamaño de la luz (0 = nada).")]
    [Range(0f, 0.3f)] public float flicker = 0.05f;
    [Tooltip("Color del resplandor sobre lo iluminado. La transparencia es su fuerza.")]
    public Color glowColor = new Color(0.45f, 0.95f, 0.9f, 0.1f);

    [Header("Mosquitas")]
    [Range(1, 30)] public int count = 8;
    public Color colorA = new Color(0.55f, 1f, 0.9f);
    public Color colorB = new Color(0.8f, 1f, 0.75f);
    [Tooltip("Tamaño mínimo y máximo, con su halo (unidades).")]
    public Vector2 size = new Vector2(0.1f, 0.2f);
    [Tooltip("Cuánto se separan del centro del grupo (horizontal y vertical).")]
    public Vector2 spread = new Vector2(0.9f, 0.6f);
    [Tooltip("Segundos que dura el bucle del revoloteo. Menos = más rápidas.")]
    [Min(1f)] public float loopSeconds = 9f;

    [Header("Seguir al pingüino")]
    [Tooltip("Cuánto se adelantan hacia donde mira (unidades).")]
    [Min(0f)] public float lookAhead = 0.6f;
    [Tooltip("Altura del grupo sobre el centro del pingüino.")]
    public float height = 0.35f;
    [Tooltip("Segundos de retraso al seguirlo.")]
    [Min(0f)] public float followTime = 0.25f;

    private PlayerController player;
    private Collider2D playerCollider;
    private Transform[] motes;
    private SpriteRenderer[] moteRenderers;
    private Vector2[] motePositions;
    private SpriteRenderer dark, glow;
    private Texture2D darkTexture, glowTexture, softTexture;
    private Material material;
    private Vector2 center, velocity;
    private float clock;
    private float builtClear = -1f, builtLight = -1f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Register()
    {
        DarknessActive = false;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (FindAnyObjectByType<PlayerController>(FindObjectsInactive.Include) == null) return;
        if (FindAnyObjectByType<PlayerFireflies>(FindObjectsInactive.Include) != null) return;
        new GameObject("Mosquitas del jugador (auto)").AddComponent<PlayerFireflies>();
    }

    private void OnEnable() => DarknessActive = darkness > 0f;
    private void OnDisable() => DarknessActive = false;

    private void Start()
    {
        player = FindAnyObjectByType<PlayerController>(FindObjectsInactive.Include);
        if (player == null) { enabled = false; return; }
        playerCollider = player.GetComponent<Collider2D>();

        Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
        if (shader == null) shader = Shader.Find("Sprites/Default");
        if (shader != null) material = new Material(shader);

        glowTexture = LightMotes.MakeGlowTexture();
        Sprite moteSprite = Sprite.Create(glowTexture, new Rect(0, 0, glowTexture.width, glowTexture.height), new Vector2(0.5f, 0.5f), glowTexture.width);

        // Detrás del pingüino: un puesto menos que su dibujo
        PlayerAnimator anim = player.GetComponentInChildren<PlayerAnimator>(true);
        SpriteRenderer body = anim != null && anim.spriteRenderer != null ? anim.spriteRenderer : player.GetComponentInChildren<SpriteRenderer>(true);
        int behind = (body != null ? body.sortingOrder : 0) - 1;

        dark = MakeRenderer("Oscuridad", null, DarknessOrder);
        BuildDarkness();
        glow = MakeRenderer("Resplandor", MakeSoftSprite(), behind - 1);   // por detrás del degradado de las paredes (WallFade): si no, lo aclara

        motes = new Transform[count];
        moteRenderers = new SpriteRenderer[count];
        motePositions = new Vector2[count];
        center = Target();
        for (int i = 0; i < count; i++)
        {
            moteRenderers[i] = MakeRenderer("Mosquita", moteSprite, behind);
            motes[i] = moteRenderers[i].transform;
            motes[i].localScale = Vector3.one * Mathf.Lerp(size.x, size.y, LightMotes.Rand(i, 1));
            motePositions[i] = center;
        }
    }

    private SpriteRenderer MakeRenderer(string objectName, Sprite sprite, int order)
    {
        var go = new GameObject(objectName);
        go.transform.SetParent(transform, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = order;
        if (material != null) sr.sharedMaterial = material;
        return sr;
    }

    private Vector2 Target()
    {
        Vector2 body = playerCollider != null && playerCollider.enabled
            ? (Vector2)playerCollider.bounds.center : (Vector2)player.transform.position;
        return body + new Vector2(player.FacingDirection * lookAhead, height);
    }

    private void LateUpdate()
    {
        if (player == null || motes == null) return;
        DarknessActive = darkness > 0f;
        if (!Mathf.Approximately(builtClear, clearRadius) || !Mathf.Approximately(builtLight, lightRadius)) BuildDarkness();

        float dt = Time.deltaTime;
        Vector2 target = Target();
        if ((target - center).sqrMagnitude > 36f)
        {
            // Reapareció lejos: van con él de golpe
            center = target;
            velocity = Vector2.zero;
            for (int i = 0; i < motePositions.Length; i++) motePositions[i] = target;
        }
        else if (dt > 0f) center = Vector2.SmoothDamp(center, target, ref velocity, followTime, Mathf.Infinity, dt);

        clock = Mathf.Repeat(clock + dt / loopSeconds, 1f);
        float turn = clock * Mathf.PI * 2f;
        for (int i = 0; i < motes.Length; i++)
        {
            // Vueltas enteras: el bucle no salta. Cada una reacciona a su ritmo, así el grupo se estira al correr
            Vector2 offset = 0.7f * LightMotes.Wave(turn, i + 40, 1, 3) + 0.3f * LightMotes.Wave(turn, i + 540, 4, 7);
            Vector2 goal = center + Vector2.Scale(offset, spread);
            motePositions[i] = Vector2.Lerp(motePositions[i], goal, 1f - Mathf.Exp(-dt * Mathf.Lerp(5f, 14f, LightMotes.Rand(i, 2))));
            motes[i].position = motePositions[i];

            float blink = 0.5f + 0.5f * Mathf.Sin(turn * (3 + i % 5) + LightMotes.Rand(i, 3) * 6.283f);
            Color c = Color.Lerp(colorA, colorB, LightMotes.Rand(i, 4));
            c.a = Mathf.Lerp(0.55f, 1f, blink);
            moteRenderers[i].color = c;
        }

        float pulse = 1f + flicker * (0.6f * Mathf.Sin(turn * 5f) + 0.4f * Mathf.Sin(turn * 11f + 1.3f));
        dark.transform.position = center;
        dark.transform.localScale = new Vector3(pulse, pulse, 1f);
        dark.color = new Color(darkColor.r, darkColor.g, darkColor.b, darkness);
        glow.transform.position = center;
        glow.transform.localScale = Vector3.one * lightRadius * 1.6f * pulse;
        glow.color = glowColor;
    }

    // Cuadro enorme y opaco con un agujero suave en el centro (80 unidades: tapa la pantalla aunque la cámara se aleje)
    private void BuildDarkness()
    {
        const int n = 1024;
        const float world = 80f;
        builtClear = clearRadius;
        builtLight = lightRadius;
        float inner = Mathf.Min(clearRadius, lightRadius - 0.05f), outer = lightRadius;

        if (darkTexture == null) darkTexture = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "Oscuridad" };
        var px = new Color32[n * n];
        var solid = new Color32(255, 255, 255, 255);
        float unit = world / n;
        for (int y = 0; y < n; y++)
        {
            float dy = (y + 0.5f - n * 0.5f) * unit;
            for (int x = 0; x < n; x++)
            {
                float dx = (x + 0.5f - n * 0.5f) * unit;
                float sq = dx * dx + dy * dy;
                if (sq >= outer * outer) { px[y * n + x] = solid; continue; }
                // Degradado muy suave (arranca y termina sin borde) con un poco de grano para que no salgan anillos
                float t = Mathf.InverseLerp(inner, outer, Mathf.Sqrt(sq));
                float a = t * t * t * (t * (t * 6f - 15f) + 10f);
                px[y * n + x] = new Color32(255, 255, 255, (byte)Mathf.Clamp(a * 255f + Random.value, 0f, 255f));
            }
        }
        darkTexture.SetPixels32(px);
        darkTexture.Apply();
        if (dark.sprite == null)
            dark.sprite = Sprite.Create(darkTexture, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n / world, 0, SpriteMeshType.FullRect);
    }

    // Mancha de luz sin centro marcado: se apaga poco a poco hasta el borde
    private Sprite MakeSoftSprite()
    {
        const int n = 128;
        softTexture = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "Resplandor" };
        var px = new Color32[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = new Vector2((x + 0.5f) / n * 2f - 1f, (y + 0.5f) / n * 2f - 1f).magnitude;
                px[y * n + x] = new Color32(255, 255, 255, (byte)(Mathf.SmoothStep(1f, 0f, d) * 255f));
            }
        softTexture.SetPixels32(px);
        softTexture.Apply();
        return Sprite.Create(softTexture, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
    }

    private void OnDestroy()
    {
        if (darkTexture != null) Destroy(darkTexture);
        if (glowTexture != null) Destroy(glowTexture);
        if (softTexture != null) Destroy(softTexture);
        if (material != null) Destroy(material);
    }
}