using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Segunda parte de GameAudio: audios de la entrega del 17/12 (AUDIOS/nuevos). Mismo objeto "Sonido" y mismo Inspector.
// Los archivos vacíos se cargan solos de Resources/Sonidos; los de ambiente, de Resources/Ambiente/Variaciones
// (cualquier audio que se añada a esa carpeta entra en el sorteo).
public partial class GameAudio
{
    [Header("Ambiente que va variando")]
    [Tooltip("Sonidos sueltos (agua, gotas, eco, viento, rata): de vez en cuando suena uno al azar. Vacío = Resources/Ambiente/Variaciones.")]
    public AudioClip[] variations;
    [Range(0f, 1f)] public float variationLevel = 0.15f;
    [Tooltip("Segundos de silencio entre uno y otro (mínimo y máximo).")]
    public Vector2 variationPause = new Vector2(6f, 16f);
    [Tooltip("Los sonidos largos (viento, gotas) suenan solo un trozo de esta duración, cada vez uno distinto.")]
    [Min(2f)] public float variationMaxSeconds = 14f;
    [Min(0.05f)] public float variationFade = 1.5f;

    [Header("Música de tensión")]
    [Tooltip("Sustituye a la música del nivel en los momentos de tensión. Vacío = Resources/Musica/(escena)_Tensao.")]
    public AudioClip tensionMusic;
    [Tooltip("Entra con la barra de calor por debajo de esta parte (o con un infiltrado contagiando).")]
    [Range(0f, 1f)] public float tensionHeatFrom = 0.35f;
    [Tooltip("Se va cuando el calor vuelve a subir por encima de esta parte.")]
    [Range(0f, 1f)] public float tensionHeatUntil = 0.5f;
    [Tooltip("Segundos que dura como mínimo, para que no entre y salga todo el rato.")]
    [Min(0f)] public float tensionMinSeconds = 8f;
    [Min(0.01f)] public float tensionFade = 2f;
    private AudioSource tensionSrc;
    private Contagion contagion;
    private float tensionBlend, tensionTimer;
    private bool tense;

    private void LoadLevelMusic()
    {
        string scene = gameObject.scene.name;
        AudioClip own = Resources.Load<AudioClip>("Musica/" + scene);
        if (own != null) levelMusic = own;
        if (tensionMusic == null) tensionMusic = Resources.Load<AudioClip>("Musica/" + scene + "_Tensao");
        tensionSrc = NewSource("Música de tensión", tensionMusic, true);
    }

    private void UpdateTension(float dt)
    {
        if (tensionMusic == null || heat == null) return;
        bool danger = contagion != null && contagion.ShowWarning;
        bool dead = respawn != null && respawn.IsDead;
        tensionTimer -= dt;
        if (dead || PauseMenu.AnyOpen && !PauseMenu.PauseShown) tense = false;   // muerto o en el menú principal
        else if (danger || heat.Normalized < tensionHeatFrom)
        {
            if (!tense) tensionTimer = tensionMinSeconds;
            tense = true;
        }
        else if (tensionTimer <= 0f && heat.Normalized > tensionHeatUntil) tense = false;

        if (tense && !tensionSrc.isPlaying) tensionSrc.Play();   // cada vez desde el principio
        tensionBlend = Mathf.MoveTowards(tensionBlend, tense ? 1f : 0f, dt / tensionFade);
        tensionSrc.volume = musicVolume * SoundOptions.EffectiveMusic * tensionBlend * (1f - pauseBlend);
        if (!tense && tensionBlend <= 0f && tensionSrc.isPlaying) tensionSrc.Stop();
    }

    [Header("Calor (casi muriendo)")]
    [Tooltip("Suena en bucle con la barra de calor baja, cada vez más fuerte.")]
    public AudioClip heatDanger;
    [Tooltip("Volumen máximo, justo antes de morir de calor. Empieza casi en silencio y va creciendo.")]
    [Range(0f, 1f)] public float heatAlarmVolume = 0.45f;   // 17/12: antes heatDangerVolume 0,8 (entraba de golpe y tapaba la música)
    [Tooltip("Parte de la barra de calor en la que empieza (0,35 = al 35 %).")]
    [Range(0.05f, 1f)] public float heatDangerFrom = 0.35f;

