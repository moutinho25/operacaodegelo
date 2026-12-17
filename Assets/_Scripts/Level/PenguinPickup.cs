using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using TMPro;

// Pingüino esperando rescate en una cornisa (sección 7 del documento de diseño).
// Al acercarse, el jugador pulsa el botón de agarrar (E / botón izquierdo del mando): se coloca al lado,
// lo mete en el saco (animación) y el pingüino desaparece cuando el saco ya lo tapa.
// Si el jugador muere ANTES de llegar a otro checkpoint y pierde a este pingüino,
// el pingüino vuelve a aparecer en su sitio para poder rescatarlo otra vez.
// Si se purga de la mochila, también vuelve a su sitio (returnAfterPurge): es el pingüino de verdad, siempre sano.
// Necesita un Collider2D marcado como "Is Trigger" (algo más grande que el pingüino).
[RequireComponent(typeof(Collider2D))]
public class PenguinPickup : MonoBehaviour
{
    [Tooltip("Volver a aparecer si se pierde al morir sin haber llegado a un checkpoint nuevo.")]
    public bool respawnIfLost = true;
    [Tooltip("Al purgarlo de la mochila, vuelve a aparecer aquí (sano) para poder ir a buscarlo. Solo en el mismo nivel donde se rescató.")]
    public bool returnAfterPurge = true;

    [Tooltip("Especie del pingüino (solo cambia el aspecto).")]
    public PenguinSpecies species = PenguinSpecies.Adelie;
    [Tooltip("Elegir una especie al azar al empezar (ignora la de arriba).")]
    public bool randomSpecies;
    [Tooltip("Random = según la probabilidad de InfiltratorRules. Antes del primer checkpoint siempre es sano (regla de justicia).")]
    public InfiltratorMode infiltratorMode = InfiltratorMode.Random;

