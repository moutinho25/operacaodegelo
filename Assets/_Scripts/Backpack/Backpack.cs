using System;
using System.Collections.Generic;
using UnityEngine;

// Mochila: inventario contextual sin límite de ranuras (sección 7 del documento de diseño).
// Guarda los pingüinos rescatados como datos y avisa con eventos cuando cambia.
// Al reaparecer tras morir pierde una parte de los pingüinos (PlayerRespawn.penguinLossOnDeath).
public class Backpack : MonoBehaviour
{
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

    // Mete un pingüino nuevo en la mochila, le da un identificador único
    // y decide si es infiltrado (InfiltratorRules)
    public PenguinData AddPenguin(PenguinSpecies species, InfiltratorMode mode = InfiltratorMode.Random)
    {
        PenguinData penguin = new PenguinData(nextId, species);
        nextId++;

        if (infiltratorRules != null) infiltratorRules.Roll(penguin, mode);

        AddPenguin(penguin);
        return penguin;
    }

    // Mete un pingüino que ya existía (por ejemplo, uno perdido al morir y rescatado otra vez)
    public void AddPenguin(PenguinData penguin)
    {
        if (penguins.Contains(penguin)) return;

        penguins.Add(penguin);
        OnPenguinAdded?.Invoke(penguin);
        OnChanged?.Invoke();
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
