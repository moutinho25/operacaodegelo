using UnityEngine;
using UnityEngine.SceneManagement;

// Efectos de profundidad (17/12, a petición del usuario). Todo es visual y acompaña a la cámara, así que vale para cualquier nivel:
//  - Niebla: dos bancos azulados entre el fondo y las plataformas, cada uno a su velocidad.
//  - Polvo de hielo: motas a tres distancias.
//  - Rayos de luz: haces suaves que bajan del techo, por detrás de las plataformas.
// Se crea solo en los niveles con jugador. Para ajustarlo en el Inspector: Degelo → Poner efectos de profundidad en el nivel.
[DefaultExecutionOrder(115)]   // después de la cámara
public class DepthEffects : MonoBehaviour
{
    [Header("Niebla")]
    public bool fogEnabled = true;
    public Color fogColor = new Color(0.4f, 0.62f, 0.78f, 0.3f);
    [Tooltip("Velocidad a la que se mueve sola (unidades por segundo).")]
    public float fogSpeed = 0.25f;

    [Header("Polvo de hielo")]
    public bool dustEnabled = true;
    [Range(0, 200)] public int dustCount = 70;
    public Color dustColor = new Color(0.85f, 0.95f, 1f, 0.55f);
    public Vector2 dustSize = new Vector2(0.025f, 0.07f);

    [Header("Rayos de luz")]
    public bool raysEnabled = true;
    public Color raysColor = new Color(0.6f, 0.85f, 1f, 0.28f);
    [Tooltip("Inclinación (grados).")]
    [Range(-45f, 45f)] public float raysAngle = 14f;

    // Orden de dibujo: los fondos llegan hasta −20 y las piezas empiezan en −18. La oscuridad está en 60.
    private const int FogOrder = -19, DustBackOrder = -14, DustOrder = 1, DustFrontOrder = 59;
    private static readonly float[] DustParallax = { 0.4f, 0f, -0.35f };   // lejos, en el nivel, cerca
    private static readonly int[] DustOrders = { DustBackOrder, DustOrder, DustFrontOrder };
    private static readonly Vector2 DustArea = new Vector2(19f, 11f);
    private const float RaySpan = 30f;   // cada cuánto se repiten los rayos