    [Header("Viento al caer")]
    [Tooltip("Suena en bucle al caer, más fuerte cuanto más rápido.")]
    public AudioClip fallWind;
    [Range(0f, 1f)] public float fallWindVolume = 0.7f;
    [Tooltip("Velocidad de caída (unidades por segundo) a la que empieza a oírse y a la que suena del todo. Un salto normal no debería llegar a la primera.")]
    public Vector2 fallWindSpeed = new Vector2(8f, 15f);

    [Header("Menú de pausa")]
    public AudioClip pauseMusic;
    [Range(0f, 1f)] public float pauseMusicVolume = 0.8f;
    [Tooltip("Segundos del fundido entre la música del nivel y la de la pausa.")]
    [Min(0.01f)] public float pauseMusicFade = 0.8f;
    public AudioClip menuClick;
    [Range(0f, 1f)] public float menuClickVolume = 0.8f;
    [Tooltip("Al pasar el ratón por encima de un botón del menú (o cambiar de botón con teclado o mando).")]
    public AudioClip menuHover;
    [Range(0f, 1f)] public float menuHoverVolume = 0.5f;

    [Header("Checkpoint, rescate y purga")]
    public AudioClip checkpointReached;
    [Range(0f, 1f)] public float checkpointReachedVolume = 1f;
    [Tooltip("Al meter un pingüino en la mochila.")]
    public AudioClip penguinStored;
    [Range(0f, 1f)] public float penguinStoredVolume = 0.8f;
    [Tooltip("Cuando crece el anillo verde de la estamina.")]
    public AudioClip staminaGrow;
    [Range(0f, 1f)] public float staminaGrowVolume = 0.5f;
    [Tooltip("Al pulsar la X de la máquina de purga.")]
    public AudioClip backpackClose;
    [Range(0f, 1f)] public float backpackCloseVolume = 0.8f;
    [Tooltip("Al purgar suenan los dos a la vez (en vez del sonido antiguo Purge).")]
    public AudioClip purgeClickA;
    public AudioClip purgeClickB;
    [Range(0f, 1f)] public float purgeClickVolume = 0.8f;

    private AudioSource variationSrc, heatSrc, pauseSrc, windSrc;
    private Rigidbody2D playerBody;
    private readonly Dictionary<AudioClip, AudioSource> extraSrcs = new Dictionary<AudioClip, AudioSource>();
    private readonly Dictionary<AudioClip, float> extraStarts = new Dictionary<AudioClip, float>();
    private HeatStamina heat;
    private PenguinInspectionUI inspection;
    private float pauseBlend;   // 0 = música del nivel, 1 = música de la pausa
    private float variationWait, variationLeft, variationGain;
    private int lastVariation = -1;
    private GameObject hovered, lastSelected;
    private bool deathFading;

    private static AudioClip Sound(AudioClip assigned, string file) => assigned != null ? assigned : Resources.Load<AudioClip>("Sonidos/" + file);

    private void LoadExtras()
    {
        heatDanger = Sound(heatDanger, "Largos/CasiMuriendoCalor");
        pauseMusic = Sound(pauseMusic, "Largos/MusicaPausa");
        fallWind = Sound(fallWind, "VientoCaida");
        menuClick = Sound(menuClick, "MenuClic");
        menuHover = Sound(menuHover, "MenuEncima");
        checkpointReached = Sound(checkpointReached, "Checkpoint");
        penguinStored = Sound(penguinStored, "MochilaGuardar");
        staminaGrow = Sound(staminaGrow, "EstaminaCrece");
        backpackClose = Sound(backpackClose, "MochilaCerrar");
        purgeClickA = Sound(purgeClickA, "Purga_1");
        purgeClickB = Sound(purgeClickB, "Purga_2");
        if (variations == null || variations.Length == 0) variations = Resources.LoadAll<AudioClip>("Ambiente/Variaciones");

        // Una fuente para cada sonido corto, preparada de antemano para que no llegue tarde
        foreach (AudioClip c in new[] { menuClick, menuHover, checkpointReached, penguinStored, staminaGrow, backpackClose, purgeClickA, purgeClickB })
        {
            if (c == null || extraSrcs.ContainsKey(c)) continue;
            extraSrcs[c] = NewSource(c.name, c, false);
            extraStarts[c] = PauseMenu.FindSoundStart(c);
        }
        variationSrc = NewSource("Ambiente variado", null, false);
        heatSrc = NewSource("Casi muriendo de calor", heatDanger, true);
        windSrc = NewSource("Viento al caer", fallWind, true);
        pauseSrc = NewSource("Música pausa", pauseMusic, true);
        variationWait = Random.Range(2f, Mathf.Max(2f, variationPause.x));
    }

