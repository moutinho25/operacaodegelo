using System;
using System.Collections;
using UnityEngine;

// Causa de la muerte (para que la animación sepa qué enseñar)
public enum DeathCause { Other, Fall, Spikes, Heat }

// Muerte y reaparición del jugador (sección 10 del documento de diseño).
// Muere si el calor llega a 0 o si cae desde demasiada altura sin frenar.
// Reaparece en el último checkpoint (o en el inicio) con calor y estamina llenos.
[RequireComponent(typeof(PlayerController))]
public class PlayerRespawn : MonoBehaviour
{
    [Header("Caída mortal")]
    [Tooltip("Altura máxima de caída sin morir (unidades). Agarrarse a una pared reinicia la cuenta. 0 = desactivado.")]
    [Min(0f)] public float fatalFallHeight = 12f;

    [Header("Reaparición")]
    [Tooltip("Segundos entre la muerte y la reaparición.")]
    [Min(0f)] public float respawnDelay = 1f;
    [Tooltip("Muerte por CAÍDA o por PINCHOS con animación: reaparece al llegar al último fotograma, más estos segundos extra (0 = justo al llegar).")]
    [Min(0f)] public float fallDeathExtraDelay = 0f;
    [Tooltip("Parte de los pingüinos de la mochila que se pierden al morir (0.25 = 25 %). La usa la mochila (Backpack).")]
    [Range(0f, 1f)] public float penguinLossOnDeath = 0.25f;
    [Tooltip("Cámara que se recoloca al reaparecer. Si está vacío, se busca sola.")]
    public CameraFollow cameraFollow;
    [Tooltip("Al morir: zoom al pingüino y reloj negro que tapa y destapa la pantalla (DeathScreenTransition, en la cámara).")]
    public bool useDeathTransition = true;

    [Header("Estado actual (solo lectura)")]
    [SerializeField] private Checkpoint currentCheckpoint;
    [SerializeField] private bool isDead;

    // Avisos para otros sistemas (la mochila quita pingüinos en OnRespawned)
    public event Action OnDied;
    public event Action OnRespawned;
    // Aviso al tocar suelo después de caer, con la altura caída (unidades). Lo usa la cámara para temblar.
    public event Action<float> OnLanded;

    public bool IsDead => isDead;
    public Checkpoint CurrentCheckpoint => currentCheckpoint;
    public DeathCause LastDeathCause { get; private set; }

    private PlayerController player;
    private Rigidbody2D rb;
    private HeatStamina heat;
    private PhysicalStamina stamina;
    private SpriteRenderer spriteRenderer;
    private PlayerAnimator playerAnimator;

    private DeathScreenTransition transition;
    private Vector2 startPosition;
    private float fallStartY;

    private void Awake()
    {
        player = GetComponent<PlayerController>();
        rb = GetComponent<Rigidbody2D>();
        heat = GetComponent<HeatStamina>();
        stamina = GetComponent<PhysicalStamina>();
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        playerAnimator = GetComponent<PlayerAnimator>();

        startPosition = transform.position;
        fallStartY = transform.position.y;

        if (cameraFollow == null)
            cameraFollow = FindAnyObjectByType<CameraFollow>();

        // La transición de muerte va en la cámara; si no se ha puesto, se añade sola
        if (useDeathTransition && cameraFollow != null)
        {
            transition = cameraFollow.GetComponent<DeathScreenTransition>();
            if (transition == null) transition = cameraFollow.gameObject.AddComponent<DeathScreenTransition>();
        }
    }

    private void OnEnable()
    {
        player.OnStateChanged += HandleStateChanged;
        if (heat != null) heat.OnHeatDepleted += DieOfHeat;
    }

    private void OnDisable()
    {
        player.OnStateChanged -= HandleStateChanged;
        if (heat != null) heat.OnHeatDepleted -= DieOfHeat;
    }

    // Guarda desde qué altura empezó la caída actual
    private void Update()
    {
        if (isDead) return;

        PlayerState state = player.CurrentState;
        bool supported = state == PlayerState.Idle || state == PlayerState.Walk || state == PlayerState.WallSlide
                         || state == PlayerState.LedgeClimb || state == PlayerState.LedgeHang;   // colgarse de un borde también frena la caída

        if (supported)
            fallStartY = transform.position.y;
        else
            fallStartY = Mathf.Max(fallStartY, transform.position.y); // incluye la altura ganada al saltar
    }

