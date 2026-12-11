using System;
using System.Collections;
using UnityEngine;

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
    [Tooltip("Parte de los pingüinos de la mochila que se pierden al morir (0.25 = 25 %). La usará la mochila (paso 4).")]
    [Range(0f, 1f)] public float penguinLossOnDeath = 0.25f;
    [Tooltip("Cámara que se recoloca al reaparecer. Si está vacío, se busca sola.")]
    public CameraFollow cameraFollow;

    [Header("Estado actual (solo lectura)")]
    [SerializeField] private Checkpoint currentCheckpoint;
    [SerializeField] private bool isDead;

    // Avisos para otros sistemas (la mochila quitará pingüinos en OnRespawned)
    public event Action OnDied;
    public event Action OnRespawned;

    public bool IsDead => isDead;
    public Checkpoint CurrentCheckpoint => currentCheckpoint;

    private PlayerController player;
    private Rigidbody2D rb;
    private HeatStamina heat;
    private PhysicalStamina stamina;
    private SpriteRenderer spriteRenderer;

    private Vector2 startPosition;
    private float fallStartY;

    private void Awake()
    {
        player = GetComponent<PlayerController>();
        rb = GetComponent<Rigidbody2D>();
        heat = GetComponent<HeatStamina>();
        stamina = GetComponent<PhysicalStamina>();
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();

        startPosition = transform.position;
        fallStartY = transform.position.y;

        if (cameraFollow == null)
            cameraFollow = FindFirstObjectByType<CameraFollow>();
    }

    private void OnEnable()
    {
        player.OnStateChanged += HandleStateChanged;
        if (heat != null) heat.OnHeatDepleted += Die;
    }

    private void OnDisable()
    {
        player.OnStateChanged -= HandleStateChanged;
        if (heat != null) heat.OnHeatDepleted -= Die;
    }

    // Guarda desde qué altura empezó la caída actual
    private void Update()
    {
        if (isDead) return;

        PlayerState state = player.CurrentState;
        bool supported = state == PlayerState.Idle || state == PlayerState.Walk || state == PlayerState.WallSlide;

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
        if (!landed || fatalFallHeight <= 0f) return;

        float fallen = fallStartY - transform.position.y;
        if (fallen > fatalFallHeight)
        {
            Debug.Log($"Muerte por caída: {fallen:0.0} unidades (máximo {fatalFallHeight:0.0}).", this);
            Die();
        }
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

    public void Die()
    {
        if (isDead) return;
        StartCoroutine(DieAndRespawn());
    }

    private IEnumerator DieAndRespawn()
    {
        isDead = true;
        SetPlayerActive(false);
        OnDied?.Invoke();

        yield return new WaitForSeconds(respawnDelay);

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
    }

    // Congela y oculta al jugador mientras está muerto
    private void SetPlayerActive(bool active)
    {
        player.enabled = active;
        if (heat != null) heat.enabled = active;
        if (stamina != null) stamina.enabled = active;
        if (spriteRenderer != null) spriteRenderer.enabled = active;

        rb.linearVelocity = Vector2.zero;
        rb.simulated = active;
    }
}
