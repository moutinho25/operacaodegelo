using UnityEngine;
using UnityEngine.SceneManagement;

// Lucecitas del fondo del Nivel 1 (16/12): puntos de luz turquesa, como los del dibujo, que revolotean en grupos
// como mosquitas. El movimiento es un bucle perfecto (cada loopSeconds vuelve a empezar sin salto).
// Los grupos se reparten alrededor de la cámara y los que salen por un lado entran por el otro, así siempre hay.
// Solo es visual. En el Nivel 1 se crea solo al dar a Play; para ajustarlo en el Inspector:
// Degelo → Poner luces mosquita en el nivel.
[DefaultExecutionOrder(110)]   // después de la cámara y del parallax
public class LightMotes : MonoBehaviour
{
    private const string AutoScene = "Nivel1";

    [Header("Cantidad")]
    [Tooltip("Grupos de mosquitas repartidos alrededor de la cámara.")]
    [Range(1, 40)] public int swarms = 10;
    [Tooltip("Luces en cada grupo.")]
    [Range(1, 20)] public int motesPerSwarm = 6;

    [Header("Aspecto")]
    [Tooltip("Las luces toman un color entre estos dos (turquesa y azul, como los puntos del dibujo).")]
    public Color colorA = new Color(0.45f, 1f, 0.92f);
    public Color colorB = new Color(0.5f, 0.8f, 1f);
    [Tooltip("Tamaño mínimo y máximo, con su halo (unidades; el pingüino mide alrededor de 1).")]
    public Vector2 size = new Vector2(0.08f, 0.2f);
    [Tooltip("Opacidad máxima.")]
    [Range(0f, 1f)] public float opacity = 0.85f;
    [Tooltip("Cuánto se apagan al parpadear (0 = no parpadean).")]
    [Range(0f, 1f)] public float twinkle = 0.7f;
    [Tooltip("Orden de dibujo: las cuevas del fondo están en −20 y las piezas jugables desde −6.")]
    public int sortingOrder = -15;

    [Header("Movimiento (en bucle)")]
    [Tooltip("Segundos que dura el bucle. Menos = más rápidas.")]
    [Min(1f)] public float loopSeconds = 16f;
    [Tooltip("Cuánto se pasea el grupo entero (unidades).")]
    [Min(0f)] public float swarmWander = 0.8f;
    [Tooltip("Cuánto se separa cada luz del centro de su grupo (unidades).")]
    [Min(0f)] public float moteRadius = 0.55f;
    [Tooltip("Parallax, como el de las cuevas del fondo (0 = pegadas al nivel, 1 = pegadas a la cámara).")]
    [Range(0f, 1f)] public float parallax = 0.3f;
    [Tooltip("Zona alrededor de la cámara donde se reparten. Tiene que ser más grande que lo que se ve.")]
    public Vector2 area = new Vector2(17f, 11f);

