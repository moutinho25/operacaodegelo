using System.Collections;
using UnityEngine;

// Plataforma que se cae (14/12, a peticiÃ³n del usuario).
// Cuando el jugador se pone ENCIMA, espera un momento, cae cada vez mÃ¡s rÃ¡pido y desaparece.
// Al rato vuelve a su sitio. TambiÃ©n vuelve si el jugador muere.
// Necesita un Collider2D (no trigger) y estar en una capa de "Solid Layers" del PlayerController (p. ej. Escenario).
// Se mueve con un Rigidbody2D Kinematic (se aÃ±ade solo) para que el jugador no se atasque.
[RequireComponent(typeof(Collider2D))]
public class FallingPlatform : MonoBehaviour
{
    [Header("Aviso")]
    [Tooltip("Segundos desde que se sube el jugador hasta que cae (quieta: el aviso visual se pondrÃ¡ con los sprites).")]
    [Min(0f)] public float waitBeforeFall = 1.2f;

    [Header("CaÃ­da")]
    [Tooltip("AceleraciÃ³n de la caÃ­da (unidades por segundoÂ²).")]
    [Min(0.1f)] public float fallAcceleration = 30f;
    [Tooltip("Velocidad mÃ¡xima de la caÃ­da.")]
    [Min(0.1f)] public float maxFallSpeed = 20f;
    [Tooltip("Segundos cayendo antes de desaparecer.")]
    [Min(0.1f)] public float fallTime = 1.2f;

    [Header("Vuelta")]
    [Tooltip("Segundos hasta que vuelve a aparecer en su sitio. 0 = no vuelve (solo al morir el jugador).")]
    [Min(0f)] public float respawnTime = 3f;
    [Tooltip("Segundos que tarda en aparecer (fundido).")]
    [Min(0f)] public float fadeInTime = 0.3f;

    private Rigidbody2D body;
    private Collider2D col;
    private SpriteRenderer[] renderers;
    private Vector2 startPosition;
    private Vector2 boundsSize, boundsOffset;
    private Coroutine routine;
    private bool triggered;
    private PlayerRespawn playerRespawn;

    private void Awake()
    {
        col = GetComponent<Collider2D>();
        body = GetComponent<Rigidbody2D>();
        if (body == null) body = gameObject.AddComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Kinematic;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;
        renderers = GetComponentsInChildren<SpriteRenderer>();
        startPosition = body.position;
        // Medidas guardadas ahora (con el collider apagado sus bounds no valen)
        boundsSize = col.bounds.size;
        boundsOffset = (Vector2)col.bounds.center - startPosition;
    }

    private void Start()
    {
        playerRespawn = FindAnyObjectByType<PlayerRespawn>();
        if (playerRespawn != null) playerRespawn.OnRespawned += ResetPlatform;
    }

    private void OnDestroy()
    {
        if (playerRespawn != null) playerRespawn.OnRespawned -= ResetPlatform;
    }

    // Solo cuenta si el jugador estÃ¡ encima (no al tocarla por un lado o por debajo)
    private void OnCollisionStay2D(Collision2D collision)
    {
        if (triggered) return;
        PlayerController player = collision.collider.GetComponentInParent<PlayerController>();
        if (player == null) return;
        if (collision.collider.bounds.min.y < col.bounds.max.y - 0.1f) return;

        triggered = true;
        routine = StartCoroutine(FallRoutine());
    }

    private IEnumerator FallRoutine()
    {
        // Espera quieta (sin temblar: movÃ­a al jugador)
        yield return new WaitForSeconds(waitBeforeFall);

        // Cae
        float speed = 0f;
        Vector2 pos = startPosition;
        for (float t = 0f; t < fallTime; t += Time.fixedDeltaTime)
        {
            speed = Mathf.Min(maxFallSpeed, speed + fallAcceleration * Time.fixedDeltaTime);
            pos += Vector2.down * speed * Time.fixedDeltaTime;
            body.MovePosition(pos);
            yield return new WaitForFixedUpdate();
        }

        // Desaparece
        SetVisible(false);
        if (respawnTime <= 0f) { routine = null; yield break; }

        yield return new WaitForSeconds(respawnTime);
        yield return Reappear();
        routine = null;
    }

    private IEnumerator Reappear()
    {
        body.position = startPosition;
        // Espera a que el sitio estÃ© libre para no aparecer dentro del jugador
        while (PlayerInStartPlace())
            yield return new WaitForSeconds(0.2f);

        SetVisible(true);
        triggered = false;
        for (float t = 0f; t < fadeInTime; t += Time.deltaTime)
        {
            SetAlpha(t / fadeInTime);
            yield return null;
        }
        SetAlpha(1f);
    }

    private bool PlayerInStartPlace()
    {
        foreach (Collider2D c in Physics2D.OverlapBoxAll(startPosition + boundsOffset, boundsSize * 0.95f, 0f))
            if (c != col && c.GetComponentInParent<PlayerController>() != null) return true;
        return false;
    }

    // El jugador ha muerto y reaparece: todas las plataformas vuelven a su sitio
    private void ResetPlatform()
    {
        if (routine != null) StopCoroutine(routine);
        routine = null;
        body.position = startPosition;
        transform.position = startPosition;
        SetVisible(true);
        SetAlpha(1f);
        triggered = false;
    }

    private void SetVisible(bool visible)
    {
        col.enabled = visible;
        foreach (SpriteRenderer r in renderers) r.enabled = visible;
    }

    private void SetAlpha(float a)
    {
        foreach (SpriteRenderer r in renderers)
        {
            Color c = r.color;
            c.a = Mathf.Clamp01(a);
            r.color = c;
        }
    }
}
