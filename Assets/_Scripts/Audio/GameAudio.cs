using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using System.Collections.Generic;

// Sonido del juego (13/12, a petición del usuario). Un solo objeto "Sonido" por escena.
// No cambia ningún otro sistema: solo escucha sus eventos y estados.
// - Música del nivel en bucle; dentro de un Checkpoint (Cientista Louco) pasa con fundido a la música de diálogo.
// - Jugador: andar y deslizar (bucles), saltar, aterrizar, peinarse (quieto) y dormir (bucle).
// - Mochila: abrir, purgar (rasgar pele). Interfaz: clic al pulsar un botón con el ratón.
// Todo se ajusta en el Inspector. Lo monta el menú Degelo → Montar sonido del juego.
public class GameAudio : MonoBehaviour
{
    [Header("Música")]
    [Tooltip("Música de fondo de este nivel (en bucle).")]
    public AudioClip levelMusic;
    [Tooltip("Música mientras el jugador está en un checkpoint (diálogos con el científico). Vacío = no cambia.")]
    public AudioClip checkpointMusic;
    [Range(0f, 1f)] public float musicVolume = 0.45f;
    [Tooltip("Segundos del fundido entre una música y otra.")]
    [Min(0.01f)] public float musicFade = 1.5f;

    [Header("Jugador")]
    public AudioClip walkLoop;
    [Range(0f, 1f)] public float walkVolume = 0.6f;
    public AudioClip slideLoop;
    [Range(0f, 1f)] public float slideVolume = 0.6f;
    public AudioClip jump;
    [Range(0f, 1f)] public float jumpVolume = 0.7f;
    public AudioClip land;
    [Range(0f, 1f)] public float landVolume = 0.7f;
    [Tooltip("Altura mínima de caída (unidades) para que suene el aterrizaje.")]
    [Min(0f)] public float minLandHeight = 0.3f;
    [Tooltip("Sonido de peinarse: suena una vez tras estar quieto este tiempo (antes de dormirse).")]
    public AudioClip combIdle;
    [Range(0f, 1f)] public float combVolume = 0.6f;
    [Min(0f)] public float secondsIdleToComb = 5f;
    public AudioClip sleepLoop;
    [Range(0f, 1f)] public float sleepVolume = 0.5f;
    [Header("Grupos (14/12): cada carpeta de Efectos suena entera a la vez")]
    [Tooltip("Agarrarse a una esquina/borde (Efectos/Agarre de esquina).")]
    public AudioClip[] ledgeGrab;
    [Range(0f, 1f)] public float ledgeGrabVolume = 0.7f;
    [Tooltip("Salto desde la pared (Efectos/Salto de pared). Si está vacío suena el salto normal.")]
    public AudioClip[] wallJumpGroup;
    [Range(0f, 1f)] public float wallJumpVolume = 0.7f;
    [Tooltip("En lo más alto del salto, cuando deja de subir y empieza a caer (Efectos/Mitad salto y mitad caida).")]
    public AudioClip[] jumpApex;
    [Range(0f, 1f)] public float jumpApexVolume = 0.6f;
    [Tooltip("Muerte por caída (Efectos/Muerte caida).")]
    public AudioClip[] fallDeath;
    [Range(0f, 1f)] public float fallDeathVolume = 0.8f;
    [Tooltip("Muerte por pinchos: se hincha y revienta (Efectos/Muerte globo).")]
    public AudioClip[] spikeDeath;
    [Range(0f, 1f)] public float spikeDeathVolume = 0.8f;

    [Tooltip("Velocidad del fundido de los bucles (volumen por segundo).")]
    [Min(0.1f)] public float loopFadeSpeed = 8f;

    [Header("Mochila e interfaz")]
    public AudioClip openBackpack;
    [Range(0f, 1f)] public float backpackVolume = 0.7f;
    [Tooltip("Al purgar un pingüino (picador de hielo).")]
    public AudioClip purge;
    [Range(0f, 1f)] public float purgeVolume = 0.8f;
    [Tooltip("Clics de ratón (se elige uno al azar) al pulsar un botón de la interfaz.")]
    public AudioClip[] clicks;
    [Range(0f, 1f)] public float clickVolume = 0.6f;

    [Header("Referencias (si están vacías se buscan solas)")]
    public PlayerController player;
    public BackpackUI backpackUI;

