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
    [Tooltip("Rasgos que desbloquea el informe del Cientista Louco la primera vez que se llega.")]
    public List<PenguinTrait> traitsToUnlock = new List<PenguinTrait>();

    [Header("Colores (greybox)")]
    public Color inactiveColor = new Color(0.5f, 0.5f, 0.5f);
    public Color activeColor = new Color(0.3f, 0.7f, 1f);

    [Header("Eventos")]
    [Tooltip("Se lanza solo la primera vez que el jugador llega. Ahora muestra el aviso del informe (MessagePopup.Show); en el paso 7, el diálogo.")]
    public UnityEvent onFirstVisit;

    private SpriteRenderer spriteRenderer;
    private bool visited;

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

        if (!GetComponent<Collider2D>().isTrigger)
            Debug.LogWarning("Checkpoint: el Collider2D debe tener 'Is Trigger' marcado.", this);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        PlayerRespawn player = other.GetComponentInParent<PlayerRespawn>();
        if (player == null || player.IsDead) return;

        player.SetCheckpoint(this);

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

            // El informe desbloquea los rasgos antes de avisar (así el mensaje ya los puede usar)
            TraitUnlocks traits = player.GetComponent<TraitUnlocks>();
            if (traits != null)
                foreach (PenguinTrait trait in traitsToUnlock)
                    traits.Unlock(trait);

            onFirstVisit.Invoke();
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
