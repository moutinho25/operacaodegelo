using System;
using UnityEngine;

// Estamina física (sección 5 del documento de diseño).
// Se gasta en WALL_SLIDE y en cada WALL_JUMP, y se regenera solo sobre el suelo.
// Si llega a 0, el jugador queda agotado: se suelta de la pared y no puede agarrarse
// hasta recuperar un mínimo.
[RequireComponent(typeof(PlayerController))]
public class PhysicalStamina : MonoBehaviour
{
    [Header("Estamina")]
    [Tooltip("Estamina máxima inicial. La progresión automática la cambiará con MaxStamina.")]
    [Min(1f)] [SerializeField] private float maxStamina = 100f;
    [Tooltip("Estamina gastada por segundo durante WALL_SLIDE.")]
    [Min(0f)] public float wallSlideDrainPerSecond = 20f;
    [Tooltip("Estamina gastada de golpe en cada WALL_JUMP.")]
    [Min(0f)] public float wallJumpCost = 15f;
    [Tooltip("Estamina recuperada por segundo al estar en el suelo (IDLE / WALK).")]
    [Min(0f)] public float regenPerSecond = 40f;
    [Tooltip("Tras agotarse, estamina necesaria para poder volver a agarrarse.")]
    [Min(0f)] public float minToRegrab = 30f;

    [Header("Estado actual (solo lectura)")]
    [SerializeField] private float currentStamina;
    [SerializeField] private bool isExhausted;

    // Avisos para otros sistemas (sonidos, interfaz...)
    public event Action OnExhausted;
    public event Action OnRecovered;

    public float CurrentStamina => currentStamina;
    public float Normalized => currentStamina / maxStamina;
    public bool IsExhausted => isExhausted;
    // Si está activo, no se regenera en el suelo (lo usa el contagio)
    public bool RegenBlocked { get; set; }

    // Estamina máxima. Se puede cambiar desde otro script (p. ej. la progresión por aliados).
    // Si sube, la estamina actual sube lo mismo; si baja, se recorta de inmediato al nuevo máximo.
    public float MaxStamina
    {
        get => maxStamina;
        set
        {
            float newMax = Mathf.Max(1f, value);
            if (newMax > maxStamina)
                currentStamina += newMax - maxStamina;

            maxStamina = newMax;
            currentStamina = Mathf.Min(currentStamina, maxStamina);
        }
    }

    private PlayerController player;

    private void Awake()
    {
        player = GetComponent<PlayerController>();
        currentStamina = maxStamina;
    }

    private void OnEnable()
    {
        player.OnStateChanged += HandleStateChanged;
    }

    private void OnDisable()
    {
        player.OnStateChanged -= HandleStateChanged;
        player.GrabAllowed = true;
    }

    private void Update()
    {
        // Bajada automática del cambio de nivel: no gasta
        if (player.AutoSlideDirection != 0) return;

        switch (player.CurrentState)
        {
            case PlayerState.WallSlide:
                Spend(wallSlideDrainPerSecond * Time.deltaTime);
                break;
            case PlayerState.Idle:
            case PlayerState.Walk:
                if (!RegenBlocked) Regenerate(regenPerSecond * Time.deltaTime);
                break;
        }
    }

    // Coste fijo de cada salto de pared
    private void HandleStateChanged(PlayerState previous, PlayerState next)
    {
        if (next == PlayerState.WallJump)
            Spend(wallJumpCost);
    }

    // Gasto desde otro sistema (el contagio). Funciona igual que el gasto en la pared.
    public void Drain(float amount)
    {
        Spend(amount);
    }

    private void Spend(float amount)
    {
        currentStamina = Mathf.Max(0f, currentStamina - amount);

        if (currentStamina <= 0f && !isExhausted)
            SetExhausted(true);
    }

    private void Regenerate(float amount)
    {
        currentStamina = Mathf.Min(maxStamina, currentStamina + amount);

        // Si el máximo es menor que el mínimo para reagarrarse, basta con llenarse del todo
        if (isExhausted && currentStamina >= Mathf.Min(minToRegrab, maxStamina))
            SetExhausted(false);
    }

    // Llena la estamina y quita el agotamiento (al reaparecer)
    public void RefillFull()
    {
        currentStamina = maxStamina;
        if (isExhausted) SetExhausted(false);
    }

    private void SetExhausted(bool exhausted)
    {
        isExhausted = exhausted;
        player.GrabAllowed = !exhausted;

        if (exhausted) OnExhausted?.Invoke();
        else OnRecovered?.Invoke();
    }
}