    private AudioSource musicA, musicB, walkSrc, slideSrc, sleepSrc, combSrc, sfxSrc;
    private PlayerRespawn respawn;
    private Rigidbody2D playerRb;
    private Collider2D playerCol;
    private Backpack backpack;
    private Checkpoint[] checkpoints;
    private bool wasBackpackOpen;
    private float idleTime;
    private bool combPlayed;
    private float checkpointBlend;
    private bool rising;             // subiendo tras un salto (para el sonido de lo más alto)   // 0 = música del nivel, 1 = música del checkpoint
    private readonly List<RaycastResult> uiHits = new List<RaycastResult>();

    private void Awake()
    {
        musicA = NewSource("Música nivel", levelMusic, true);
        musicB = NewSource("Música checkpoint", checkpointMusic, true);
        walkSrc = NewSource("Andar", walkLoop, true);
        slideSrc = NewSource("Deslizar", slideLoop, true);
        sleepSrc = NewSource("Dormir", sleepLoop, true);
        combSrc = NewSource("Peinar", combIdle, false);
        sfxSrc = NewSource("Efectos", null, false);
    }

    private AudioSource NewSource(string label, AudioClip clip, bool loop)
    {
        AudioSource s = gameObject.AddComponent<AudioSource>();
        s.playOnAwake = false;
        s.loop = loop;
        s.clip = clip;
        s.volume = 0f;
        s.spatialBlend = 0f;   // 2D
        s.ignoreListenerPause = true;
        return s;
    }

    private void Start()
    {
        if (player == null) player = FindAnyObjectByType<PlayerController>();
        if (backpackUI == null) backpackUI = FindAnyObjectByType<BackpackUI>(FindObjectsInactive.Include);
        if (player != null)
        {
            respawn = player.GetComponent<PlayerRespawn>();
            playerRb = player.GetComponent<Rigidbody2D>();
            playerCol = player.GetComponent<Collider2D>();
            backpack = player.GetComponentInParent<Backpack>();
            if (backpack == null) backpack = FindAnyObjectByType<Backpack>();
            player.OnStateChanged += HandleStateChanged;
            if (respawn != null)
            {
                respawn.OnLanded += HandleLanded;
                respawn.OnDied += HandleDied;
            }
        }
        if (backpack != null) backpack.OnPenguinPurged += HandlePurged;
        checkpoints = FindObjectsByType<Checkpoint>();

        if (levelMusic != null) { musicA.volume = musicVolume; musicA.Play(); }
        if (checkpointMusic != null) musicB.Play();
        foreach (AudioSource s in new[] { walkSrc, slideSrc, sleepSrc })
            if (s.clip != null) s.Play();
    }

    private void OnDestroy()
    {
        if (player != null) player.OnStateChanged -= HandleStateChanged;
        if (respawn != null)
        {
            respawn.OnLanded -= HandleLanded;
            respawn.OnDied -= HandleDied;
        }
        if (backpack != null) backpack.OnPenguinPurged -= HandlePurged;
    }

    private void HandleStateChanged(PlayerState previous, PlayerState next)
    {
        // Salto desde la pared, o salto normal (pasa a "en el aire" subiendo deprisa)
        bool jumped = next == PlayerState.WallJump
            || (next == PlayerState.Fall && playerRb != null && playerRb.linearVelocity.y > player.jumpForce * 0.5f);
        if (next == PlayerState.WallJump && HasClips(wallJumpGroup)) PlayGroup(wallJumpGroup, wallJumpVolume);
        else if (jumped) PlayOneShot(jump, jumpVolume);
        if (jumped) rising = true;
        if (next != PlayerState.Fall && next != PlayerState.WallJump) rising = false;

        // Agarrarse a un borde (no al pasar de colgado a subir)
        if (next == PlayerState.LedgeHang && previous != PlayerState.LedgeClimb)
            PlayGroup(ledgeGrab, ledgeGrabVolume);
    }

    private void HandleDied()
    {
        rising = false;
        if (respawn == null) return;
        if (respawn.LastDeathCause == DeathCause.Fall) PlayGroup(fallDeath, fallDeathVolume);
        else if (respawn.LastDeathCause == DeathCause.Spikes) PlayGroup(spikeDeath, spikeDeathVolume);
    }

    private static bool HasClips(AudioClip[] clips) => clips != null && clips.Length > 0;

