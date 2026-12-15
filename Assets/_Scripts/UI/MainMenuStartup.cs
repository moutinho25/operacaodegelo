using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// Al abrir el juego: carga el nivel del último checkpoint guardado, pone ahí al jugador
// y abre el menú principal sobre esa pantalla congelada (así el menú cambia según por dónde vas).
// En el editor se puede apagar con el menú Degelo → Menú principal al dar a Play.
public class MainMenuStartup : MonoBehaviour
{
    public const string EditorToggleKey = "Degelo_MenuPrincipalEnPlay";
    private static bool done;   // solo una vez por partida

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => done = false;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void OnGameStart()
    {
        if (done) return;
        done = true;
#if UNITY_EDITOR
        if (!UnityEditor.EditorPrefs.GetBool(EditorToggleKey, true)) return;
#endif
        GameObject go = new GameObject("Arranque menú principal");
        DontDestroyOnLoad(go);
        go.AddComponent<MainMenuStartup>();
    }

    private IEnumerator Start()
    {
        // Si el guardado es de otro nivel, se carga ese nivel primero
        string saved = SaveGame.HasSave ? SaveGame.SavedScene : "";
        if (saved != "" && saved != SceneManager.GetActiveScene().name && Application.CanStreamedLevelBeLoaded(saved))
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
        if (menu != null) menu.OpenMainMenu();
        Destroy(gameObject);
    }
}
