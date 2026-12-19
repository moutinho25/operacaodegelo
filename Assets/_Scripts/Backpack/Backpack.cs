using System;
using System.Collections.Generic;
using UnityEngine;

// Mochila: inventario contextual sin límite de ranuras (sección 7 del documento de diseño).
// Guarda los pingüinos rescatados como datos y avisa con eventos cuando cambia.
// Al reaparecer tras morir pierde una parte de los pingüinos (PlayerRespawn.penguinLossOnDeath).
public class Backpack : MonoBehaviour
{
    [Header("Límite")]
    [Tooltip("Máximo de pingüinos de cada especie en la mochila (el dibujo de la mochila tiene sitio para 2 de cada una). " +
             "Con la especie llena, el pingüino no se puede rescatar y se queda en su sitio. 0 = sin límite.")]
    [Min(0)] public int maxPerSpecies = 2;

    [Header("Estado actual (solo lectura)")]
    [SerializeField] private List<PenguinData> penguins = new List<PenguinData>();

    // Avisos para otros sistemas (progresión, interfaz, diálogos...)
    public event Action<PenguinData> OnPenguinAdded;
    public event Action<PenguinData> OnPenguinRemoved;
    public event Action OnChanged;
    // Lista de los pingüinos perdidos al reaparecer (los PenguinPickup la usan para volver a aparecer)
    public event Action<List<PenguinData>> OnPenguinsLostOnDeath;
    // Pingüino purgado y si era infiltrado (para la animación de revelación y los diálogos)
    public event Action<PenguinData, bool> OnPenguinPurged;

    public IReadOnlyList<PenguinData> Penguins => penguins;
    public int Count => penguins.Count;
    // Próximo identificador (lo guarda LevelTransition al cambiar de nivel)
    public int NextId => nextId;

    private PlayerRespawn respawn;
    private InfiltratorRules infiltratorRules;
    private int nextId = 1;

    private void Awake()
    {
        respawn = GetComponent<PlayerRespawn>();
        infiltratorRules = GetComponent<InfiltratorRules>();
    }

    private void OnEnable()
    {
        if (respawn != null) respawn.OnRespawned += LosePenguinsOnDeath;
    }

    private void OnDisable()
    {
        if (respawn != null) respawn.OnRespawned -= LosePenguinsOnDeath;
    }

    // Cuántos pingüinos de una especie hay en la mochila
    public int CountOf(PenguinSpecies species)
    {
        int count = 0;
        foreach (PenguinData penguin in penguins)
            if (penguin.Species == species) count++;
        return count;
    }

    // ¿Cabe otro pingüino de esta especie?
    public bool HasRoomFor(PenguinSpecies species) => maxPerSpecies <= 0 || CountOf(species) < maxPerSpecies;

    // Mete un pingüino nuevo en la mochila, le da un identificador único
    // y decide si es infiltrado (InfiltratorRules). Devuelve null si su especie ya está llena.
    public PenguinData AddPenguin(PenguinSpecies species, InfiltratorMode mode = InfiltratorMode.Random)
    {
        if (!HasRoomFor(species)) return null;

        PenguinData penguin = new PenguinData(nextId, species);
        nextId++;

        if (infiltratorRules != null) infiltratorRules.Roll(penguin, mode);

        AddPenguin(penguin);
        return penguin;
    }

    // Mete un pingüino que ya existía (por ejemplo, uno perdido al morir y rescatado otra vez).
    // Devuelve false si su especie ya está llena.
    public bool AddPenguin(PenguinData penguin)
    {
        if (penguins.Contains(penguin)) return true;
        if (!HasRoomFor(penguin.Species)) return false;

        penguins.Add(penguin);
        OnPenguinAdded?.Invoke(penguin);
        OnChanged?.Invoke();
        return true;
    }

    // Al empezar un nivel nuevo (LevelTransition): mete los pingüinos que traía del nivel anterior
    // Mientras dura, Restoring = true: no son rescates nuevos (la barra de resistencia no hace su animación)
    public bool Restoring { get; private set; }

    public void RestoreFrom(List<PenguinData> carried, int carriedNextId)
    {
        Restoring = true;
        foreach (PenguinData penguin in carried)
        {
            if (penguins.Contains(penguin)) continue;
            penguins.Add(penguin);
            OnPenguinAdded?.Invoke(penguin);
        }
        nextId = Mathf.Max(nextId, carriedNextId);
        OnChanged?.Invoke();
        Restoring = false;
    }

    // Purgar com picador de gelo (sección 8). Devuelve si era infiltrado.
    // Si era sano, simplemente se pierde un aliado real.
    public bool Purge(PenguinData penguin)
    {
        bool wasInfiltrator = penguin.IsInfiltrator;
        if (!RemovePenguin(penguin)) return false;

        OnPenguinPurged?.Invoke(penguin, wasInfiltrator);
        return wasInfiltrator;
    }

    // Avisa de que algún pingüino ha cambiado por dentro (por ejemplo, por el contagio)
    public void NotifyChanged()
    {
        OnChanged?.Invoke();
    }

    public bool RemovePenguin(PenguinData penguin)
    {
        if (!penguins.Remove(penguin)) return false;

        OnPenguinRemoved?.Invoke(penguin);
        OnChanged?.Invoke();
        return true;
    }

    // Se pierde el porcentaje indicado, redondeando hacia arriba
    // (con 25 % y 1 pingüino, se pierde 1). Los pingüinos perdidos se eligen al azar.
    private void LosePenguinsOnDeath()
    {
        int toLose = Mathf.CeilToInt(penguins.Count * respawn.penguinLossOnDeath);
        List<PenguinData> lost = new List<PenguinData>();

        for (int i = 0; i < toLose && penguins.Count > 0; i++)
        {
            PenguinData penguin = penguins[UnityEngine.Random.Range(0, penguins.Count)];
            RemovePenguin(penguin);
            lost.Add(penguin);
        }

        if (lost.Count > 0) OnPenguinsLostOnDeath?.Invoke(lost);
    }
}
