using System;
using UnityEngine;

// Estamina de calor (sección 5 del documento de diseño).
// Baja siempre (cuenta atrás). El drenaje es una base más un extra según la profundidad.
// Se restaura al 100 % en los checkpoints. Si llega a 0, avisa con OnHeatDepleted (muerte).
public class HeatStamina : MonoBehaviour
{
    [Header("Calor")]
    [Tooltip("Calor máximo.")]
    [Min(1f)] public float maxHeat = 100f;
    [Tooltip("Calor perdido por segundo en la superficie (profundidad 0).")]
    [Min(0f)] public float baseDrainPerSecond = 1f;

    [Header("Profundidad")]
    [Tooltip("Usar la altura inicial del jugador como superficie (profundidad 0).")]
    public bool startIsSurface = true;
    [Tooltip("Altura Y de la superficie, si no se usa la posición inicial.")]
    public float surfaceY = 0f;
    [Tooltip("Calor extra perdido por segundo por cada unidad de profundidad.")]
    [Min(0f)] public float extraDrainPerUnitDepth = 0.02f;
    [Tooltip("Límite del drenaje total por segundo.")]
    [Min(0f)] public float maxDrainPerSecond = 5f;

    [Header("Estado actual (solo lectura)")]
    [SerializeField] private float currentHeat;
    [SerializeField] private float currentDepth;
    [SerializeField] private float currentDrain;

    // Aviso cuando el calor llega a 0
    public event Action OnHeatDepleted;

    public float CurrentHeat => currentHeat;
    public float MaxHeat => maxHeat;
    public float Normalized => currentHeat / maxHeat;
    public float Depth => currentDepth;

    private void Awake()
    {
        if (startIsSurface)
            surfaceY = transform.position.y;

        currentHeat = maxHeat;
    }

    private void Update()
    {
        if (currentHeat <= 0f || ScientistDialog.Busy) return;   // mientras habla el cientista no baja

        currentDepth = Mathf.Max(0f, surfaceY - transform.position.y);
        currentDrain = Mathf.Min(maxDrainPerSecond, baseDrainPerSecond + currentDepth * extraDrainPerUnitDepth);
        currentHeat = Mathf.Max(0f, currentHeat - currentDrain * Time.deltaTime);

        if (currentHeat <= 0f)
            OnHeatDepleted?.Invoke();
    }

    // El helado del Cientista Louco (y la reaparición)
    public void RestoreFull()
    {
        currentHeat = maxHeat;
    }
}
