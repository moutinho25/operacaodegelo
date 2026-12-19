using System;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.Video;

// Vídeo de introducción: sale la primera vez que se juega, con un botón para saltarlo.
// Al abrir el juego se carga y se queda parado en el segundo StartTime, de fondo de la pantalla de inicio (StartScreen);
// al pulsar cualquier tecla empieza desde ahí. Lo crea y lo pone en marcha MainMenuStartup.
// Usa el primer vídeo que encuentre en Assets/StreamingAssets (mp4, webm o mov). Si no hay, no pasa nada.
public class IntroVideo : MonoBehaviour
{
    // El vídeo trae su propio sonido (a false: sin él, y GameAudio pone introMusic)
    public static readonly bool WithSound = true;
    private const float VideoVolume = 0.9f;   // se multiplica por el volumen de efectos de las opciones
    private const string SeenKey = "degelo_intro_vista_2";   // cambiarla con cada vídeo nuevo, para que se vea otra vez
    private const float PrepareTimeout = 8f;   // si el vídeo no carga en este tiempo, se sigue sin él

    // Segundo del vídeo que se queda de fondo y desde el que empieza (antes sale en negro)
    private const float StartTime = 1f;
    private long HoldFrame => (long)(StartTime * video.frameRate);

    private Action onDone;
    private VideoPlayer video;
    private RenderTexture texture;
    private RawImage image;
    private AspectRatioFitter fitter;
    private float waited;
    private bool started, finished;

    // El vídeo que espera detrás del menú (null si no hay)
    public static IntroVideo Current { get; private set; }
    // True cuando ya se ve el fotograma del menú
    public bool Ready { get; private set; }

    // True mientras se ve el vídeo (GameAudio pone entonces la música del vídeo)
    public static bool IsPlaying { get; private set; }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() { IsPlaying = false; Current = null; }

    public static bool ShouldPlay => PlayerPrefs.GetInt(SeenKey, 0) == 0 && FindVideo() != null;

    public static void ResetSeen()
    {
        PlayerPrefs.DeleteKey(SeenKey);
        PlayerPrefs.Save();
    }

    private static string FindVideo()
    {
        if (!Directory.Exists(Application.streamingAssetsPath)) return null;
        foreach (string ext in new[] { "*.mp4", "*.webm", "*.mov" })
        {
            string[] files = Directory.GetFiles(Application.streamingAssetsPath, ext);
            if (files.Length > 0) return files[0];
        }
        return null;
    }

