using UnityEngine;

// Sombra del jugador sobre la plataforma de debajo (solo visual).
// Lanza rayos hacia abajo desde los pies: si hay suelo cerca, pone ahí una elipse oscura.
// (12/12) El tamaño sale del collider del jugador y, al asomarse a un borde, la sombra se recorta a la parte con suelo.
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

    [Header("Tamaño")]
    [Tooltip("Si está marcado, el tamaño sale del collider del jugador (Width Per Collider y Height Per Width) y no se usan Width/Height.")]
    public bool sizeFromCollider = true;
    [Tooltip("Ancho de la sombra = ancho del collider × este valor.")]
    [Min(0.1f)] public float widthPerCollider = 1.25f;
    [Tooltip("Alto de la sombra = su ancho × este valor (lo aplastada que es la elipse).")]
    [Range(0.05f, 1f)] public float heightPerWidth = 0.26f;
    [Tooltip("Ancho de la sombra (unidades) cuando el jugador está en el suelo. Solo si Size From Collider está desmarcado.")]
    [Min(0.01f)] public float width = 0.8f;
    [Tooltip("Alto de la sombra (unidades) cuando el jugador está en el suelo. Solo si Size From Collider está desmarcado.")]
    [Min(0.01f)] public float height = 0.18f;

    [Header("Bordes de plataforma")]
    [Tooltip("Rayos repartidos a lo ancho de la sombra: al asomarse a un borde, la sombra se recorta a la parte con suelo en vez de quedar flotando.")]
    [Range(3, 11)] public int rays = 7;
    [Tooltip("Diferencia de altura (unidades) a partir de la cual un rayo ya no cuenta como el mismo suelo.")]
    [Min(0.01f)] public float sameGroundTolerance = 0.12f;

    [Header("Aspecto")]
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
    // (12/12) Antes era "sortingOrder" = −4, pero la pieza 4 del Nivel 1 también está en −4 y a veces la tapaba.
    [Tooltip("Orden de dibujo: delante de las piezas del nivel (−6 a −4) y detrás del pingüino (0).")]
    public int shadowSortingOrder = -3;

    private Collider2D ownCollider;
    private SpriteRenderer shadowRenderer;
    private Transform shadowTransform;
    private ContactFilter2D filter;
    private readonly RaycastHit2D[] hits = new RaycastHit2D[4];
    private float[] rayHitY = new float[0];   // altura del suelo bajo cada rayo (NaN = sin suelo)

    private void Awake()
    {
        ownCollider = GetComponent<Collider2D>();

        // La sombra es un objeto aparte (no hijo), para que no le afecten la escala ni el volteo del jugador
        GameObject go = new GameObject("Sombra del jugador");
        shadowTransform = go.transform;
        shadowRenderer = go.AddComponent<SpriteRenderer>();
        shadowRenderer.sprite = shadowSprite != null ? shadowSprite : CreateEllipseSprite();
        shadowRenderer.sortingOrder = shadowSortingOrder;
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
        // Tamaño en el suelo
        float baseWidth = width, baseHeight = height;
        if (sizeFromCollider && ownCollider != null)
        {
            baseWidth = ownCollider.bounds.size.x * widthPerCollider;
            baseHeight = baseWidth * heightPerWidth;
        }

        // Varios rayos hacia abajo, repartidos a lo ancho de la sombra.
        // Salen desde la mitad del cuerpo (no desde los pies): si los pies se hunden un poco en el suelo,
        // el rayo sigue empezando por encima y toca la superficie de arriba, no la de abajo del bloque.
        Vector2 feet = ownCollider != null
            ? new Vector2(ownCollider.bounds.center.x, ownCollider.bounds.min.y)
            : (Vector2)transform.position;
        float rayStartHeight = ownCollider != null ? ownCollider.bounds.extents.y : 0f;

        int n = Mathf.Max(3, rays | 1);   // impar, para que haya uno en el centro
        float bestY = float.NegativeInfinity, bestDistance = 0f;
        float[] hitY = rayHitY.Length == n ? rayHitY : (rayHitY = new float[n]);
        bool any = false;
        for (int r = 0; r < n; r++)
        {
            float x = feet.x + baseWidth * ((float)r / (n - 1) - 0.5f);
            hitY[r] = float.NaN;
            if (CastDown(new Vector2(x, feet.y + rayStartHeight), rayStartHeight, out RaycastHit2D hit))
            {
                hitY[r] = hit.point.y;
                any = true;
                // el suelo más alto manda; la distancia se mide desde los pies (puede ser 0 si están algo hundidos)
                if (hit.point.y > bestY) { bestY = hit.point.y; bestDistance = Mathf.Max(0f, feet.y - hit.point.y); }
            }
        }

        if (!any)
        {
            shadowRenderer.enabled = false;
            return;
        }

        // Parte de la sombra que tiene debajo ese mismo suelo (lo que asoma por un borde no se dibuja)
        int first = -1, last = -1;
        for (int r = 0; r < n; r++)
        {
            if (float.IsNaN(hitY[r]) || bestY - hitY[r] > sameGroundTolerance) continue;
            if (first < 0) first = r;
            last = r;
        }
        float step = baseWidth / (n - 1);
        float left = feet.x - baseWidth * 0.5f + step * Mathf.Max(0f, first - 0.5f);
        float right = feet.x - baseWidth * 0.5f + step * Mathf.Min(n - 1f, last + 0.5f);
        float supported = Mathf.Clamp01((right - left) / baseWidth);

        // 0 en el suelo, 1 a la distancia máxima
        float t = Mathf.Clamp01(bestDistance / maxDistance);
        float scale = Mathf.Lerp(1f, minScale, t);

        shadowRenderer.enabled = true;
        shadowTransform.position = new Vector3((left + right) * 0.5f, bestY + verticalOffset, 0f);

        Vector2 spriteSize = shadowRenderer.sprite.bounds.size;
        float w = Mathf.Min(baseWidth * scale, baseWidth * supported);
        shadowTransform.localScale = new Vector3(w / spriteSize.x, baseHeight * scale / spriteSize.y, 1f);

        Color c = color;
        c.a = maxAlpha * (1f - t);
        shadowRenderer.color = c;
    }

    // Rayo hacia abajo que ignora al propio jugador y los triggers
    // extraLength: lo que el rayo empieza por encima de los pies (se suma al alcance)
    private bool CastDown(Vector2 origin, float extraLength, out RaycastHit2D ground)
    {
        int count = Physics2D.Raycast(origin, Vector2.down, filter, hits, maxDistance + extraLength);
        for (int i = 0; i < count; i++)
        {
            if (hits[i].collider == ownCollider) continue;
            if (hits[i].distance <= 0f) continue;   // el rayo empezó dentro de una pared: no es suelo
            ground = hits[i];
            return true;
        }
        ground = default;
        return false;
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
