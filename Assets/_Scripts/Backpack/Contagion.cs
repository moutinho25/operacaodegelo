using System;
using System.Collections.Generic;
using UnityEngine;

// Contagio (sección 8 del documento de diseño).
// Mientras el jugador está FUERA de un checkpoint con infiltrados en la mochila,
// estos van convirtiendo a los aliados sanos en infiltrados.
// Cada nuevo infectado también contagia, así que la propagación se acelera.
// Con el primer contagio, los infiltrados se "quitan la máscara" (PenguinData.Unmask):
//   - dejan de contar como aliados para la progresión,
//   - drenan la estamina física sin parar y bloquean su regeneración,
//   - si la estamina llega a 0 mientras drenan, el jugador muere.
// Se para dentro de los checkpoints, con la mochila abierta (Time.timeScale = 0) y mientras el jugador está muerto.
// Los checkpoints avisan con SetInCheckpoint al entrar y salir.
[RequireComponent(typeof(Backpack))]
[RequireComponent(typeof(InfiltratorRules))]
public class Contagion : MonoBehaviour
{
    [Header("Ritmo")]
    [Tooltip("Segundos que tarda UN infiltrado en contagiar a un aliado sano. Con 2 infiltrados va el doble de rápido, con 3 el triple...")]
    [Min(0.1f)] public float secondsPerInfection = 20f;

    [Header("Drenaje de estamina")]
    [Tooltip("Estamina física que quita por segundo CADA infiltrado desenmascarado.")]
    [Min(0f)] public float staminaDrainPerInfiltrator = 2f;
    [Tooltip("Mientras drenan, la estamina no se regenera en el suelo.")]
    public bool blockRegenWhileDraining = true;
    [Tooltip("Morir si la estamina llega a 0 mientras los infiltrados drenan.")]
    public bool killAtZero = true;

    [Header("Estado actual (solo lectura)")]
    [SerializeField] private bool inCheckpoint;
    [Tooltip("Avance hacia el siguiente contagio (al llegar a 1 se infecta un aliado).")]
    [SerializeField] private float progress;

    // Aviso para otros sistemas (diálogos, sonido...)
    public event Action<PenguinData> OnPenguinInfected;

    // True mientras hay infiltrados contagiando (fuera de checkpoint, jugador vivo)
    public bool IsSpreading => !inCheckpoint && !IsPlayerDead() && CountInfiltrators() > 0;

    // Aviso morado de la barra de estamina: mientras haya infiltrados desenmascarados drenando.
    // No se enciende al rescatar a un infiltrado (delataría quién es), sino con el primer contagio.
    public bool ShowWarning => IsSpreading && CountUnmasked() > 0;

    private Backpack backpack;
    private InfiltratorRules infiltratorRules;
    private PlayerRespawn respawn;
    private PhysicalStamina stamina;

    private void Awake()
    {
        backpack = GetComponent<Backpack>();
        infiltratorRules = GetComponent<InfiltratorRules>();
        respawn = GetComponent<PlayerRespawn>();
        stamina = GetComponent<PhysicalStamina>();
    }

    private void Update()
    {
        bool draining = ShowWarning;
        if (stamina != null) stamina.RegenBlocked = draining && blockRegenWhileDraining;

        if (draining) DrainStamina();
        if (IsSpreading) SpreadInfection();
    }

    private void DrainStamina()
    {
        if (stamina == null) return;

        stamina.Drain(CountUnmasked() * staminaDrainPerInfiltrator * Time.deltaTime);

        if (killAtZero && stamina.CurrentStamina <= 0f && respawn != null)
            respawn.Die();
    }

    private void SpreadInfection()
    {
        List<PenguinData> healthy = GetHealthy();
        if (healthy.Count == 0) return;

        // Cada infiltrado suma su parte: cuantos más hay, antes se llega a 1
        progress += CountInfiltrators() * Time.deltaTime / secondsPerInfection;

        while (progress >= 1f && healthy.Count > 0)
        {
            progress -= 1f;
            PenguinData victim = healthy[UnityEngine.Random.Range(0, healthy.Count)];
            healthy.Remove(victim);

            // Infect respeta la regla de justicia (al menos una anomalía visible)
            if (infiltratorRules.Infect(victim))
            {
                UnmaskAll();
                OnPenguinInfected?.Invoke(victim);
            }
        }
    }

    // Con el contagio, todos los infiltrados de la mochila (también el recién infectado)
    // dejan de contar como aliados: baja la estamina máxima, se resbala más y se salta menos
    private void UnmaskAll()
    {
        foreach (PenguinData penguin in backpack.Penguins)
            penguin.Unmask();
        backpack.NotifyChanged();
    }

    // Lo llama Checkpoint al entrar (true) y al salir (false).
    // Cada tramo empieza de cero: al entrar en un checkpoint se reinicia el avance.
    public void SetInCheckpoint(bool inside)
    {
        inCheckpoint = inside;
        if (inside) progress = 0f;
    }

    private bool IsPlayerDead()
    {
        return respawn != null && respawn.IsDead;
    }

    private int CountInfiltrators()
    {
        int count = 0;
        foreach (PenguinData penguin in backpack.Penguins)
            if (penguin.IsInfiltrator) count++;
        return count;
    }

    private int CountUnmasked()
    {
        int count = 0;
        foreach (PenguinData penguin in backpack.Penguins)
            if (penguin.IsInfiltrator && !penguin.CountsAsAlly) count++;
        return count;
    }

    private List<PenguinData> GetHealthy()
    {
        List<PenguinData> healthy = new List<PenguinData>();
        foreach (PenguinData penguin in backpack.Penguins)
            if (!penguin.IsInfiltrator) healthy.Add(penguin);
        return healthy;
    }
}
