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
public partial class GameAudio : MonoBehaviour   // sigue en GameAudioExtras.cs
{
    [Header("Música")]
    [Tooltip("Música de fondo de este nivel (en bucle). Si existe Resources/Musica/(nombre de la escena), se usa esa en su lugar.")]
    public AudioClip levelMusic;
    [Tooltip("Música antigua de los checkpoints. Desde el 17/12 los diálogos usan la música de la pausa; solo suena si se marca la casilla de abajo.")]
    public AudioClip checkpointMusic;
    public bool checkpointMusicInside = false;
    [Tooltip("Música que suena mientras se ve el vídeo de introducción (el vídeo va sin sonido).")]
    public AudioClip introMusic;
    [Range(0f, 1f)] public float musicVolume = 0.45f;
    [Tooltip("Segundos del fundido entre una música y otra.")]
    [Min(0.01f)] public float musicFade = 1.5f;

    [Header("Ambiente")]
    [Tooltip("Sonido de fondo del lugar (cueva), en bucle por debajo de la música. Vacío = Resources/Ambiente/(nombre de la escena) y, si no hay, Caverna.")]
    public AudioClip ambienceClip;
    [Tooltip("Volumen del ambiente. También le afecta el volumen de Sons de las opciones.")]
    [Range(0f, 1f)] public float backgroundVolume = 0.12f;   // 17/12: antes ambienceVolume 0,5 (muy fuerte)

    [Header("Jugador")]
    [Tooltip("Pasos, uno por pisada y en orden (1, 2, 3, 4, 1...). Vacío = Resources/Pasos. Si hay pasos, el bucle de andar no suena.")]
    public AudioClip[] footsteps;
    [Range(0f, 1f)] public float footstepVolume = 0.35f;
    public AudioClip walkLoop;
    [Range(0f, 1f)] public float walkVolume = 0.6f;
    public AudioClip slideLoop;
    [Range(0f, 1f)] public float slideVolume = 0.6f;
    public AudioClip jump;
    [Range(0f, 1f)] public float jumpVolume = 0.7f;
    [Tooltip("Quejidos del pingüino: en cada salto suena uno al azar junto al sonido de salto, sin repetir el anterior. Vacío = Resources/Quejidos.")]
    public AudioClip[] jumpVoices;
    [Range(0f, 1f)] public float jumpVoiceVolume = 0.6f;
    [Tooltip("Al agarrarse a una esquina. Vacío = el mismo sonido del salto.")]
    public AudioClip ledgeGrab;
    [Range(0f, 1f)] public float ledgeGrabVolume = 0.7f;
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
    public AudioClip heatDeath;
    [Range(0f, 1f)] public float heatDeathVolume = 0.8f;
    [Tooltip("Fotograma (empezando en 1) de la muerte por calor en el que empieza su sonido.")]
    [Min(1)] public int heatDeathFrame = 1;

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