    private void StartExtras()
    {
        if (player != null) { heat = player.GetComponent<HeatStamina>(); contagion = player.GetComponent<Contagion>(); playerBody = player.GetComponent<Rigidbody2D>(); }
        inspection = FindAnyObjectByType<PenguinInspectionUI>(FindObjectsInactive.Include);
        IceCreamMachine.OnServed += HandleCheckpoint;
        ScientistDialog.OnAdvance += HandleDialogAdvance;
        StaminaBar.OnRingGrow += HandleRingGrow;
        if (backpack != null) backpack.OnPenguinAdded += HandleStored;
        if (respawn != null) respawn.OnRespawned += HandleRespawned;
    }

    private void StopExtras()
    {
        IceCreamMachine.OnServed -= HandleCheckpoint;
        ScientistDialog.OnAdvance -= HandleDialogAdvance;
        StaminaBar.OnRingGrow -= HandleRingGrow;
        if (backpack != null) backpack.OnPenguinAdded -= HandleStored;
        if (respawn != null) respawn.OnRespawned -= HandleRespawned;
    }

    private void HandleCheckpoint() => PlayExtra(checkpointReached, checkpointReachedVolume);
    private void HandleDialogAdvance() => PlayExtra(menuClick, menuClickVolume * 0.6f);
    private void HandleRingGrow() => PlayExtra(staminaGrow, staminaGrowVolume);
    private void HandleRespawned() => deathFading = true;

    private void HandleStored(PenguinData penguin)
    {
        // Al cargar partida o cambiar de nivel la mochila se rellena sola: no suena
        if (!backpack.Restoring) PlayExtra(penguinStored, penguinStoredVolume);
    }

    private bool PlayPurgeClicks()
    {
        if (purgeClickA == null && purgeClickB == null) return false;
        PlayExtra(purgeClickA, purgeClickVolume);
        PlayExtra(purgeClickB, purgeClickVolume);
        return true;
    }

    private void PlayExtra(AudioClip clip, float volume)
    {
        if (clip != null && extraSrcs.TryGetValue(clip, out AudioSource src)) PlayFrom(src, clip, volume, extraStarts[clip]);
    }

    private void UpdateExtras(float dt)
    {
        UpdatePauseMusic(dt);
        UpdateHeatDanger(dt);
        UpdateFallWind(dt);
        UpdateVariations(dt);
        UpdateHover();

        // El sonido de la muerte es largo: al reaparecer se apaga
        if (!deathFading) return;
        deathSrc.volume = Mathf.MoveTowards(deathSrc.volume, 0f, dt * 1.5f);
        if (deathSrc.volume > 0f && deathSrc.isPlaying) return;
        deathSrc.Stop();
        deathFading = false;
    }

    private void UpdatePauseMusic(float dt)
    {
        bool paused = pauseMusic != null && (PauseMenu.PauseShown || ScientistDialog.Busy);   // también en los diálogos
        if (paused && !pauseSrc.isPlaying) pauseSrc.Play();   // cada pausa, desde el principio
        pauseBlend = Mathf.MoveTowards(pauseBlend, paused ? 1f : 0f, dt / pauseMusicFade);
        pauseSrc.volume = pauseMusicVolume * SoundOptions.EffectiveMusic * pauseBlend;
        if (!paused && pauseBlend <= 0f && pauseSrc.isPlaying) pauseSrc.Stop();
    }

    private void UpdateHeatDanger(float dt)
    {
        if (heatDanger == null || heat == null) return;
        bool active = Time.timeScale > 0f && !ScientistDialog.Busy && heat.CurrentHeat > 0f && heat.Normalized < heatDangerFrom
                      && (respawn == null || !respawn.IsDead);
        float danger = Mathf.Clamp01(1f - heat.Normalized / heatDangerFrom);
        float target = active ? heatAlarmVolume * Mathf.Lerp(0.08f, 1f, danger * danger) * SoundOptions.SfxVolume : 0f;
        if (active && !heatSrc.isPlaying)
        {
            heatSrc.Play();
            heatSrc.time = Mathf.Min(2.1f, heatDanger.length * 0.5f);   // el archivo empieza con 2 s de silencio
        }
        heatSrc.volume = Mathf.MoveTowards(heatSrc.volume, target, dt * (active ? 0.25f : 0.8f));   // entra y se va suave
        if (!active && heatSrc.volume <= 0f && heatSrc.isPlaying) heatSrc.Stop();
    }

