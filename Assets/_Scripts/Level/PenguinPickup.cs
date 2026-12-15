using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

// Pingüino esperando rescate en una cornisa (sección 7 del documento de diseño).
// Al acercarse el jugador, salta dentro de la mochila y desaparece de la escena.
// Si el jugador muere ANTES de llegar a otro checkpoint y pierde a este pingüino,
// el pingüino vuelve a aparecer en su sitio para poder rescatarlo otra vez.
// Necesita un Collider2D marcado como "Is Trigger" (algo más grande que el pingüino).
[RequireComponent(typeof(Collider2D))]
public class PenguinPickup : MonoBehaviour
{
    [Tooltip("Volver a aparecer si se pierde al morir sin haber llegado a un checkpoint nuevo.")]
    public bool respawnIfLost = true;

    [Tooltip("Especie del pingüino (solo cambia el aspecto).")]
    public PenguinSpecies species = PenguinSpecies.Adelie;
    [Tooltip("Elegir una especie al azar al empezar (ignora la de arriba).")]
    public bool randomSpecies;
    [Tooltip("Random = según la probabilidad de InfiltratorRules. Antes del primer checkpoint siempre es sano (regla de justicia).")]
    public InfiltratorMode infiltratorMode = InfiltratorMode.Random;

    [Header("Eventos")]
    [Tooltip("Se lanza al rescatarlo. Servirá para el diálogo de rescate (paso 7).")]
    public UnityEvent onRescued;

    // Datos del rescate, para saber si debe volver a aparecer.
    // Si se rescata otra vez, vuelve el MISMO pingüino (sigue siendo sano o infiltrado).
    private Backpack rescuedBy;
    private PlayerRespawn rescuedRespawn;
    private PenguinData rescuedPenguin;
    private Checkpoint checkpointAtRescue;

    // Al añadir el componente en el editor, marca el collider como trigger
    private void Reset()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    private void Awake()
    {
        if (randomSpecies)
        {
            PenguinSpecies[] all = (PenguinSpecies[])System.Enum.GetValues(typeof(PenguinSpecies));
            species = all[Random.Range(0, all.Length)];
        }

        if (!GetComponent<Collider2D>().isTrigger)
            Debug.LogWarning("PenguinPickup: el Collider2D debe tener 'Is Trigger' marcado.", this);
    }

    // Elige al azar una especie que aún quepa en la mochila (y que tenga dibujos, si hay animador)
    private void PickSpeciesWithRoom(Backpack backpack)
    {
        NpcPenguinAnimator anim = GetComponent<NpcPenguinAnimator>();
        var options = new System.Collections.Generic.List<PenguinSpecies>();
        foreach (PenguinSpecies s in (PenguinSpecies[])System.Enum.GetValues(typeof(PenguinSpecies)))
            if (backpack.HasRoomFor(s) && (anim == null || anim.HasFrames(s))) options.Add(s);
        if (options.Count == 0) return;   // mochila llena: se queda donde está

        species = options[Random.Range(0, options.Count)];
        if (anim != null) anim.SetSpecies(species);
    }

    private void OnTriggerEnter2D(Collider2D other) => TryRescue(other);

    // Si su especie estaba llena, se rescata en cuanto haya sitio (p. ej. tras purgar) sin tener que salir y volver a entrar
    private void OnTriggerStay2D(Collider2D other) => TryRescue(other);

    private void TryRescue(Collider2D other)
    {
        Backpack backpack = other.GetComponentInParent<Backpack>();
        if (backpack == null) return;

        PlayerRespawn respawn = backpack.GetComponent<PlayerRespawn>();
        if (respawn != null && respawn.IsDead) return;

        // Ya hay 2 de su especie en la mochila (Backpack.maxPerSpecies): se queda donde está
        if (rescuedPenguin == null)
        {
            // Especie al azar ya llena: se cambia a otra con hueco (solo falla si la mochila está llena del todo)
            if (randomSpecies && !backpack.HasRoomFor(species)) PickSpeciesWithRoom(backpack);

            rescuedPenguin = backpack.AddPenguin(species, infiltratorMode);
            if (rescuedPenguin == null) return;
        }
        else if (!backpack.AddPenguin(rescuedPenguin)) return;
        onRescued.Invoke();

        if (respawnIfLost)
        {
            rescuedBy = backpack;
            rescuedRespawn = respawn;
            checkpointAtRescue = respawn != null ? respawn.CurrentCheckpoint : null;
            // Se suscribe aquí (y no en OnEnable) porque el objeto queda desactivado
            rescuedBy.OnPenguinsLostOnDeath += HandlePenguinsLost;
        }

        gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        StopListening();
    }

    // Vuelve a aparecer solo si este pingüino se ha perdido y el jugador
    // sigue con el mismo checkpoint que cuando lo rescató
    private void HandlePenguinsLost(List<PenguinData> lost)
    {
        if (!lost.Contains(rescuedPenguin)) return;

        Checkpoint current = rescuedRespawn != null ? rescuedRespawn.CurrentCheckpoint : null;
        if (current != checkpointAtRescue) return;

        StopListening();
        gameObject.SetActive(true);
    }

    private void StopListening()
    {
        if (rescuedBy != null) rescuedBy.OnPenguinsLostOnDeath -= HandlePenguinsLost;
        rescuedBy = null;
    }
}
