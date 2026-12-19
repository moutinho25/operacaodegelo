using UnityEngine;
using UnityEngine.UI;

// Nieve cayendo sobre la interfaz (pantalla de inicio). Se mueve aunque el juego esté parado.
// Sin CanvasRenderer, Unity no dibuja nada y tampoco avisa
[RequireComponent(typeof(CanvasRenderer))]
public class SnowOverlay : MaskableGraphic
{
    [Tooltip("Cantidad de copos.")]
    [Range(0, 500)] public int flakes = 120;
    [Tooltip("Opacidad de la nieve.")]
    [Range(0f, 1f)] public float opacity = 0.5f;
    [Tooltip("Tamaño mínimo y máximo de los copos (píxeles de referencia 1920×1080).")]
    public Vector2 size = new Vector2(8f, 24f);
    [Tooltip("Velocidad de caída de los copos pequeños y de los grandes (píxeles por segundo).")]
    public Vector2 fallSpeed = new Vector2(45f, 130f);
    [Tooltip("Cuánto se mecen de lado a lado.")]
    [Min(0f)] public float sway = 25f;

    [Tooltip("Cuánto titila cada mota (0 = nada, 1 = llega a apagarse).")]
    [Range(0f, 1f)] public float twinkle = 0f;

    private Texture2D dot;
    public override Texture mainTexture => dot != null ? dot : base.mainTexture;

    protected override void Awake()
    {
        base.Awake();
        raycastTarget = false;
        dot = MakeDot();
    }

    // Círculo blanco con el borde difuminado (también lo usa DepthDots)
    public static Texture2D MakeDot()
    {
        const int n = 32;
        Texture2D dot = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = new Vector2(x + 0.5f - n / 2f, y + 0.5f - n / 2f).magnitude / (n / 2f);
                dot.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.SmoothStep(1f, 0f, d)));
            }
        dot.Apply();
        return dot;
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (dot != null) Destroy(dot);
    }

    private void Update() => SetVerticesDirty();

    // Número fijo entre 0 y 1 para cada copo
    private static float Rnd(int i, float salt) => Mathf.Repeat(Mathf.Sin(i * 12.9898f + salt) * 43758.547f, 1f);

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        Rect r = rectTransform.rect;
        float time = Time.unscaledTime;
        float margin = size.y + sway;
        for (int i = 0; i < flakes; i++)
        {
            float near = Rnd(i, 1f);   // 0 = lejos (pequeño y lento), 1 = cerca
            float half = Mathf.Lerp(size.x, size.y, near) * 0.5f;
            float y = r.yMax + margin - Mathf.Repeat(Rnd(i, 2f) * (r.height + margin * 2f) + time * Mathf.Lerp(fallSpeed.x, fallSpeed.y, near), r.height + margin * 2f);
            float x = r.xMin + Rnd(i, 3f) * r.width + Mathf.Sin(time * Mathf.Lerp(0.4f, 1f, Rnd(i, 4f)) + i) * sway;
            Color32 c = new Color(color.r, color.g, color.b, color.a * opacity * Mathf.Lerp(0.5f, 1f, Rnd(i, 5f))
                * (1f - twinkle * (0.5f + 0.5f * Mathf.Sin(time * Mathf.Lerp(0.8f, 2.2f, Rnd(i, 6f)) + i * 2f))));

            int v = vh.currentVertCount;
            vh.AddVert(new Vector3(x - half, y - half), c, new Vector2(0f, 0f));
            vh.AddVert(new Vector3(x - half, y + half), c, new Vector2(0f, 1f));
            vh.AddVert(new Vector3(x + half, y + half), c, new Vector2(1f, 1f));
            vh.AddVert(new Vector3(x + half, y - half), c, new Vector2(1f, 0f));
            vh.AddTriangle(v, v + 1, v + 2);
            vh.AddTriangle(v, v + 2, v + 3);
        }
    }
}