    private Camera cam;
    private Material material;
    private Texture2D dotTexture;
    private Sprite fogSprite, raySprite, dotSprite;
    private SpriteRenderer[] fogA, fogB, rays, dust;
    private float clock;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Register()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (FindAnyObjectByType<PlayerController>(FindObjectsInactive.Include) == null) return;
        if (FindAnyObjectByType<DepthEffects>(FindObjectsInactive.Include) != null) return;
        new GameObject("Efectos de profundidad (auto)").AddComponent<DepthEffects>();
    }

    private void Start()
    {
        cam = Camera.main;
        Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
        if (shader == null) shader = Shader.Find("Sprites/Default");
        if (shader != null) material = new Material(shader);

        // Anchos en el mundo: niebla 16 (1024 px), rayo 2,6 (256 px)
        fogSprite = LoadSprite("Niebla", 64f, new Vector2(0.5f, 0.5f));
        raySprite = LoadSprite("Rayo", 98f, new Vector2(0.5f, 1f));
        dotTexture = LightMotes.MakeGlowTexture();
        dotSprite = Sprite.Create(dotTexture, new Rect(0, 0, dotTexture.width, dotTexture.height), new Vector2(0.5f, 0.5f), dotTexture.width);

        fogA = Make("Niebla lejos", fogSprite, 9, FogOrder);
        fogB = Make("Niebla cerca", fogSprite, 9, FogOrder);
        foreach (SpriteRenderer r in fogB) r.flipY = true;
        rays = Make("Rayo de luz", raySprite, 4, FogOrder);
        dust = Make("Polvo", dotSprite, dustCount, DustOrder);
        for (int i = 0; i < dust.Length; i++) dust[i].sortingOrder = DustOrders[i % 3];
    }

    private static Sprite LoadSprite(string name, float ppu, Vector2 pivot)
    {
        Texture2D tex = Resources.Load<Texture2D>("Profundidad/" + name);
        if (tex == null) { Debug.LogWarning("DepthEffects: falta Resources/Profundidad/" + name); return null; }
        return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), pivot, ppu, 0, SpriteMeshType.FullRect);
    }

    private SpriteRenderer[] Make(string objectName, Sprite sprite, int count, int order)
    {
        if (sprite == null) count = 0;
        var list = new SpriteRenderer[count];
        for (int i = 0; i < count; i++)
        {
            var go = new GameObject(objectName);
            go.transform.SetParent(transform, false);
            list[i] = go.AddComponent<SpriteRenderer>();
            list[i].sprite = sprite;
            list[i].sortingOrder = order;
            if (material != null) list[i].sharedMaterial = material;
        }
        return list;
    }

    private void LateUpdate()
    {
        if (cam == null || dust == null) return;
        clock += Time.deltaTime;
        Vector2 eye = cam.transform.position;
        float halfH = cam.orthographicSize;

        UpdateFog(fogA, eye, 0.55f, 1f, fogSpeed, 0.7f);
        UpdateFog(fogB, eye, 0.3f, 1.35f, -fogSpeed * 1.6f, 1f);
        UpdateRays(eye, halfH);
        UpdateDust(eye);
    }

    private void UpdateFog(SpriteRenderer[] layer, Vector2 eye, float parallax, float scale, float speed, float strength)
    {
        for (int i = 0; i < layer.Length; i++)
        {
            layer[i].enabled = fogEnabled;
            if (!fogEnabled) continue;
            Vector2 size = (Vector2)fogSprite.bounds.size * scale;
            float x = Mathf.Repeat(clock * speed - eye.x * (1f - parallax), size.x) + (i % 3 - 1.5f) * size.x;
            float y = Mathf.Repeat(-eye.y * (1f - parallax), size.y) + (i / 3 - 1.5f) * size.y;
            Transform t = layer[i].transform;
            t.position = new Vector3(eye.x + x, eye.y + y, 0f);
            t.localScale = new Vector3(scale, scale, 1f);
            Color c = fogColor;
            c.a *= strength * (0.85f + 0.15f * Mathf.Sin(clock * 0.4f + parallax * 9f));
            layer[i].color = c;
        }
    }

    private void UpdateRays(Vector2 eye, float halfH)
    {
        for (int i = 0; i < rays.Length; i++)
        {
            rays[i].enabled = raysEnabled;
            if (!raysEnabled) continue;
            float home = (i + 0.6f * LightMotes.Rand(i, 11)) * RaySpan / rays.Length;
            float x = Mathf.Repeat(home - eye.x * 0.45f, RaySpan) - RaySpan * 0.5f;
            Transform t = rays[i].transform;
            t.position = new Vector3(eye.x + x, eye.y + halfH + 0.6f, 0f);
            t.rotation = Quaternion.Euler(0f, 0f, raysAngle);
            float width = Mathf.Lerp(0.7f, 1.3f, LightMotes.Rand(i, 12));
            t.localScale = new Vector3(width, 1.15f, 1f);
            Color c = raysColor;
            c.a *= 0.75f + 0.25f * Mathf.Sin(clock * 0.5f + i * 2.1f);
            rays[i].color = c;
        }
    }

    private void UpdateDust(Vector2 eye)
    {
        for (int i = 0; i < dust.Length; i++)
        {
            dust[i].enabled = dustEnabled;
            if (!dustEnabled) continue;
            int depth = i % 3;
            float near = 1f - DustParallax[depth];   // 0,6 lejos · 1 en el nivel · 1,35 cerca
            float sway = LightMotes.Rand(i, 23) * 6.283f;
            float x = LightMotes.Rand(i, 21) * DustArea.x + clock * 0.06f * near + 0.25f * Mathf.Sin(clock * 0.5f + sway) - eye.x * near;
            float y = LightMotes.Rand(i, 22) * DustArea.y - clock * Mathf.Lerp(0.08f, 0.22f, LightMotes.Rand(i, 24)) * near - eye.y * near;
            x = Mathf.Repeat(x, DustArea.x) - DustArea.x * 0.5f;
            y = Mathf.Repeat(y, DustArea.y) - DustArea.y * 0.5f;
            Transform t = dust[i].transform;
            t.position = new Vector3(eye.x + x, eye.y + y, 0f);
            t.localScale = Vector3.one * Mathf.Lerp(dustSize.x, dustSize.y, LightMotes.Rand(i, 25)) * near;
            Color c = dustColor;
            c.a *= 0.6f + 0.4f * Mathf.Sin(clock * 1.3f + sway);
            dust[i].color = c;
        }
    }

    private void OnDestroy()
    {
        foreach (Sprite s in new[] { fogSprite, raySprite, dotSprite }) if (s != null) Destroy(s);
        if (dotTexture != null) Destroy(dotTexture);
        if (material != null) Destroy(material);
    }
}