    // Al aterrizar, comprueba si la caída ha sido mortal
    private void HandleStateChanged(PlayerState previous, PlayerState next)
    {
        bool landed = (next == PlayerState.Idle || next == PlayerState.Walk)
                   && (previous == PlayerState.Fall || previous == PlayerState.WallJump);
        if (!landed) return;

        float fallen = fallStartY - transform.position.y;
        if (OnSafeLanding()) fallen = 0f;   // cubo de aterrizaje seguro: ni muerte ni temblor
        OnLanded?.Invoke(fallen);

        if (fatalFallHeight > 0f && fallen > fatalFallHeight)
        {
            Debug.Log($"Muerte por caída: {fallen:0.0} unidades (máximo {fatalFallHeight:0.0}).", this);
            Die(DeathCause.Fall);
        }
    }

    // ¿Hay un SafeLanding justo debajo de los pies?
    private bool OnSafeLanding()
    {
        Collider2D body = GetComponent<Collider2D>();
        if (body == null) return false;
        Bounds b = body.bounds;
        Vector2 center = new Vector2(b.center.x, b.min.y - 0.05f);
        foreach (Collider2D c in Physics2D.OverlapBoxAll(center, new Vector2(b.size.x * 0.9f, 0.1f), 0f))
            if (c.GetComponentInParent<SafeLanding>() != null) return true;
        return false;
    }

    // Empieza a contar la caída desde aquí (lo usan los pinchos: frenan la caída y quitan estamina, pero no matan)
    public void ResetFall()
    {
        fallStartY = transform.position.y;
    }

    public void SetCheckpoint(Checkpoint checkpoint)
    {
        if (checkpoint == currentCheckpoint) return;

        if (currentCheckpoint != null)
            currentCheckpoint.SetActiveVisual(false);

        currentCheckpoint = checkpoint;
        currentCheckpoint.SetActiveVisual(true);
    }

    // Para cargar partida: el jugador aparece en ese checkpoint (sin morir) y la cámara salta allí
    public void PlaceAtCheckpoint(Checkpoint checkpoint)
    {
        SetCheckpoint(checkpoint);
        Vector2 spawn = checkpoint.SpawnPosition;
        transform.position = spawn;
        fallStartY = spawn.y;
        if (rb != null)
        {
            rb.position = spawn;
            rb.linearVelocity = Vector2.zero;
        }
        if (cameraFollow == null) cameraFollow = FindAnyObjectByType<CameraFollow>();
        if (cameraFollow != null) cameraFollow.SnapToTarget();
    }

    public void Die() => Die(DeathCause.Other);
    private void DieOfHeat() => Die(DeathCause.Heat);

    public void Die(DeathCause cause)
    {
        if (isDead) return;
        StartCoroutine(DieAndRespawn(cause));
    }

    private IEnumerator DieAndRespawn(DeathCause cause)
    {
        isDead = true;
        LastDeathCause = cause;

        // Muerte por caída o por pinchos con animación: el pingüino se queda a la vista para verla
        float deathAnimDuration = playerAnimator != null ? playerAnimator.DeathAnimationDuration(cause) : -1f;
        bool animated = deathAnimDuration >= 0f;
        bool useTransition = useDeathTransition && transition != null && transition.isActiveAndEnabled;
        // Con la transición, el pingüino se queda a la vista (quieto) para que se vea el zoom
        SetPlayerActive(false, keepVisible: animated || useTransition);
        OnDied?.Invoke();
        if (useTransition) transition.BeginZoom(transform);

        yield return new WaitForSeconds(animated ? deathAnimDuration + fallDeathExtraDelay : respawnDelay);

        // Reloj: tapa la pantalla; con la pantalla negra se reaparece
        if (useTransition)
        {
            yield return transition.Close();
            transition.StopZoom();
        }

        Vector2 spawn = currentCheckpoint != null ? currentCheckpoint.SpawnPosition : startPosition;
        transform.position = spawn;
        fallStartY = spawn.y;

        if (heat != null) heat.RestoreFull();
        if (stamina != null) stamina.RefillFull();

        SetPlayerActive(true);
        rb.position = spawn;
        rb.linearVelocity = Vector2.zero;

        if (cameraFollow != null)
            cameraFollow.SnapToTarget();

        isDead = false;
        OnRespawned?.Invoke();

        // Reloj: destapa la pantalla. Mientras tanto no se puede mover
        if (useTransition)
        {
            player.LockMovement(transition.openTime);
            yield return transition.Open();
        }
    }

    // Congela y oculta al jugador mientras está muerto
    private void SetPlayerActive(bool active, bool keepVisible = false)
    {
        player.enabled = active;
        if (heat != null) heat.enabled = active;
        if (stamina != null) stamina.enabled = active;
        if (spriteRenderer != null) spriteRenderer.enabled = active || keepVisible;

        rb.linearVelocity = Vector2.zero;
        rb.simulated = active;
    }
}