    // Carga el vídeo y lo deja parado en el fotograma del menú (tapa el juego mientras tanto)
    public static IntroVideo Create()
    {
        GameObject go = new GameObject("Vídeo de introducción", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        DontDestroyOnLoad(go);
        Current = go.AddComponent<IntroVideo>();
        Current.Build();
        return Current;
    }

    // Empieza el vídeo, ya por delante del menú; al acabar (o al saltarlo) llama a done
    public void Begin(PauseMenu menu, Action done)
    {
        onDone = done;
        started = true;
        IsPlaying = true;
        GetComponent<Canvas>().sortingOrder = 2000;

        if (WithSound)
        {
            video.SetDirectAudioVolume(0, VideoVolume * SoundOptions.SfxVolume);
            video.SetDirectAudioMute(0, false);
        }

        GameObject skip = menu.MakeStoneButton("Saltar vídeo", "Saltar", Finish, transform);
        RectTransform r = skip.GetComponent<RectTransform>();
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(1f, 0f);   // abajo a la derecha
        r.anchoredPosition = new Vector2(-40f, 30f);
        r.sizeDelta = skip.GetComponent<Image>().sprite != null ? new Vector2(390f, 130f) : new Vector2(300f, 64f);
        Image pad = PadIcons.MakeImage("X", skip.transform, 80f);   // a la izquierda del botón, solo con mando
        pad.rectTransform.anchorMin = pad.rectTransform.anchorMax = new Vector2(0f, 0.5f);
        pad.rectTransform.anchoredPosition = new Vector2(-50f, 0f);
        if (EventSystem.current != null && GameInput.UsingGamepad) EventSystem.current.SetSelectedGameObject(skip);

        video.Play();
    }

    private void Build()
    {
        Canvas canvas = GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 900;   // encima del juego y debajo del menú (1000)
        PauseMenu.SetupScaler(GetComponent<CanvasScaler>());

        Image black = PauseMenu.FullScreen<Image>("Fondo negro", transform);
        black.color = Color.black;
        black.raycastTarget = true;   // tapa los botones del menú

        image = PauseMenu.FullScreen<RawImage>("Vídeo", transform);
        image.color = Color.clear;    // hasta el primer fotograma
        fitter = image.gameObject.AddComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;

        video = gameObject.AddComponent<VideoPlayer>();
        video.playOnAwake = false;
        video.isLooping = false;
        video.source = VideoSource.Url;
        video.url = FindVideo();
        video.renderMode = VideoRenderMode.RenderTexture;
        video.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime;   // el juego está parado (timeScale 0)
        video.audioOutputMode = WithSound ? VideoAudioOutputMode.Direct : VideoAudioOutputMode.None;
        if (WithSound)
        {
            video.controlledAudioTrackCount = 1;
            video.EnableAudioTrack(0, true);
            video.SetDirectAudioMute(0, true);   // callado mientras está parado de fondo; Begin lo enciende
        }
        video.prepareCompleted += HandlePrepared;
        video.sendFrameReadyEvents = true;
        video.frameReady += (_, frame) => { if (frame >= HoldFrame) HoldMenuFrame(); };
        video.loopPointReached += _ => Finish();
        video.errorReceived += (_, message) =>
        {
            Debug.LogWarning("IntroVideo: no se puede reproducir el vídeo: " + message);
            Finish();
        };
        video.Prepare();
    }

    private void HandlePrepared(VideoPlayer v)
    {
        if (finished) return;
        texture = new RenderTexture((int)v.width, (int)v.height, 0);
        v.targetTexture = texture;
        image.texture = texture;
        fitter.aspectRatio = (float)v.width / v.height;
        if (v.canSetTime) v.time = StartTime;   // si no se pudiera saltar, llega ahí reproduciéndose (tapado en negro)
        v.Play();   // HoldMenuFrame lo para en cuanto sale el fotograma elegido
    }

    private void HoldMenuFrame()
    {
        if (Ready || finished) return;
        video.Pause();
        video.sendFrameReadyEvents = false;
        image.color = Color.white;
        Ready = true;
    }

    private void Update()
    {
        if (started)
        {
            // Esc, Enter o Options y X del mando también lo saltan
            if ((Keyboard.current != null && (Keyboard.current.escapeKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame))
                || (Gamepad.current != null && (Gamepad.current.startButton.wasPressedThisFrame || Gamepad.current.buttonSouth.wasPressedThisFrame)))
                Finish();
            return;
        }

        if (Ready) return;
        if (texture != null && video.frame >= HoldFrame) { HoldMenuFrame(); return; }
        waited += Time.unscaledDeltaTime;
        if (waited > PrepareTimeout)
        {
            Debug.LogWarning("IntroVideo: el vídeo tarda demasiado en cargar; se sigue sin él.");
            Finish();
        }
    }

    private void Finish()
    {
        if (finished) return;
        finished = true;
        IsPlaying = false;
        Current = null;
        if (started)   // solo cuenta como visto si llegó a empezar
        {
            PlayerPrefs.SetInt(SeenKey, 1);
            PlayerPrefs.Save();
        }
        Destroy(gameObject);
        onDone?.Invoke();
    }

    private void OnDestroy()
    {
        if (Current == this) Current = null;
        IsPlaying = false;
        if (texture == null) return;
        if (video != null) video.targetTexture = null;
        texture.Release();
        Destroy(texture);
    }
}
