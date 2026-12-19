using System.Collections;
using UnityEngine;

// Plataforma que se cae (14/12, a petición del usuario).
// Cuando el jugador se pone ENCIMA, espera un momento, cae cada vez más rápido y desaparece.
// Al rato vuelve a su sitio. También vuelve si el jugador muere.
// Necesita un Collider2D (no trigger) y estar en una capa de "Solid Layers" del PlayerController (p. ej. Escenario).
// Se mueve con un Rigidbody2D Kinematic (se añade solo) para que el jugador no se atasque.
[RequireComponent(typeof(Collider2D))]
public class FallingPlatform : MonoBehaviour
{
    [Header("Aviso")]
    [Tooltip("Segundos desde que se sube el jugador hasta que cae (quieta: el aviso visual se pondrá con los sprites).")]
    [Min(0f)] public float holdSeconds = 0.5f;

    [Header("Caída")]
    [Tooltip("Aceleración de la caída (unidades por segundo²).")]
    [Min(0.1f)] public float dropGravity = 70f;
    [Tooltip("Velocidad máxima de la caída.")]
    [Min(0.1f)] public float dropMaxSpeed = 34f;
    [Tooltip("Segundos cayendo antes de desaparecer.")]
    [Min(0.1f)] public float fallTime = 1.2f;

    [Header("Vuelta")]
    [Tooltip("Segundos hasta que vuelve a aparecer en su sitio. 0 = no vuelve (solo al morir el jugador).")]
    [Min(0f)] public float respawnTime = 3f;
    [Tooltip("Segundos que tarda en aparecer (fundido).")]
    [Min(0f)] public float fadeInTime = 0.3f;

    [Header("Trozos (si el dibujo está partido en varios dentro de \"Trozos\")")]
    [Tooltip("Cuánto tiemblan los trozos mientras avisa (unidades). Solo el dibujo: el jugador no se mueve. 0 = no tiemblan.")]
    [Min(0f)] public float shakeAmount = 0.03f;
    [Tooltip("Segundos entre que se suelta el primer trozo y el último.")]
    [Min(0f)] public float releaseSpread = 0.1f;
    [Tooltip("Giro máximo de los trozos al caer (grados por segundo).")]
    [Min(0f)] public float pieceSpin = 120f;
    [Tooltip("Velocidad máxima con la que se separan hacia los lados (unidades por segundo).")]
    [Min(0f)] public float pieceSideSpeed = 0.8f;

    private Transform[] pieces = new Transform[0];
    private Vector3[] pieceRest;      // sitio de cada trozo en la plataforma entera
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
        Transform group = transform.Find("Trozos");
        if (group != null)
        {
            pieces = new Transform[group.childCount];
            pieceRest = new Vector3[pieces.Length];
            for (int i = 0; i < pieces.Length; i++)
            {
                pieces[i] = group.GetChild(i);
                pieceRest[i] = pieces[i].localPosition;
            }
        }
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

    // Solo cuenta si el jugador está encima (no al tocarla por un lado o por debajo)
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
        // Aviso: la plataforma no se mueve (movería al jugador), solo tiemblan sus trozos, cada vez más
        for (float t = 0f; t < holdSeconds; t += Time.deltaTime)
        {
            for (int i = 0; i < pieces.Length; i++)
                MovePiece(i, Random.insideUnitCircle * shakeAmount * (t / holdSeconds), 0f);
            yield return null;
        }

        if (pieces.Length > 0) yield return BreakApart();
        else yield return FallWhole();
        // Desaparece
        SetVisible(false);
        if (respawnTime <= 0f) { routine = null; yield break; }

        yield return new WaitForSeconds(respawnTime);
        yield return Reappear();
        routine = null;
    }

    // Sin trozos: cae la plataforma entera
    private IEnumerator FallWhole()
    {
        float speed = 0f;
        Vector2 pos = startPosition;
        for (float t = 0f; t < fallTime; t += Time.fixedDeltaTime)
        {
            speed = Mathf.Min(dropMaxSpeed, speed + dropGravity * Time.fixedDeltaTime);
            pos += Vector2.down * speed * Time.fixedDeltaTime;
            body.MovePosition(pos);
            yield return new WaitForFixedUpdate();
        }
    }

    // Con trozos: se rompe y cada uno cae por su cuenta, girando
    private IEnumerator BreakApart()
    {
        col.enabled = false;
        int n = pieces.Length;
        float[] delay = new float[n], spin = new float[n], side = new float[n];
        for (int i = 0; i < n; i++)
        {
            delay[i] = Random.Range(0f, releaseSpread);
            spin[i] = Random.Range(-pieceSpin, pieceSpin);
            side[i] = Random.Range(-pieceSideSpeed, pieceSideSpeed);
        }

        float total = fallTime + releaseSpread;
        float timeToMax = dropMaxSpeed / dropGravity;
        for (float t = 0f; t < total; t += Time.deltaTime)
        {
            for (int i = 0; i < n; i++)
            {
                float own = Mathf.Max(0f, t - delay[i]);
                float drop = own < timeToMax
                    ? 0.5f * dropGravity * own * own
                    : dropMaxSpeed * (own - timeToMax * 0.5f);
                MovePiece(i, new Vector2(side[i] * own, -drop), spin[i] * own);
            }
            SetAlpha((total - t) / (total * 0.3f));   // se desvanecen al final
            yield return null;
        }
    }

    // Coloca un trozo respecto a su sitio (desplazamiento en unidades del mundo)
    private void MovePiece(int i, Vector2 offset, float angle)
    {
        pieces[i].localPosition = pieceRest[i] + pieces[i].parent.InverseTransformVector(offset);
        pieces[i].localRotation = Quaternion.Euler(0f, 0f, angle);
    }

    private void ResetPieces()
    {
        for (int i = 0; i < pieces.Length; i++) MovePiece(i, Vector2.zero, 0f);
    }
    private IEnumerator Reappear()
    {
        body.position = startPosition;
        // Espera a que el sitio esté libre para no aparecer dentro del jugador
        while (PlayerInStartPlace())
            yield return new WaitForSeconds(0.2f);

        ResetPieces();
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
        ResetPieces();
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
