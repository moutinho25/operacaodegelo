using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

// Pingüino esperando rescate en una cornisa (sección 7 del documento de diseño).
// Al acercarse, el jugador pulsa el botón de agarrar (E / botón izquierdo del mando): se coloca al lado,
// lo mete en el saco (animación) y el pingüino desaparece cuando el saco ya lo tapa.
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

    // Botón de agarrar pingüinos (uno para todos)
    private static InputAction grabAction;
    private Backpack playerInRange;
    private bool rescuing;

    // Al dar a Play se crea de nuevo (lo estático sobrevive entre partidas en el editor)
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        grabAction?.Dispose();
        grabAction = null;
    }

    private static InputAction GrabAction
    {
        get
        {
            // Al volver a dar a Play (sin recarga de dominio) la acción puede quedar apagada: se enciende otra vez
            if (grabAction != null && !grabAction.enabled) grabAction.Enable();
            if (grabAction == null)
            {
                grabAction = new InputAction("Agarrar pingüino", InputActionType.Button);
                grabAction.AddBinding("<Keyboard>/e");
                grabAction.AddBinding("<Gamepad>/buttonWest");
                grabAction.Enable();
            }
            return grabAction;
        }
    }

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

    // Recordar si el jugador está cerca (dentro del trigger)
    private void OnTriggerStay2D(Collider2D other)
    {
        Backpack b = other.GetComponentInParent<Backpack>();
        if (b != null) playerInRange = b;
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.GetComponentInParent<Backpack>() == playerInRange) playerInRange = null;
    }

    private void OnDisable()
    {
        playerInRange = null;
        rescuing = false;
    }

    private void Update()
    {
        if (rescuing || playerInRange == null || Time.timeScale == 0f) return;
        if (GrabAction.WasPressedThisFrame()) StartCoroutine(RescueRoutine(playerInRange));
    }

    // Coloca al jugador al lado, reproduce la animación del saco y, cuando el saco lo tapa, lo guarda
    private IEnumerator RescueRoutine(Backpack backpack)
    {
        PlayerRespawn respawn = backpack.GetComponent<PlayerRespawn>();
        if (respawn != null && respawn.IsDead) yield break;
        PlayerController pc = backpack.GetComponent<PlayerController>();
        if (pc != null && pc.CurrentState != PlayerState.Idle && pc.CurrentState != PlayerState.Walk) yield break;   // solo en el suelo

        // ¿Cabe? (especie al azar llena: se cambia a otra con hueco)
        // Especie llena: se cambia a otra con hueco; solo falla si la mochila está llena del todo
        if (rescuedPenguin == null && !backpack.HasRoomFor(species)) PickSpeciesWithRoom(backpack);
        if (rescuedPenguin == null ? !backpack.HasRoomFor(species) : !backpack.HasRoomFor(rescuedPenguin.Species))
        {
            Debug.Log("PenguinPickup: la mochila no tiene sitio para " + name, this);
            yield break;
        }

        rescuing = true;
        PlayerAnimator playerAnim = backpack.GetComponentInChildren<PlayerAnimator>();
        if (pc != null && playerAnim != null && playerAnim.HasRescueAnimation)
        {
            // Siempre a la misma distancia del pingüino, en el lado donde estaba, mirándolo
            float penguinX = CenterX();
            Collider2D pcCol = pc.GetComponent<Collider2D>();
            float playerX = pcCol != null ? pcCol.bounds.center.x : pc.transform.position.x;
            int side = playerX >= penguinX ? 1 : -1;
            pc.PlaceForAction(penguinX + side * playerAnim.rescueStandDistance, -side);
            playerAnim.PlayRescue();

            float t = 0f;
            while (t < playerAnim.RescueHideTime)
            {
                if (respawn != null && respawn.IsDead) { rescuing = false; yield break; }
                yield return null;
                t += Time.deltaTime;
            }
        }
        rescuing = false;
        DoRescue(backpack, respawn);
    }

    // Centro horizontal del dibujo del pingüino (o del objeto si no tiene dibujo)
    private float CenterX()
    {
        SpriteRenderer sr = GetComponentInChildren<SpriteRenderer>();
        return sr != null ? sr.bounds.center.x : transform.position.x;
    }

    private void DoRescue(Backpack backpack, PlayerRespawn respawn)
    {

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
