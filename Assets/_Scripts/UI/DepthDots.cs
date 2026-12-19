using UnityEngine;
using UnityEngine.UI;

// Carril vertical de puntitos de la pantalla de profundidad (DepthScreen): se encienden de arriba abajo
// según Progress y por la parte ya encendida bajan puntitos brillantes hasta el último. Tiempo sin escalar.
[RequireComponent(typeof(CanvasRenderer))]
public class DepthDots : MaskableGraphic
{
    [Min(2)] public int dots = 25;
    public float dotSize = 13f;
    public Color offColor = new Color(0.45f, 0.6f, 0.75f, 0.28f);
    public Color topColor = new Color(0.65f, 0.92f, 1f);
    public Color bottomColor = new Color(0.78f, 0.42f, 1f);   // más hondo = más morado
    [Tooltip("Puntitos que bajan a la vez y lo que tardan en recorrer el carril entero.")]
    [Min(0)] public int runners = 6;
    [Min(0.1f)] public float runnerTime = 1.6f;

    public float Progress { get; set; }   // 0 = arriba, 1 = abajo

    private Texture2D dot;
    public override Texture mainTexture => dot != null ? dot : base.mainTexture;

    protected override void Awake()
    {
        base.Awake();
        raycastTarget = false;
        dot = SnowOverlay.MakeDot();
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (dot != null) Destroy(dot);
    }

    private void Update() => SetVerticesDirty();

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        Rect r = rectTransform.rect;
        float time = Time.unscaledTime;
        for (int i = 0; i < dots; i++)
        {
            float k = (float)i / (dots - 1);
            bool on = k <= Progress + 0.001f;
            bool big = i % 6 == 0;   // marcas más grandes cada seis
            AddDot(vh, r, k, dotSize * (big ? 1.7f : 1f), on ? Color.Lerp(topColor, bottomColor, k) : offColor);
        }
        for (int i = 0; i < runners; i++)
        {
            float k = Mathf.Repeat(time / runnerTime + (float)i / runners, 1f);
            if (k > Progress) continue;
            AddDot(vh, r, k, dotSize * 1.5f, new Color(1f, 1f, 1f, 0.9f));
        }
        // La cabeza: un punto grande que late, con resplandor
        float beat = 1f + 0.15f * Mathf.Sin(time * 9f);
        Color head = Color.Lerp(topColor, bottomColor, Progress);
        AddDot(vh, r, Progress, dotSize * 6f * beat, new Color(head.r, head.g, head.b, 0.35f));
        AddDot(vh, r, Progress, dotSize * 2.6f * beat, Color.white);
    }

    private void AddDot(VertexHelper vh, Rect r, float k, float size, Color c)
    {
        float x = r.center.x, y = Mathf.Lerp(r.yMax, r.yMin, k), h = size * 0.5f;
        c.a *= color.a;
        Color32 c32 = c;
        int v = vh.currentVertCount;
        vh.AddVert(new Vector3(x - h, y - h), c32, new Vector2(0f, 0f));
        vh.AddVert(new Vector3(x - h, y + h), c32, new Vector2(0f, 1f));
        vh.AddVert(new Vector3(x + h, y + h), c32, new Vector2(1f, 1f));
        vh.AddVert(new Vector3(x + h, y - h), c32, new Vector2(1f, 0f));
        vh.AddTriangle(v, v + 1, v + 2);
        vh.AddTriangle(v, v + 2, v + 3);
    }
}
