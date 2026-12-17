using UnityEngine;
using UnityEngine.SceneManagement;

// Disimula las barras negras de los lados del mapa (17/12): un degradado sale de cada "pared" negra hacia dentro del nivel,
// por detrás del jugador. Busca solo las paredes (objetos "pared..." de color negro, altos y estrechos).
// Se crea solo. Para ajustarlo: Degelo → Poner degradado en las paredes negras.
public class WallFade : MonoBehaviour
{
    [Tooltip("Cuánto entra el degradado en el nivel (unidades; la pantalla mide unas 10 de ancho).")]
    [Min(0.1f)] public float fadeWidth = 4.5f;
    [Tooltip("Oscuridad junto a la barra (1 = igual de negro, no se nota dónde empieza).")]
    [Range(0f, 1f)] public float strength = 1f;
    [Tooltip("Orden de dibujo: −1 = encima del escenario y del resplandor del jugador (para que la luz no lo borre) y detrás del pingüino.")]
    public int drawOrder = -1;

    private Texture2D texture;
    private Sprite sprite;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Register()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (FindAnyObjectByType<PlayerController>(FindObjectsInactive.Include) == null) return;
        if (FindAnyObjectByType<WallFade>(FindObjectsInactive.Include) != null) return;
        new GameObject("Degradado de paredes (auto)").AddComponent<WallFade>();
    }

    private void Start()
    {
        var player = FindAnyObjectByType<PlayerController>(FindObjectsInactive.Include);
        if (player == null) return;

        // De opaco (izquierda) a transparente (derecha): un trocito negro del todo y luego se va suave
        const int n = 256;
        texture = new Texture2D(n, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "Degradado" };
        var px = new Color[n];
        for (int i = 0; i < n; i++) px[i] = new Color(1f, 1f, 1f, 1f - Mathf.SmoothStep(0f, 1f, (i / (n - 1f) - 0.12f) / 0.88f));
        texture.SetPixels(px);
        texture.Apply();
        sprite = Sprite.Create(texture, new Rect(0, 0, n, 1), new Vector2(0.5f, 0.5f), 1f, 0, SpriteMeshType.FullRect);

        foreach (SpriteRenderer wall in FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Exclude))
        {
            if (!wall.enabled || !wall.name.StartsWith("pared") || wall.color.maxColorComponent > 0.05f) continue;
            Bounds b = wall.bounds;
            if (b.size.y < b.size.x * 2f) continue;

            bool onLeft = b.center.x < player.transform.position.x;
            const float overlap = 0.05f;   // se mete un poco en la barra, para que no quede una rendija
            float x = onLeft ? b.max.x + fadeWidth * 0.5f - overlap : b.min.x - fadeWidth * 0.5f + overlap;

            var go = new GameObject("Degradado " + wall.name);
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(x, b.center.y, 0f);
            go.transform.localScale = new Vector3(fadeWidth / n, b.size.y, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.flipX = !onLeft;
            sr.color = new Color(wall.color.r, wall.color.g, wall.color.b, strength);
            sr.sharedMaterial = wall.sharedMaterial;
            sr.sortingLayerID = wall.sortingLayerID;
            sr.sortingOrder = drawOrder;
        }
    }

    private void OnDestroy()
    {
        if (sprite != null) Destroy(sprite);
        if (texture != null) Destroy(texture);
    }
}