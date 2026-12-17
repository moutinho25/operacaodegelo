using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Al abrir el juego: carga el nivel del último checkpoint guardado, pone ahí al jugador
// y abre el menú principal sobre esa pantalla congelada (así el menú cambia según por dónde vas).
// La primera vez sale antes la pantalla de inicio (StartScreen) y el vídeo; el menú aparece al acabar.
// El juego está en silencio hasta que el jugador pulsa algo.
// En el editor se puede apagar con el menú Degelo → Menú principal al dar a Play.
public class MainMenuStartup : MonoBehaviour
{
    public const string EditorToggleKey = "Degelo_MenuPrincipalEnPlay";
    private const float SoundFadeIn = 0.3f;   // segundos que tarda en entrar el sonido tras el primer clic
    // True desde que arranca el juego hasta que se abre el menú (no se puede pausar ni abrir la mochila)
    public static bool Busy { get; private set; }
    private static bool done;   // solo una vez por partida
    private System.Action beforeMenu;   // vuelta al menú desde el final de la demo (null = arranque normal)

    // Vuelve al menú principal sobre el último checkpoint, cargando el nivel de nuevo.
    // beforeMenu se llama justo antes de abrir el menú: hay que quitar ahí lo que tape la pantalla (el menú le hace una foto)
    public static void ReturnToMenu(System.Action beforeMenu)
    {
        Busy = true;
        GameObject go = new GameObject("Vuelta al menú principal");
        DontDestroyOnLoad(go);
        go.AddComponent<MainMenuStartup>().beforeMenu = beforeMenu;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        done = false;
        Busy = false;
        AudioListener.volume = 1f;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void OnGameStart()
    {
        if (done) return;
        done = true;
#if UNITY_EDITOR
        if (!UnityEditor.EditorPrefs.GetBool(EditorToggleKey, true)) return;
#endif
        Busy = true;
        AudioListener.volume = 0f;   // silencio hasta el primer clic
        GameObject go = new GameObject("Arranque menú principal");
        DontDestroyOnLoad(go);
        go.AddComponent<MainMenuStartup>();
    }

    private IEnumerator Start()
    {
        // La primera vez, el fondo es el vídeo parado (tapa el juego desde ya)
        bool returning = beforeMenu != null;
        IntroVideo intro = !returning && IntroVideo.ShouldPlay ? IntroVideo.Create() : null;

        // Si el guardado es de otro nivel, se carga ese nivel primero
        string saved = SaveGame.HasSave ? SaveGame.SavedScene : "";
        if (returning)
        {
            yield return saved != "" && Application.CanStreamedLevelBeLoaded(saved) ? SceneManager.LoadSceneAsync(saved) : SceneManager.LoadSceneAsync(0);
            yield return null;
        }
        else if (saved != "" && saved != SceneManager.GetActiveScene().name && Application.CanStreamedLevelBeLoaded(saved))
        {
            yield return SceneManager.LoadSceneAsync(saved);
            yield return null;   // que los objetos del nivel hagan su Awake/Start
        }

        // Jugador en su checkpoint, mochila, rasgos y pingüinos ya rescatados
        SaveGame.Apply();

        // Dos fotogramas para que la cámara se coloque y la pantalla se dibuje antes de congelarla
        yield return null;
        yield return null;

        PauseMenu menu = FindAnyObjectByType<PauseMenu>();
        bool soundOn = returning;

        // Primera vez: pantalla de inicio sobre el vídeo parado, y al pulsar algo, el vídeo.
        // Si el vídeo falla se destruye solo y se pasa directamente al menú.
        if (intro != null && menu != null)
        {
            float timeScale = Time.timeScale;
            Time.timeScale = 0f;
            while (intro != null && !intro.Ready) yield return null;
            if (intro != null)
            {
                menu.EnsureEventSystem();   // para el botón de saltar
                yield return StartScreen.Create(menu).Run();
                if (intro != null) intro.Begin(menu, null);
                soundOn = true;
                StartCoroutine(FadeInSound());
                while (intro != null) yield return null;
            }
            Time.timeScale = timeScale;
        }

        beforeMenu?.Invoke();
        Busy = false;
        if (menu != null)
        {
            menu.OpenMainMenu();
            yield return null;
            while (!soundOn && PauseMenu.AnyOpen && !PressedSomething()) yield return null;
        }
        yield return FadeInSound();
        Destroy(gameObject);
    }

    private static IEnumerator FadeInSound()
    {
        while (AudioListener.volume < 1f)
        {
            AudioListener.volume = Mathf.MoveTowards(AudioListener.volume, 1f, Time.unscaledDeltaTime / SoundFadeIn);
            yield return null;
        }
    }

    // Por si se destruye a medias: que el juego no se quede mudo
    private void OnDestroy()
    {
        AudioListener.volume = 1f;
        Busy = false;
    }

    // Clic sobre un botón o slider, o pulsarlo con Enter, espacio o el mando
    private static bool PressedSomething()
    {
        if (Keyboard.current != null && (Keyboard.current.enterKey.wasPressedThisFrame
            || Keyboard.current.numpadEnterKey.wasPressedThisFrame || Keyboard.current.spaceKey.wasPressedThisFrame)) return true;
        if (Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame) return true;

        Mouse mouse = Mouse.current;
        if (mouse == null || !mouse.leftButton.wasPressedThisFrame || EventSystem.current == null) return false;
        List<RaycastResult> hits = new List<RaycastResult>();
        EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = mouse.position.ReadValue() }, hits);
        return hits.Count > 0 && hits[0].gameObject.GetComponentInParent<Selectable>() != null;
    }
}
