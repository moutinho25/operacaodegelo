using System;
using UnityEngine;

// Especies de pingüino (sección 7). Solo cambian el aspecto, no la jugabilidad.
// Los nombres visibles en pt-PT (Adélia, Barbicha...) se ponen en el Inspector de BackpackUI.
public enum PenguinSpecies
{
    Adelie,     // Adélia
    Chinstrap,  // Barbicha
    Macaroni,   // Macaroni
    Gentoo,     // Papua
    Emperor,    // Imperador (sin dibujo de NPC)
    King,       // Rei (añadidos al final el 13/12 para no cambiar los números guardados)
    Magellanic, // Magalhães
    Rockhopper  // Saltador-da-rocha
}

// Rasgos que se pueden inspeccionar (sección 8), en el orden en que se desbloquean
public enum PenguinTrait
{
    Eyes,       // Olhos
    Breathing,  // Respiração
    Claws       // Garras
}

// Datos de un pingüino rescatado. Es una clase normal (no un MonoBehaviour):
// los pingüinos de la mochila no existen en la escena, solo como datos.
// Si es infiltrado y qué anomalías tiene lo decide InfiltratorRules.
[Serializable]
public class PenguinData
{
    public const int TraitCount = 3;

    [SerializeField] private int id;
    [SerializeField] private PenguinSpecies species;
    [SerializeField] private bool isInfiltrator;
    [Tooltip("Infiltrado que ya ha empezado a contagiar: deja de contar como aliado para la progresión.")]
    [SerializeField] private bool isUnmasked;
    [Tooltip("Una casilla por rasgo, en el orden de PenguinTrait (ojos, respiración, garras).")]
    [SerializeField] private bool[] anomalies = new bool[TraitCount];

    public int Id => id;
    public PenguinSpecies Species => species;
    public bool IsInfiltrator => isInfiltrator;
    // Cuenta para la progresión (AllyProgression). Un infiltrado cuenta mientras no se quite la máscara.
    public bool CountsAsAlly => !isUnmasked;

    public PenguinData(int id, PenguinSpecies species)
    {
        this.id = id;
        this.species = species;
    }

    public bool HasAnomaly(PenguinTrait trait)
    {
        return anomalies[(int)trait];
    }

    // Convierte al pingüino en infiltrado con las anomalías indicadas (una casilla por rasgo)
    public void MakeInfiltrator(bool[] newAnomalies)
    {
        isInfiltrator = true;
        for (int i = 0; i < TraitCount; i++)
            anomalies[i] = newAnomalies[i];
    }

    // El infiltrado deja de fingir: ya no da beneficios de aliado (lo llama Contagion).
    // El jugador no ve quién es; solo nota que baja la progresión.
    public void Unmask()
    {
        if (isInfiltrator) isUnmasked = true;
    }
}