    // Todos los sonidos del grupo a la vez
    private void PlayGroup(AudioClip[] clips, float volume)
    {
        if (clips == null) return;
        foreach (AudioClip c in clips) PlayOneShot(c, volume);
    }

    private void HandleLanded(float fallen)
    {
        // Si la caída mata, suena el grupo de muerte por caída en vez del aterrizaje
        bool fatal = respawn != null && respawn.fatalFallHeight > 0f && fallen > respawn.fatalFallHeight;
        if (fallen >= minLandHeight && !fatal) PlayOneShot(land, landVolume);
    }

    private void HandlePurged(PenguinData penguin, bool wasInfiltrator) => PlayOneShot(purge, purgeVolume);

    private void PlayOneShot(AudioClip clip, float volume)
    {
        if (clip != null) sfxSrc.PlayOneShot(clip, volume);
    }

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;
        UpdateMusic(dt);
        UpdatePlayerLoops(dt);
        UpdateJumpApex();
        UpdateBackpack();
        UpdateClicks();
    }

    private void UpdateMusic(float dt)
    {
        float target = InCheckpoint() && checkpointMusic != null ? 1f : 0f;
        checkpointBlend = Mathf.MoveTowards(checkpointBlend, target, dt / musicFade);
        if (levelMusic != null) musicA.volume = musicVolume * (1f - checkpointBlend);
        if (checkpointMusic != null) musicB.volume = musicVolume * checkpointBlend;
    }

    private bool InCheckpoint()
    {
        if (playerCol == null || checkpoints == null) return false;
        Bounds b = playerCol.bounds;
        foreach (Checkpoint c in checkpoints)
        {
            if (c == null || !c.isActiveAndEnabled) continue;
            Collider2D col = c.GetComponent<Collider2D>();
            if (col != null && col.enabled && col.bounds.Intersects(b)) return true;
        }
        return false;
    }

    private void UpdatePlayerLoops(float dt)
    {
        bool active = player != null && player.isActiveAndEnabled && Time.timeScale > 0f
                      && (respawn == null || !respawn.IsDead);
        PlayerState state = player != null ? player.CurrentState : PlayerState.Idle;
        bool asleep = active && player.IsAsleep;

        Fade(walkSrc, active && state == PlayerState.Walk && player.IsGrounded ? walkVolume : 0f, dt);
        Fade(slideSrc, active && state == PlayerState.WallSlide ? slideVolume : 0f, dt);
        Fade(sleepSrc, asleep ? sleepVolume : 0f, dt);

        // Peinarse: una vez por cada rato quieto, antes de dormirse
        if (active && state == PlayerState.Idle && !asleep)
        {
            idleTime += Time.deltaTime;
            if (!combPlayed && combIdle != null && idleTime >= secondsIdleToComb)
            {
                combPlayed = true;
                combSrc.volume = combVolume;
                combSrc.Play();
            }
        }
        else
        {
            idleTime = 0f;
            if (!asleep) combPlayed = false;
            if (combSrc.isPlaying) combSrc.Stop();
        }
    }

    private void UpdateJumpApex()
    {
        if (!rising || playerRb == null) return;
        if (playerRb.linearVelocity.y <= 0f)
        {
            rising = false;
            PlayGroup(jumpApex, jumpApexVolume);
        }
    }

    private void Fade(AudioSource s, float target, float dt)
    {
        if (s.clip == null) return;
        s.volume = Mathf.MoveTowards(s.volume, target, loopFadeSpeed * dt);
    }

    private void UpdateBackpack()
    {
        bool open = backpackUI != null && backpackUI.IsOpen;
        if (open && !wasBackpackOpen) PlayOneShot(openBackpack, backpackVolume);
        wasBackpackOpen = open;
    }

    private void UpdateClicks()
    {
        if (clicks == null || clicks.Length == 0) return;
        Mouse mouse = Mouse.current;
        if (mouse == null || !mouse.leftButton.wasPressedThisFrame || EventSystem.current == null) return;

        var data = new PointerEventData(EventSystem.current) { position = mouse.position.ReadValue() };
        uiHits.Clear();
        EventSystem.current.RaycastAll(data, uiHits);
        foreach (RaycastResult hit in uiHits)
        {
            Selectable sel = hit.gameObject.GetComponentInParent<Selectable>();
            if (sel != null && sel.interactable)
            {
                AudioClip clip = clicks[Random.Range(0, clicks.Length)];
                PlayOneShot(clip, clickVolume);
                return;
            }
        }
    }
}
