using UnityEngine;

// Cómo se elige si un pingüino rescatado es infiltrado (para PenguinPickup)
public enum InfiltratorMode
{
    Random,             // según infiltratorChance
    AlwaysHealthy,      // siempre sano
    AlwaysInfiltrator   // siempre infiltrado (útil para el guion y para probar)
}

// Reglas de los infiltrados (sección 8).
// Decide al azar quién es infiltrado y qué anomalías tiene, respetando la regla de justicia:
// todo infiltrado tiene al menos una anomalía en un rasgo YA desbloqueado.
// El contagio (Contagion) también usa Infect().
[RequireComponent(typeof(TraitUnlocks))]
public class InfiltratorRules : MonoBehaviour
{
    [Header("Probabilidades")]
    [Tooltip("Probabilidad de que un pingüino rescatado sea infiltrado (0.3 = 30 %).")]
    [Range(0f, 1f)] public float infiltratorChance = 0.3f;
    [Tooltip("Probabilidad de que un infiltrado tenga anomalía en los ojos.")]
    [Range(0f, 1f)] public float eyesAnomalyChance = 0.5f;
    [Tooltip("Probabilidad de que un infiltrado tenga anomalía en la respiración.")]
    [Range(0f, 1f)] public float breathingAnomalyChance = 0.5f;
    [Tooltip("Probabilidad de que un infiltrado tenga anomalía en las garras.")]
    [Range(0f, 1f)] public float clawsAnomalyChance = 0.5f;

    [Header("Niveles sin infiltrados")]
    [Tooltip("Escenas (nombre exacto) donde los pingüinos rescatados SIEMPRE son sanos, aunque haya rasgos desbloqueados.")]
    public string[] scenesWithoutInfiltrators = { "Nivel1" };

    private TraitUnlocks traitUnlocks;

    private void Awake()
    {
        traitUnlocks = GetComponent<TraitUnlocks>();
    }

    // Decide si un pingüino recién rescatado es infiltrado
    public void Roll(PenguinData penguin, InfiltratorMode mode)
    {
        // En los niveles de la lista nadie es infiltrado
        string scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        if (System.Array.IndexOf(scenesWithoutInfiltrators, scene) >= 0) return;

        bool infiltrator = mode == InfiltratorMode.AlwaysInfiltrator
                        || (mode == InfiltratorMode.Random && Random.value < infiltratorChance);
        if (!infiltrator) return;

        if (!Infect(penguin) && mode == InfiltratorMode.AlwaysInfiltrator)
            Debug.LogWarning("InfiltratorRules: no hay rasgos desbloqueados, así que el pingüino no puede ser infiltrado (sería indetectable). Se queda sano.", this);
    }

    // Convierte a un pingüino en infiltrado. Devuelve false si no se puede
    // (sin rasgos desbloqueados sería imposible de detectar).
    public bool Infect(PenguinData penguin)
    {
        if (traitUnlocks.Unlocked.Count == 0) return false;

        bool[] anomalies = new bool[PenguinData.TraitCount];
        bool visible = false;

        for (int i = 0; i < PenguinData.TraitCount; i++)
        {
            PenguinTrait trait = (PenguinTrait)i;
            anomalies[i] = Random.value < GetAnomalyChance(trait);
            if (anomalies[i] && traitUnlocks.IsUnlocked(trait)) visible = true;
        }

        // Regla de justicia: si ninguna anomalía se puede ver aún, se añade una en un rasgo desbloqueado
        if (!visible)
        {
            PenguinTrait forced = traitUnlocks.Unlocked[Random.Range(0, traitUnlocks.Unlocked.Count)];
            anomalies[(int)forced] = true;
        }

        penguin.MakeInfiltrator(anomalies);
        return true;
    }

    private float GetAnomalyChance(PenguinTrait trait)
    {
        switch (trait)
        {
            case PenguinTrait.Eyes: return eyesAnomalyChance;
            case PenguinTrait.Breathing: return breathingAnomalyChance;
            default: return clawsAnomalyChance;
        }
    }
}
