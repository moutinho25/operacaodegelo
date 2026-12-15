using System.Collections;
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
    [Tooltip("Música que suena mientras se ve el vídeo de introducción (el vídeo va sin sonido).")]
    public AudioClip introMusic;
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
    [Tooltip("Velocidad del fundido de los bucles (volumen por segundo).")]
    [Min(0.1f)] public float loopFadeSpeed = 8f;

    [Header("Muertes (vacío = Resources/Muertes)")]
    [Tooltip("Explosión de la muerte por pinchos.")]
    public AudioClip spikeDeath;
    [Range(0f, 1f)] public float spikeDeathVolume = 0.8f;
    [Tooltip("Fotograma (empezando en 1) de la muerte por pinchos en el que revienta: ahí suena la explosión.")]
    [Min(1)] public int spikeExplosionFrame = 6;
    public AudioClip fallDeath;
    [Range(0f, 1f)] public float fallDeathVolume = 0.8f;
    [Tooltip("Fotograma (empezando en 1) de la muerte por caída en el que empieza su sonido. 1 = al estrellarse.")]
    [Min(1)] public int fallDeathFrame = 1;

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

    private AudioSource musicA, musicB, musicIntro, walkSrc, slideSrc, sleepSrc, combSrc, sfxSrc, jumpSrc, deathSrc;
    private float jumpStart, spikeStart, fallStart;   // silencio inicial de cada archivo, que se salta
    private PlayerRespawn respawn;
    private Collider2D playerCol;
    private Backpack backpack;
    private Checkpoint[] checkpoints;
    private bool wasBackpackOpen;
    private float idleTime;
    private bool combPlayed;
    private float checkpointBlend;   // 0 = música del nivel, 1 = música del checkpoint
    private readonly List<RaycastResult> uiHits = new List<RaycastResult>();

    private void Awake()
    {
        musicA = NewSource("Música nivel", levelMusic, true);
        musicB = NewSource("Música checkpoint", checkpointMusic, true);
        musicIntro = NewSource("Música vídeo", introMusic, true);
        walkSrc = NewSource("Andar", walkLoop, true);
        slideSrc = NewSource("Deslizar", slideLoop, true);
        sleepSrc = NewSource("Dormir", sleepLoop, true);
        combSrc = NewSource("Peinar", combIdle, false);
        sfxSrc = NewSource("Efectos", null, false);
        sfxSrc.volume = 1f;   // PlayOneShot multiplica por este volumen: con 0 no se oía ningún efecto
        jumpSrc = NewSource("Saltar", null, false);
        deathSrc = NewSource("Muerte", null, false);
        LoadDeathSounds();
    }

    private void LoadDeathSounds()
    {
        if (spikeDeath == null) spikeDeath = Resources.Load<AudioClip>("Muertes/MuertePinchos");
        if (fallDeath == null) fallDeath = Resources.Load<AudioClip>("Muertes/MuerteCaida");
        jumpStart = PauseMenu.FindSoundStart(jump);
        spikeStart = PauseMenu.FindSoundStart(spikeDeath);
        fallStart = PauseMenu.FindSoundStart(fallDeath);
    }

    // Reproduce un sonido desde donde empieza a oírse, para que no llegue tarde
    private static void PlayFrom(AudioSource src, AudioClip clip, float volume, float start)
    {
        if (clip == null) return;
        src.clip = clip;
        src.volume = volume * SoundOptions.SfxVolume;
        src.Play();
        src.time = Mathf.Clamp(start, 0f, Mathf.Max(0f, clip.length - 0.05f));
    }

    private void HandleDied()
    {
        PlayerAnimator anim = player.GetComponentInChildren<PlayerAnimator>();
        if (respawn.LastDeathCause == DeathCause.Fall)
        {
            float delay = anim != null && anim.HasFallDeathAnimation ? (fallDeathFrame - 1) / anim.fallDeathFps : 0f;
            StartCoroutine(PlayDeath(fallDeath, fallDeathVolume, fallStart, delay));
        }
        else if (respawn.LastDeathCause == DeathCause.Spikes)
        {
            float delay = anim != null && anim.HasSpikeDeathAnimation ? (spikeExplosionFrame - 1) / anim.spikeDeathFps : 0f;
            StartCoroutine(PlayDeath(spikeDeath, spikeDeathVolume, spikeStart, delay));
        }
    }

    // Espera hasta el fotograma elegido y entonces suena
    private IEnumerator PlayDeath(AudioClip clip, float volume, float start, float delay)
    {
        if (delay > 0f) yield return new WaitForSeconds(delay);
        PlayFrom(deathSrc, clip, volume, start);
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
            playerCol = player.GetComponent<Collider2D>();
            backpack = player.GetComponentInParent<Backpack>();
            if (backpack == null) backpack = FindAnyObjectByType<Backpack>();
            player.OnJumped += HandleJumped;
            if (respawn != null) { respawn.OnLanded += HandleLanded; respawn.OnDied += HandleDied; }
        }
        if (backpack != null) backpack.OnPenguinPurged += HandlePurged;
        checkpoints = FindObjectsByType<Checkpoint>();

        if (levelMusic != null) { musicA.volume = musicVolume * SoundOptions.EffectiveMusic; musicA.Play(); }
        if (checkpointMusic != null) musicB.Play();
        foreach (AudioSource s in new[] { walkSrc, slideSrc, sleepSrc })
            if (s.clip != null) s.Play();
    }

    private void OnDestroy()
    {
        if (player != null) player.OnJumped -= HandleJumped;
        if (respawn != null) { respawn.OnLanded -= HandleLanded; respawn.OnDied -= HandleDied; }
        if (backpack != null) backpack.OnPenguinPurged -= HandlePurged;
    }

    private void HandleJumped() => PlayFrom(jumpSrc, jump, jumpVolume, jumpStart);

    private void HandleLanded(float fallen)
    {
        // Si la caída mata, suena la muerte por caída en vez del aterrizaje
        if (respawn.fatalFallHeight > 0f && fallen > respawn.fatalFallHeight) return;
        if (fallen >= minLandHeight) PlayOneShot(land, landVolume);
    }

    private void HandlePurged(PenguinData penguin, bool wasInfiltrator) => PlayOneShot(purge, purgeVolume);

    private void PlayOneShot(AudioClip clip, float volume)
    {
        if (clip != null) sfxSrc.PlayOneShot(clip, volume * SoundOptions.SfxVolume);
    }

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;
        UpdateMusic(dt);
        UpdatePlayerLoops(dt);
        UpdateBackpack();
        UpdateClicks();
    }

    private void UpdateMusic(float dt)
    {
        // Vídeo de introducción: solo suena su música; al acabar, la del nivel empieza desde el principio
        bool intro = introMusic != null && IntroVideo.IsPlaying;
        if (intro)
        {
            if (!musicIntro.isPlaying) musicIntro.Play();
            musicIntro.volume = musicVolume * SoundOptions.EffectiveMusic;
            musicA.volume = musicB.volume = 0f;
            return;
        }
        if (musicIntro.isPlaying)
        {
            musicIntro.Stop();
            if (levelMusic != null) musicA.Play();
        }

        float target = InCheckpoint() && checkpointMusic != null ? 1f : 0f;
        checkpointBlend = Mathf.MoveTowards(checkpointBlend, target, dt / musicFade);
        if (levelMusic != null) musicA.volume = musicVolume * SoundOptions.EffectiveMusic * (1f - checkpointBlend);
        if (checkpointMusic != null) musicB.volume = musicVolume * SoundOptions.EffectiveMusic * checkpointBlend;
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
                combSrc.volume = combVolume * SoundOptions.SfxVolume;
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

    private void Fade(AudioSource s, float target, float dt)
    {
        if (s.clip == null) return;
        s.volume = Mathf.MoveTowards(s.volume, target * SoundOptions.SfxVolume, loopFadeSpeed * dt);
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
