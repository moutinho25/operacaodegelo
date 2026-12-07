using UnityEngine;

// Sombra del jugador sobre la plataforma de debajo (solo visual).
// Lanza un rayo hacia abajo desde los pies: si hay suelo cerca, pone ahí una elipse oscura.
// Cuanto más alto está el jugador, más pequeña y transparente es la sombra; lejos del suelo desaparece.
// La elipse se crea por código; se puede poner un sprite propio en "Shadow Sprite" sin reprogramar nada.
[DefaultExecutionOrder(50)]   // después de mover al jugador, para que la sombra no vaya con retraso
public class PlayerShadow : MonoBehaviour
{
    [Header("Distancia")]
    [Tooltip("Altura máxima (unidades) a la que todavía se ve la sombra.")]
    [Min(0.1f)] public float maxDistance = 3f;
    [Tooltip("Capas que cuentan como suelo para la sombra.")]
    public LayerMask groundLayers = ~0;

    [Header("Aspecto")]
    [Tooltip("Ancho de la sombra (unidades) cuando el jugador está en el suelo.")]
    [Min(0.01f)] public float width = 0.8f;
    [Tooltip("Alto de la sombra (unidades) cuando el jugador está en el suelo.")]
    [Min(0.01f)] public float height = 0.18f;
    [Tooltip("Tamaño de la sombra a la distancia máxima (1 = igual que en el suelo).")]
    [Range(0f, 1f)] public float minScale = 0.4f;
    [Tooltip("Opacidad de la sombra en el suelo (0 = invisible, 1 = negra del todo).")]
    [Range(0f, 1f)] public float maxAlpha = 0.45f;
    [Tooltip("Color de la sombra (la opacidad se controla con Max Alpha).")]
    public Color color = new Color(0.02f, 0.05f, 0.12f);
    [Tooltip("Cuánto sube la sombra por encima del punto de contacto (para que no se meta en el borde del dibujo).")]
    public float verticalOffset = 0.02f;

    [Header("Dibujo")]
    [Tooltip("Sprite de la sombra. Si se deja vacío, se crea una elipse difuminada.")]
    public Sprite shadowSprite;
    [Tooltip("Orden de dibujo: delante de la plataforma (−5) y detrás del pingüino (0).")]
    public int sortingOrder = -4;

    private Collider2D ownCollider;
    private SpriteRenderer shadowRenderer;
    private Transform shadowTransform;
    private ContactFilter2D filter;
    private readonly RaycastHit2D[] hits = new RaycastHit2D[4];

    private void Awake()
    {
        ownCollider = GetComponent<Collider2D>();

        // La sombra es un objeto aparte (no hijo), para que no le afecten la escala ni el volteo del jugador
        GameObject go = new GameObject("Sombra del jugador");
        shadowTransform = go.transform;
        shadowRenderer = go.AddComponent<SpriteRenderer>();
        shadowRenderer.sprite = shadowSprite != null ? shadowSprite : CreateEllipseSprite();
        shadowRenderer.sortingOrder = sortingOrder;
        shadowRenderer.enabled = false;

        filter = new ContactFilter2D();
        filter.useTriggers = false;   // los checkpoints, pingüinos y zonas de muerte no hacen sombra
        filter.SetLayerMask(groundLayers);
    }

    private void OnDestroy()
    {
        if (shadowTransform != null) Destroy(shadowTransform.gameObject);
    }

    private void OnDisable()
    {
        if (shadowRenderer != null) shadowRenderer.enabled = false;
    }

    private void LateUpdate()
    {
        // Rayo desde los pies hacia abajo
        Vector2 origin = ownCollider != null
            ? new Vector2(ownCollider.bounds.center.x, ownCollider.bounds.min.y + 0.05f)
            : (Vector2)transform.position;

        int count = Physics2D.Raycast(origin, Vector2.down, filter, hits, maxDistance + 0.05f);
        RaycastHit2D ground = default;
        bool found = false;
        for (int i = 0; i < count; i++)
        {
            if (hits[i].collider == ownCollider) continue;   // ignora al propio jugador
            ground = hits[i];
            found = true;
            break;
        }

        if (!found)
        {
            shadowRenderer.enabled = false;
            return;
        }

        // 0 en el suelo, 1 a la distancia máxima
        float t = Mathf.Clamp01((ground.distance - 0.05f) / maxDistance);
        float scale = Mathf.Lerp(1f, minScale, t);

        shadowRenderer.enabled = true;
        shadowTransform.position = new Vector3(origin.x, ground.point.y + verticalOffset, 0f);

        Vector2 spriteSize = shadowRenderer.sprite.bounds.size;
        shadowTransform.localScale = new Vector3(width * scale / spriteSize.x, height * scale / spriteSize.y, 1f);

        Color c = color;
        c.a = maxAlpha * (1f - t);
        shadowRenderer.color = c;
    }

    // Elipse blanca con el borde difuminado (el color se le pone con el SpriteRenderer)
    private static Sprite CreateEllipseSprite()
    {
        const int w = 64, h = 32;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        Color32[] pixels = new Color32[w * h];
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float dx = (x + 0.5f) / w * 2f - 1f;
                float dy = (y + 0.5f) / h * 2f - 1f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);          // 0 en el centro, 1 en el borde
                float a = Mathf.Clamp01((1f - d) / 0.5f);           // se difumina en la mitad exterior
                pixels[y * w + x] = new Color32(255, 255, 255, (byte)(a * a * 255));
            }
        }
        tex.SetPixels32(pixels);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), w);
    }
}
