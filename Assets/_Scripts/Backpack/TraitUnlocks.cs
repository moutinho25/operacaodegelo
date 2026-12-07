using System;
using System.Collections.Generic;
using UnityEngine;

// Rasgos que el jugador ya sabe observar (sección 8: desbloqueo acumulativo).
// Los desbloquean los informes de los checkpoints (Checkpoint.traitsToUnlock).
// Los rasgos no desbloqueados aparecen como bloqueados en la ventana de inspección.
public class TraitUnlocks : MonoBehaviour
{
    [Tooltip("Rasgos desbloqueados desde el principio. En el juego final, vacío; sirve para hacer pruebas.")]
    [SerializeField] private List<PenguinTrait> unlocked = new List<PenguinTrait>();

    public event Action<PenguinTrait> OnTraitUnlocked;

    public IReadOnlyList<PenguinTrait> Unlocked => unlocked;

    public bool IsUnlocked(PenguinTrait trait)
    {
        return unlocked.Contains(trait);
    }

    public void Unlock(PenguinTrait trait)
    {
        if (unlocked.Contains(trait)) return;

        unlocked.Add(trait);
        OnTraitUnlocked?.Invoke(trait);
    }
}
