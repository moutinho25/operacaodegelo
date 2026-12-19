using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

// Checkpoint del Cientista Louco (sección 10 del documento de diseño).
// Al tocarlo, guarda el punto de reaparición y restaura el calor (el helado).
// Necesita un Collider2D marcado como "Is Trigger".
[RequireComponent(typeof(Collider2D))]
public class Checkpoint : MonoBehaviour
{
    [Tooltip("Punto exacto de reaparición. Si está vacío, se usa la posición del checkpoint.")]
    public Transform spawnPoint;
    [Tooltip("Restaurar el calor al 100 % al llegar (el helado del Cientista Louco).")]
    public bool restoresHeat = true;
    [Tooltip("Ya no se usa: los rasgos los desbloquean los diálogos (ScientistDialog).")]
    public List<PenguinTrait> traitsToUnlock = new List<PenguinTrait>();

    [Header("Colores (greybox)")]
    public Color inactiveColor = new Color(0.5f, 0.5f, 0.5f);
    public Color activeColor = new Color(0.3f, 0.7f, 1f);

    [Header("Eventos")]
    [Tooltip("Ya no se usa: los diálogos están en Resources/Dialogos (ScientistDialog).")]
    public UnityEvent onFirstVisit;

    private SpriteRenderer spriteRenderer;
    private bool visited;
    private IceCreamMachine iceCream;

    public Vector2 SpawnPosition => spawnPoint != null ? (Vector2)spawnPoint.position : (Vector2)transform.position;

    // Al añadir el componente en el editor, marca el collider como trigger
    private void Reset()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        SetActiveVisual(false);
        iceCream = GetComponent<IceCreamMachine>();
        if (iceCream == null) iceCream = gameObject.AddComponent<IceCreamMachine>();

        if (!GetComponent<Collider2D>().isTrigger)
            Debug.LogWarning("Checkpoint: el Collider2D debe tener 'Is Trigger' marcado.", this);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        PlayerRespawn player = other.GetComponentInParent<PlayerRespawn>();
        if (player == null || player.IsDead) return;

        player.SetCheckpoint(this);
        iceCream.Play();   // sale el helado de la máquina

        if (restoresHeat)
        {
            HeatStamina heat = player.GetComponent<HeatStamina>();
            if (heat != null) heat.RestoreFull();
        }

        // Dentro del checkpoint no hay contagio
        Contagion contagion = player.GetComponent<Contagion>();
        if (contagion != null) contagion.SetInCheckpoint(true);

        if (!visited)
        {
            visited = true;

            // El diálogo que toca (por orden de llegada) desbloquea sus rasgos. Si ya se han dado todos, no dice nada.
            ScientistDialog.TryStart(player);
        }

        // Guarda la partida (sitio, mochila, rasgos...): el juego se abrirá aquí la próxima vez
        SaveGame.Save(player, this);
    }

    public bool Visited => visited;
    // Al cargar partida: ya visitado (no repite el informe)
    public void MarkVisited() => visited = true;
    // Identificador para el guardado: escena + posición redondeada
    public string SaveKey => SaveGame.KeyFor(gameObject.scene.name, transform.position);

    // Al salir del checkpoint, los infiltrados de la mochila empiezan a contagiar.
    // Si el jugador ha muerto dentro, no cuenta como salida (reaparece en el checkpoint).
    private void OnTriggerExit2D(Collider2D other)
    {
        PlayerRespawn player = other.GetComponentInParent<PlayerRespawn>();
        if (player == null || player.IsDead) return;

        Contagion contagion = player.GetComponent<Contagion>();
        if (contagion != null) contagion.SetInCheckpoint(false);
    }

    public void SetActiveVisual(bool active)
    {
        if (spriteRenderer != null)
            spriteRenderer.color = active ? activeColor : inactiveColor;
    }
}