    private Transform[] motes;
    private SpriteRenderer[] renderers;
    private Vector2[] homes;         // centro de cada grupo
    private Camera cam;
    private Texture2D texture;
    private Material material;
    private float clock;
    private float[] visible;         // 1 = a la vista, 0 = detrás de una pared
    private int wallMask;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Register()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != AutoScene || FindAnyObjectByType<LightMotes>(FindObjectsInactive.Include) != null) return;
        new GameObject("Luces mosquita (auto)").AddComponent<LightMotes>();
    }

    private void Start()
    {
        cam = Camera.main;
        PlayerController player = FindAnyObjectByType<PlayerController>();
        if (player != null) wallMask = player.solidLayers;
        Build();
    }

    private void Build()
    {
        texture = MakeGlowTexture();
        Sprite sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), texture.width);
        Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
        if (shader == null) shader = Shader.Find("Sprites/Default");
        if (shader != null) material = new Material(shader);

        homes = new Vector2[swarms];
        for (int s = 0; s < swarms; s++)
        {
            // Repartidos sin amontonarse (secuencia de Halton)
            homes[s] = new Vector2(Halton(s + 1, 2) * area.x, Halton(s + 1, 3) * area.y);
        }

        int total = swarms * motesPerSwarm;
        motes = new Transform[total];
        renderers = new SpriteRenderer[total];
        visible = new float[total];
        for (int i = 0; i < total; i++)
        {
            var go = new GameObject("Luz");
            go.transform.SetParent(transform, false);
            go.transform.localScale = Vector3.one * Mathf.Lerp(size.x, size.y, Rand(i, 1));
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            if (material != null) sr.sharedMaterial = material;
            sr.sortingOrder = sortingOrder;
            motes[i] = go.transform;
            renderers[i] = sr;
        }
    }

    private void LateUpdate()
    {
        if (cam == null || motes == null || area.x <= 0f || area.y <= 0f) return;

        clock = Mathf.Repeat(clock + Time.deltaTime / loopSeconds, 1f);
        float turn = clock * Mathf.PI * 2f;
        Vector2 eye = cam.transform.position;
        Vector2 scroll = eye * (1f - parallax);   // lo que el grupo se desplaza en pantalla al mover la cámara

        // Con la oscuridad puesta se dibujan encima de ella (si no, casi no se verían) y se apagan al pasar por una pared
        bool dark = PlayerFireflies.DarknessActive;
        int order = dark ? PlayerFireflies.MoteOrder : sortingOrder;

        for (int i = 0; i < motes.Length; i++)
        {
            int s = i / motesPerSwarm;
            Vector2 p = homes[s] - scroll;
            p = new Vector2(Mathf.Repeat(p.x, area.x) - area.x * 0.5f, Mathf.Repeat(p.y, area.y) - area.y * 0.5f);

            // Paseo lento del grupo + revoloteo rápido de cada luz. Todas las vueltas son enteras: el bucle no salta
            p += swarmWander * Wave(turn, s + 1000, 1, 2);
            p += moteRadius * (0.65f * Wave(turn, i, 2, 4) + 0.35f * Wave(turn, i + 500, 5, 9));
            motes[i].position = new Vector3(eye.x + p.x, eye.y + p.y, 0f);

            float blink = 0.5f + 0.5f * Mathf.Sin(turn * (3 + (int)(Rand(i, 2) * 5f)) + Rand(i, 3) * 6.283f);
            Color c = Color.Lerp(colorA, colorB, Rand(i, 4));
            bool hidden = dark && Physics2D.OverlapPoint(motes[i].position, wallMask);
            visible[i] = Mathf.MoveTowards(visible[i], hidden ? 0f : 1f, Time.deltaTime * 5f);
            c.a = opacity * (1f - twinkle * blink) * visible[i];
            renderers[i].sortingOrder = order;
            renderers[i].color = c;
        }
    }

    // Vaivén en X e Y con un número entero de vueltas por bucle (entre min y max) y un desfase propio
    internal static Vector2 Wave(float turn, int seed, int min, int max)
    {
        int range = max - min + 1;
        int kx = min + (int)(Rand(seed, 5) * range), ky = min + (int)(Rand(seed, 6) * range);
        float dir = Rand(seed, 7) < 0.5f ? -1f : 1f;
        return new Vector2(Mathf.Sin(dir * turn * kx + Rand(seed, 8) * 6.283f), Mathf.Sin(turn * ky + Rand(seed, 9) * 6.283f));
    }

    // Número fijo entre 0 y 1 (siempre el mismo para la misma luz)
    internal static float Rand(int seed, int channel)
    {
        float v = Mathf.Sin(seed * 12.9898f + channel * 78.233f) * 43758.5453f;
        return Mathf.Clamp(v - Mathf.Floor(v), 0f, 0.9999f);
    }

    private static float Halton(int index, int b)
    {
        float f = 1f, r = 0f;
        for (; index > 0; index /= b) { f /= b; r += f * (index % b); }
        return r;
    }

    // Punto de luz: centro casi blanco y halo suave
    internal static Texture2D MakeGlowTexture()
    {
        const int n = 64;
        var texture = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "Luz mosquita" };
        var px = new Color32[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = Mathf.Clamp01(new Vector2((x + 0.5f) / n * 2f - 1f, (y + 0.5f) / n * 2f - 1f).magnitude);
                float core = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.36f, 0.2f, d));
                float halo = (1f - d) * (1f - d) * 0.6f;
                px[y * n + x] = new Color32(255, 255, 255, (byte)(Mathf.Max(core, halo) * 255f));
            }
        texture.SetPixels32(px);
        texture.Apply();
        return texture;
    }

    private void OnDestroy()
    {
        if (texture != null) Destroy(texture);
        if (material != null) Destroy(material);
    }
}