    private AudioSource ambienceSrc, musicA, musicB, musicIntro, walkSrc, slideSrc, sleepSrc, combSrc, sfxSrc, jumpSrc, deathSrc;
    private PlayerAnimator playerAnim;
    private AudioSource[] stepSrcs;   // uno por paso: el final de uno se puede solapar con el siguiente
    private float[] stepStarts;
    private int nextStep;
    private AudioSource voiceSrc;
    private float[] voiceStarts;
    private int lastVoice = -1;
    private float slideStart, ledgeGrabStart, jumpStart, spikeStart, fallStart, heatStart;   // silencio inicial de cada archivo, que se salta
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
        LoadLevelMusic();
        musicA = NewSource("Música nivel", levelMusic, true);
        musicB = NewSource("Música checkpoint", checkpointMusic, true);
        musicIntro = NewSource("Música vídeo", introMusic, true);
        // Cada nivel puede tener el suyo: Resources/Ambiente/<nombre de la escena>; si no hay, el de la cueva
        if (ambienceClip == null) ambienceClip = Resources.Load<AudioClip>("Ambiente/" + gameObject.scene.name);
        if (ambienceClip == null) ambienceClip = Resources.Load<AudioClip>("Ambiente/Caverna");
        ambienceSrc = NewSource("Ambiente", ambienceClip, true);
        walkSrc = NewSource("Andar", walkLoop, true);
        slideSrc = NewSource("Deslizar", slideLoop, true);
        sleepSrc = NewSource("Dormir", sleepLoop, true);
        combSrc = NewSource("Peinar", combIdle, false);
        sfxSrc = NewSource("Efectos", null, false);
        sfxSrc.volume = 1f;   // PlayOneShot multiplica por este volumen: con 0 no se oía ningún efecto
        jumpSrc = NewSource("Saltar", null, false);
        deathSrc = NewSource("Muerte", null, false);
        LoadDeathSounds();
        LoadFootsteps();
        LoadJumpVoices();
        LoadExtras();
    }

    private void LoadFootsteps()
    {
        if (footsteps == null || footsteps.Length == 0)
        {
            List<AudioClip> found = new List<AudioClip>();
            for (int i = 1; i <= 20; i++)
            {
                AudioClip c = Resources.Load<AudioClip>("Pasos/Paso_" + i);
                if (c == null) break;
                found.Add(c);
            }
            footsteps = found.ToArray();
        }
        stepSrcs = new AudioSource[footsteps.Length];
        stepStarts = new float[footsteps.Length];
        for (int i = 0; i < footsteps.Length; i++)
        {
            stepSrcs[i] = NewSource("Paso", footsteps[i], false);
            stepStarts[i] = PauseMenu.FindSoundStart(footsteps[i]);
        }
    }

    // Una pisada: el siguiente sonido de la lista, y al acabar vuelve al primero
    private void HandleFootstep()
    {
        if (footsteps.Length == 0 || !player.IsGrounded) return;
        PlayFrom(stepSrcs[nextStep], footsteps[nextStep], footstepVolume, stepStarts[nextStep]);
        nextStep = (nextStep + 1) % footsteps.Length;
    }

    private void LoadDeathSounds()
    {
        if (spikeDeath == null) spikeDeath = Resources.Load<AudioClip>("Muertes/MuertePinchos");
        if (fallDeath == null) fallDeath = Resources.Load<AudioClip>("Muertes/MuerteCaida");
        if (ledgeGrab == null) ledgeGrab = jump;
        slideStart = PauseMenu.FindSoundStart(slideLoop);
        jumpStart = PauseMenu.FindSoundStart(jump);
        ledgeGrabStart = ledgeGrab == jump ? jumpStart : PauseMenu.FindSoundStart(ledgeGrab);
        if (heatDeath == null) heatDeath = Resources.Load<AudioClip>("Muertes/MuerteCalor");
        heatStart = PauseMenu.FindSoundStart(heatDeath);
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
        else if (respawn.LastDeathCause == DeathCause.Heat)
        {
            float delay = anim != null && anim.DeathAnimationDuration(DeathCause.Heat) >= 0f ? (heatDeathFrame - 1) / anim.heatDeathFps : 0f;
            StartCoroutine(PlayDeath(heatDeath, heatDeathVolume, heatStart, delay));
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
            player.OnStateChanged += HandleStateChanged;
            playerAnim = player.GetComponentInChildren<PlayerAnimator>();
            if (playerAnim != null) playerAnim.OnFootstep += HandleFootstep;
            if (respawn != null) { respawn.OnLanded += HandleLanded; respawn.OnDied += HandleDied; }
        }
        if (backpack != null) backpack.OnPenguinPurged += HandlePurged;
        checkpoints = FindObjectsByType<Checkpoint>();
        StartExtras();

        if (levelMusic != null) { musicA.volume = musicVolume * SoundOptions.EffectiveMusic; musicA.Play(); }
        if (checkpointMusic != null) musicB.Play();
        if (ambienceClip != null) ambienceSrc.Play();
        foreach (AudioSource s in new[] { walkSrc, slideSrc, sleepSrc })
            if (s.clip != null) s.Play();
    }

    private void OnDestroy()
    {
        StopExtras();
        if (playerAnim != null) playerAnim.OnFootstep -= HandleFootstep;
        if (player != null) { player.OnJumped -= HandleJumped; player.OnStateChanged -= HandleStateChanged; }
        if (respawn != null) { respawn.OnLanded -= HandleLanded; respawn.OnDied -= HandleDied; }
        if (backpack != null) backpack.OnPenguinPurged -= HandlePurged;
    }

    private void HandleJumped()
    {
        PlayFrom(jumpSrc, jump, jumpVolume, jumpStart);

        // Quejido al azar, distinto del último
        if (jumpVoices.Length == 0) return;
        int i = Random.Range(0, jumpVoices.Length);
        if (i == lastVoice) i = (i + Random.Range(1, jumpVoices.Length)) % jumpVoices.Length;
        lastVoice = i;
        PlayFrom(voiceSrc, jumpVoices[i], jumpVoiceVolume, voiceStarts[i]);
    }

    private void LoadJumpVoices()
    {
        if (jumpVoices == null || jumpVoices.Length == 0)
        {
            List<AudioClip> found = new List<AudioClip>();
            for (int i = 1; i <= 20; i++)
            {
                AudioClip c = Resources.Load<AudioClip>("Quejidos/Salto_" + i);
                if (c == null) break;
                found.Add(c);
            }
            jumpVoices = found.ToArray();
        }
        voiceSrc = NewSource("Quejido", null, false);
        voiceStarts = new float[jumpVoices.Length];
        for (int i = 0; i < jumpVoices.Length; i++) voiceStarts[i] = PauseMenu.FindSoundStart(jumpVoices[i]);
    }

    // Agarrarse a una esquina: suena una vez al quedarse colgado
    private void HandleStateChanged(PlayerState previous, PlayerState next)
    {
        if (next == PlayerState.LedgeHang && previous != PlayerState.LedgeClimb)
            PlayFrom(jumpSrc, ledgeGrab, ledgeGrabVolume, ledgeGrabStart);
    }

    private void HandleLanded(float fallen)
    {
        // Si la caída mata, suena la muerte por caída en vez del aterrizaje
        if (respawn.fatalFallHeight > 0f && fallen > respawn.fatalFallHeight) return;
        if (fallen >= minLandHeight) PlayOneShot(land, landVolume);
    }

    private void HandlePurged(PenguinData penguin, bool wasInfiltrator) {
        if (!PlayPurgeClicks()) PlayOneShot(purge, purgeVolume);
    }

    private void PlayOneShot(AudioClip clip, float volume)
    {
        if (clip != null) sfxSrc.PlayOneShot(clip, volume * SoundOptions.SfxVolume);
    }

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;
        UpdateMusic(dt);
        UpdateAmbience(dt);
        UpdatePlayerLoops(dt);
        UpdateBackpack();
        UpdateClicks();
        UpdateExtras(dt);
    }

    private bool introPlayed;   // se ha visto el vídeo: al acabar, la música del nivel empieza de cero

    private void UpdateMusic(float dt)
    {
        // Vídeo de introducción: solo suena su música; al acabar, la del nivel empieza desde el principio
        if (IntroVideo.IsPlaying)
        {
            introPlayed = true;
            if (introMusic != null && !IntroVideo.WithSound && !musicIntro.isPlaying) musicIntro.Play();
            musicIntro.volume = musicVolume * SoundOptions.EffectiveMusic;
            musicA.volume = musicB.volume = tensionSrc.volume = 0f;
            return;
        }
        if (introPlayed)
        {
            introPlayed = false;
            musicIntro.Stop();
            if (levelMusic != null) musicA.Play();
        }

        float target = checkpointMusicInside && InCheckpoint() && checkpointMusic != null ? 1f : 0f;
        UpdateTension(dt);
        checkpointBlend = Mathf.MoveTowards(checkpointBlend, target, dt / musicFade);
        if (levelMusic != null) musicA.volume = musicVolume * SoundOptions.EffectiveMusic * (1f - checkpointBlend) * (1f - pauseBlend) * (1f - tensionBlend);
        if (checkpointMusic != null) musicB.volume = musicVolume * SoundOptions.EffectiveMusic * checkpointBlend * (1f - pauseBlend);
    }

    // Ambiente de la cueva: siempre por debajo de la música, menos durante el vídeo de introducción
    private void UpdateAmbience(float dt)
    {
        if (ambienceClip == null) return;
        float target = IntroVideo.Current != null ? 0f : backgroundVolume * SoundOptions.SfxVolume;
        ambienceSrc.volume = Mathf.MoveTowards(ambienceSrc.volume, target, dt / musicFade);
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

        Fade(walkSrc, footsteps.Length == 0 && active && state == PlayerState.Walk && player.IsGrounded ? walkVolume : 0f, dt);
        // Deslizar: cada vez empieza desde el principio del audio (si aún se oía el anterior, sigue)
        bool sliding = active && state == PlayerState.WallSlide;
        if (sliding && slideLoop != null && slideSrc.volume <= 0f) slideSrc.time = slideStart;
        Fade(slideSrc, sliding ? slideVolume : 0f, dt);
        Fade(sleepSrc, asleep ? sleepVolume : 0f, dt);

        // Peinarse: una vez por cada rato quieto, antes de dormirse
        if (active && state == PlayerState.Idle && !asleep && !ScientistDialog.Busy)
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
                // Los menús y la purga tienen su propio sonido
                if (PauseMenu.AnyOpen && menuClick != null) { PlayExtra(menuClick, menuClickVolume); return; }
                if (inspection != null && sel == inspection.purgeButton && purgeClickA != null) return;
                if (inspection != null && sel == inspection.CloseButton && backpackClose != null) { PlayExtra(backpackClose, backpackCloseVolume); return; }
                if (clicks == null || clicks.Length == 0) return;
                AudioClip clip = clicks[Random.Range(0, clicks.Length)];
                PlayOneShot(clip, clickVolume);
                return;
            }
        }
    }
}
