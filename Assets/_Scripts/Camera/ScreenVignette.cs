using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Viñeta (17/12): oscurece un poco los bordes y las esquinas de la pantalla para dar profundidad.
// Va por encima del juego y por debajo de la interfaz. Se crea sola en los niveles con jugador.
// Para ajustarla en el Inspector: Degelo → Poner viñeta en el nivel.
public class ScreenVignette : MonoBehaviour
{
    public Color color = new Color(0f, 0.01f, 0.04f);
    [Tooltip("Cuánto se oscurecen las esquinas (0 = nada, 1 = del todo).")]
    [Range(0f, 1f)] public float strength = 0.6f;
    [Tooltip("Dónde empieza a oscurecer: 0 = desde el centro, 1 = solo en el borde.")]
    [Range(0f, 0.95f)] public float start = 0.4f;

    private Texture2D texture;
    private RawImage image;
    private float builtStart = -1f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Register()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (FindAnyObjectByType<PlayerController>(FindObjectsInactive.Include) == null) return;
        if (FindAnyObjectByType<ScreenVignette>(FindObjectsInactive.Include) != null) return;
        new GameObject("Viñeta (auto)").AddComponent<ScreenVignette>();
    }

    private void Awake()
    {
        var canvasObject = new GameObject("Canvas viñeta");
        canvasObject.transform.SetParent(transform, false);
        var canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = -5;   // encima del mareo por calor (−10), debajo del HUD (0)

        image = new GameObject("Viñeta", typeof(RectTransform)).AddComponent<RawImage>();
        image.transform.SetParent(canvasObject.transform, false);
        image.rectTransform.anchorMin = Vector2.zero;
        image.rectTransform.anchorMax = Vector2.one;
        image.rectTransform.offsetMin = image.rectTransform.offsetMax = Vector2.zero;
        image.raycastTarget = false;
    }

    private void OnEnable() { if (image != null) image.enabled = true; }
    private void OnDisable() { if (image != null) image.enabled = false; }

    private void Update()
    {
        if (!Mathf.Approximately(builtStart, start)) Build();
        image.color = new Color(color.r, color.g, color.b, strength);
    }

    private void Build()
    {
        const int n = 256;
        builtStart = start;
        if (texture == null) texture = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "Viñeta" };
        var px = new Color32[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                // 0 en el centro, 1 en las esquinas; al estirarse a la pantalla queda ovalada
                float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f;
                float d = Mathf.Sqrt((u * u + v * v) * 0.5f);
                float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(start, 1f, d));
                px[y * n + x] = new Color32(255, 255, 255, (byte)Mathf.Clamp(a * 255f + Random.value, 0f, 255f));
            }
        texture.SetPixels32(px);
        texture.Apply();
        image.texture = texture;
    }

    private void OnDestroy()
    {
        if (texture != null) Destroy(texture);
    }
}