    private void UpdateFallWind(float dt)
    {
        if (fallWind == null || playerBody == null) return;
        bool falling = Time.timeScale > 0f && !player.IsGrounded && player.CurrentState != PlayerState.WallSlide
                       && (respawn == null || !respawn.IsDead);
        float target = falling ? Mathf.InverseLerp(fallWindSpeed.x, fallWindSpeed.y, -playerBody.linearVelocity.y) * fallWindVolume * SoundOptions.SfxVolume : 0f;
        if (target > 0f && !windSrc.isPlaying) windSrc.Play();
        // Entra suave y se corta rápido al aterrizar
        windSrc.volume = Mathf.MoveTowards(windSrc.volume, target, dt * (target > windSrc.volume ? 2f : 5f));
        if (target <= 0f && windSrc.volume <= 0f && windSrc.isPlaying) windSrc.Stop();
    }

    private void UpdateVariations(float dt)
    {
        if (variations == null || variations.Length == 0) return;
        bool quiet = PauseMenu.AnyOpen || ScientistDialog.Busy || IntroVideo.Current != null;

        if (variationLeft > 0f)
        {
            // En los menús se apaga enseguida; al terminar, se va con un fundido
            variationLeft = quiet ? Mathf.Min(variationLeft, variationFade) - dt : variationLeft - dt;
            float target = Mathf.Clamp01(variationLeft / variationFade) * variationGain * variationLevel * SoundOptions.SfxVolume;
            variationSrc.volume = Mathf.MoveTowards(variationSrc.volume, target, dt / variationFade);
            if (variationLeft <= 0f || !variationSrc.isPlaying)
            {
                variationSrc.Stop();
                variationLeft = 0f;
                variationWait = Random.Range(variationPause.x, variationPause.y);
            }
            return;
        }

        if (quiet) return;
        variationWait -= dt;
        if (variationWait > 0f) return;

        // Uno al azar, distinto del último, con otro tono, otra fuerza y por otro lado
        int i = Random.Range(0, variations.Length);
        if (i == lastVariation && variations.Length > 1) i = (i + Random.Range(1, variations.Length)) % variations.Length;
        lastVariation = i;
        AudioClip clip = variations[i];
        variationGain = Random.Range(0.6f, 1f);
        variationSrc.clip = clip;
        variationSrc.pitch = Random.Range(0.93f, 1.07f);
        variationSrc.panStereo = Random.Range(-0.6f, 0.6f);
        bool isLong = clip.length > variationMaxSeconds + 1f;
        variationLeft = isLong ? variationMaxSeconds : clip.length + variationFade;   // los cortos, enteros
        variationSrc.volume = isLong ? 0f : variationGain * variationLevel * SoundOptions.SfxVolume;
        variationSrc.Play();
        if (isLong) variationSrc.time = Random.Range(0f, clip.length - variationMaxSeconds - 1f);
    }

    // Menús: suena al pasar el ratón a otro botón o al cambiar de botón con teclado o mando
    private void UpdateHover()
    {
        EventSystem es = EventSystem.current;
        if (!PauseMenu.AnyOpen || es == null) { hovered = null; lastSelected = null; return; }

        GameObject over = null;
        Mouse mouse = Mouse.current;
        if (mouse != null)
        {
            var data = new PointerEventData(es) { position = mouse.position.ReadValue() };
            uiHits.Clear();
            es.RaycastAll(data, uiHits);
            if (uiHits.Count > 0)
            {
                Selectable sel = uiHits[0].gameObject.GetComponentInParent<Selectable>();
                if (sel != null && sel.interactable) over = sel.gameObject;
            }
        }
        bool play = over != null && over != hovered;
        hovered = over;

        GameObject selected = es.currentSelectedGameObject;
        bool clicking = mouse != null && mouse.leftButton.isPressed;
        bool submitted = lastSelected != null && !lastSelected.activeInHierarchy;   // cambió de pantalla, no de botón
        if (selected != null && lastSelected != null && selected != lastSelected && !clicking && !submitted) play = true;
        lastSelected = selected;

        if (play) PlayExtra(menuHover, menuHoverVolume);
    }
}