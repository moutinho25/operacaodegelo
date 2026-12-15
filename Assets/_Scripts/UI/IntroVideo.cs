using System;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.Video;

// Vídeo de introducción: sale la primera vez que se juega, con un botón para saltarlo.
// Usa el primer vídeo que encuentre en Assets/StreamingAssets (mp4, webm o mov). Si no hay, no pasa nada.
public class IntroVideo : MonoBehaviour
{
    // Vídeo SIN sonido hasta tener la versión definitiva: entonces se pone a true
    private const bool WithSound = false;
    private const string SeenKey = "degelo_intro_vista";
    private const float PrepareTimeout = 8f;   // si el vídeo no carga en este tiempo, se sigue sin él

    private Action onDone;
    private VideoPlayer video;
    private RenderTexture texture;
    private RawImage image;
    private AspectRatioFitter fitter;
    private float waited;
    private bool started, finished;

    // True mientras se ve el vídeo (GameAudio pone entonces la música del vídeo)
    public static bool IsPlaying { get; private set; }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => IsPlaying = false;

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

    // Reproduce el vídeo a pantalla completa y al acabar (o al saltarlo) llama a onDone
    public static void Play(PauseMenu menu, Action onDone)
    {
        GameObject go = new GameObject("Vídeo de introducción", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        DontDestroyOnLoad(go);
        IntroVideo intro = go.AddComponent<IntroVideo>();
        intro.onDone = onDone;
        intro.Build(menu);
    }

    private void Build(PauseMenu menu)
    {
        Canvas canvas = GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 2000;   // por encima del menú
        PauseMenu.SetupScaler(GetComponent<CanvasScaler>());

        Image black = PauseMenu.FullScreen<Image>("Fondo negro", transform);
        black.color = Color.black;
        black.raycastTarget = true;   // tapa los botones del menú

        image = PauseMenu.FullScreen<RawImage>("Vídeo", transform);
        image.color = Color.clear;    // hasta el primer fotograma
        fitter = image.gameObject.AddComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;

        GameObject skip = menu.MakeButton("Saltar vídeo", 0f, Finish, transform);
        RectTransform r = skip.GetComponent<RectTransform>();
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(1f, 0f);   // abajo a la derecha
        r.anchoredPosition = new Vector2(-50f, 50f);
        r.sizeDelta = new Vector2(300f, 64f);
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(skip);

        video = gameObject.AddComponent<VideoPlayer>();
        video.playOnAwake = false;
        video.isLooping = false;
        video.source = VideoSource.Url;
        video.url = FindVideo();
        video.renderMode = VideoRenderMode.RenderTexture;
        video.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime;   // el juego está parado (timeScale 0)
        video.audioOutputMode = WithSound ? VideoAudioOutputMode.Direct : VideoAudioOutputMode.None;
        video.prepareCompleted += HandlePrepared;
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
        image.color = Color.white;
        fitter.aspectRatio = (float)v.width / v.height;
        started = true;
        IsPlaying = true;
        v.Play();
    }

    private void Update()
    {
        // Esc o Start también lo saltan (Enter y el botón del mando pulsan el botón)
        if ((Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            || (Gamepad.current != null && Gamepad.current.startButton.wasPressedThisFrame))
        {
            Finish();
            return;
        }

        if (started) return;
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
        IsPlaying = false;
        if (texture == null) return;
        if (video != null) video.targetTexture = null;
        texture.Release();
        Destroy(texture);
    }
}