    [Header("Aviso de la tecla")]
    [Tooltip("Texto que sale encima del pingüino cuando el jugador está cerca.")]
    public string keyHint = "[E]";
    [Tooltip("Altura del aviso por encima del dibujo del pingüino (unidades).")]
    public float hintHeight = 0.25f;
    [Tooltip("Tamaño de la letra del aviso.")]
    [Min(0.1f)] public float hintFontSize = 2.5f;
    public Color hintColor = Color.white;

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
    [Tooltip("Con mando, alto del dibujo del cuadrado.")]
    [Min(0.05f)] public float padIconHeight = 0.45f;
    private TextMeshPro hint;
    private SpriteRenderer padIcon;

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
        EndHeld();
        playerInRange = null;
        rescuing = false;
    }

    private void Update()
    {
        ShowHint(playerInRange != null && !rescuing && Time.timeScale > 0f);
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
            pc.PlaceForAction(penguinX + side * playerAnim.RescueStandDistance, -side);
            playerAnim.PlayRescue();
            BeginHeld(playerAnim);

            // Sigue al dibujo del protagonista (no a un reloj aparte): la corrutina continúa después de los Update,
            // así que el pingüino y el saco cambian siempre en el mismo fotograma de pantalla.
            float t = 0f;
            while (playerAnim.IsRescuing && playerAnim.RescueFrame < playerAnim.rescuePenguinGoneFrame)
            {
                if (respawn != null && respawn.IsDead) { EndHeld(); rescuing = false; yield break; }
                FollowSack(playerAnim, t);
                yield return null;
                t += Time.deltaTime;
            }
            EndHeld();   // su sitio de siempre, por si se pierde y vuelve a aparecer (aquí ya se oculta)
        }
        rescuing = false;
        DoRescue(backpack, respawn);
    }

    // Dibujo del pingüino que se ve (el del hijo Visual). Puede no haber.
    private SpriteRenderer VisibleRenderer()
    {
        NpcPenguinAnimator anim = GetComponent<NpcPenguinAnimator>();
        if (anim != null && anim.spriteRenderer != null) return anim.spriteRenderer;
        foreach (SpriteRenderer sr in GetComponentsInChildren<SpriteRenderer>())
            if (sr.enabled) return sr;
        return null;
    }

    // Aviso (tecla E o cuadrado del mando) encima del pingüino (se crea la primera vez que hace falta)
    private void ShowHint(bool show)
    {
        if (!show) { if (hint != null) hint.gameObject.SetActive(false); return; }
        if (hint == null)
        {
            GameObject go = new GameObject("Aviso agarrar");
            go.transform.SetParent(transform, false);
            hint = go.AddComponent<TextMeshPro>();
            hint.alignment = TextAlignmentOptions.Center;
            hint.textWrappingMode = TextWrappingModes.NoWrap;
            hint.sortingOrder = 100;   // por delante del escenario
            padIcon = new GameObject("Cuadrado").AddComponent<SpriteRenderer>();
            padIcon.transform.SetParent(go.transform, false);
            padIcon.sprite = PadIcons.Get("Q");
            padIcon.sortingOrder = 100;
        }
        bool pad = GameInput.UsingGamepad && padIcon.sprite != null;
        hint.text = pad ? "" : keyHint;   // con mando, solo el cuadrado
        padIcon.enabled = pad;
        if (pad)
        {
            padIcon.transform.localPosition = new Vector3(0f, padIconHeight * 0.3f, 0f);
            padIcon.transform.localScale = Vector3.one * (padIconHeight / padIcon.sprite.bounds.size.y);
        }
        hint.fontSize = hintFontSize;
        hint.color = hintColor;
        SpriteRenderer sr = GetComponentInChildren<SpriteRenderer>();
        float top = sr != null ? sr.bounds.max.y : transform.position.y + 0.5f;
        hint.transform.position = new Vector3(CenterX(), top + hintHeight, transform.position.z);
        hint.transform.rotation = Quaternion.identity;
        // Tamaño fijo y sin voltear aunque el pingüino esté escalado o mirando al otro lado
        Vector3 ps = transform.lossyScale;
        hint.transform.localScale = new Vector3(ps.x != 0f ? 1f / ps.x : 1f, ps.y != 0f ? 1f / ps.y : 1f, 1f);
        hint.gameObject.SetActive(true);
    }

    // Centro horizontal del pingüino: su pivote (los pies), que no cambia aunque esté saludando
    private float CenterX()
    {
        SpriteRenderer sr = VisibleRenderer();
        return sr != null ? sr.transform.position.x : transform.position.x;
    }

    // --- Pingüino acompañando al saco mientras lo guardan (solo se mueve el dibujo, no el trigger) ---
    private SpriteRenderer held;        // null = no lo están guardando
    private Vector3 heldRestPosition;   // local
    private Vector3 heldRestScale;
    private int heldRestOrder;
    private int heldRestLayer;

    private void BeginHeld(PlayerAnimator playerAnim)
    {
        held = VisibleRenderer();
        // Si el dibujo está en el propio objeto, no se mueve (movería también el trigger)
        if (held != null && held.transform == transform) held = null;
        if (held == null) return;

        heldRestPosition = held.transform.localPosition;
        heldRestScale = held.transform.localScale;
        heldRestOrder = held.sortingOrder;
        heldRestLayer = held.sortingLayerID;
        held.sortingLayerID = playerAnim.spriteRenderer.sortingLayerID;
        held.sortingOrder = playerAnim.spriteRenderer.sortingOrder + playerAnim.rescuePenguinOrder;

        NpcPenguinAnimator anim = GetComponent<NpcPenguinAnimator>();
        if (anim != null) anim.SetHeld(true);   // sin saludar: el ala asomaría por fuera del saco
    }

    private void FollowSack(PlayerAnimator playerAnim, float time)
    {
        if (held == null) return;
        playerAnim.GetRescuePenguinPose(out Vector2 target, out float scale);
        Vector3 rest = held.transform.parent.TransformPoint(heldRestPosition);
        float blend = playerAnim.rescuePenguinBlendTime > 0f ? Mathf.Clamp01(time / playerAnim.rescuePenguinBlendTime) : 1f;
        held.transform.position = Vector3.Lerp(rest, new Vector3(target.x, target.y, rest.z), blend);
        held.transform.localScale = new Vector3(heldRestScale.x * scale, heldRestScale.y * scale, heldRestScale.z);
    }

    private void EndHeld()
    {
        if (held == null) return;
        held.transform.localPosition = heldRestPosition;
        held.transform.localScale = heldRestScale;
        held.sortingOrder = heldRestOrder;
        held.sortingLayerID = heldRestLayer;
        held = null;

        NpcPenguinAnimator anim = GetComponent<NpcPenguinAnimator>();
        if (anim != null) anim.SetHeld(false);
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

        Listen(backpack, respawn);

        gameObject.SetActive(false);
    }

    // ---- Guardado ----
    public string SaveKey => SaveGame.KeyFor(gameObject.scene.name, transform.position);
    // Pingüino que está en la mochila gracias a este rescate (null si no)
    public PenguinData RescuedPenguin => rescuedPenguin;

    // Al cargar partida: este pingüino ya estaba en la mochila. Queda oculto, y si se pierde al morir vuelve a aparecer
    public void RestoreRescued(Backpack backpack, PenguinData penguin)
    {
        rescuedPenguin = penguin;
        Listen(backpack, backpack.GetComponent<PlayerRespawn>());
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
        if (!respawnIfLost || !lost.Contains(rescuedPenguin)) return;

        Checkpoint current = rescuedRespawn != null ? rescuedRespawn.CurrentCheckpoint : null;
        if (current != checkpointAtRescue) return;

        StopListening();
        gameObject.SetActive(true);
    }

    // Purgado: aquí sigue el pingüino de verdad (uno nuevo y sano, de la misma especie)
    private void HandlePurged(PenguinData penguin, bool wasInfiltrator)
    {
        if (!returnAfterPurge || penguin != rescuedPenguin) return;

        StopListening();
        species = penguin.Species;
        rescuedPenguin = null;
        infiltratorMode = InfiltratorMode.AlwaysHealthy;
        gameObject.SetActive(true);
        NpcPenguinAnimator anim = GetComponent<NpcPenguinAnimator>();
        if (anim != null) anim.SetSpecies(species);
    }

    // Se suscribe al rescatarlo (y no en OnEnable) porque el objeto queda desactivado
    private void Listen(Backpack backpack, PlayerRespawn respawn)
    {
        StopListening();
        rescuedBy = backpack;
        rescuedRespawn = respawn;
        checkpointAtRescue = respawn != null ? respawn.CurrentCheckpoint : null;
        rescuedBy.OnPenguinsLostOnDeath += HandlePenguinsLost;
        rescuedBy.OnPenguinPurged += HandlePurged;
    }

    private void StopListening()
    {
        if (rescuedBy != null)
        {
            rescuedBy.OnPenguinsLostOnDeath -= HandlePenguinsLost;
            rescuedBy.OnPenguinPurged -= HandlePurged;
        }
        rescuedBy = null;
    }
}
