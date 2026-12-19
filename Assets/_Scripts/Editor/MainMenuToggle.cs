using UnityEditor;

// Encender/apagar el menú principal al dar a Play en el editor (en la build siempre sale)
public static class MainMenuToggle
{
    private const string MenuPath = "Degelo/Menú principal al dar a Play";

    [MenuItem(MenuPath)]
    private static void Toggle()
    {
        bool on = !EditorPrefs.GetBool(MainMenuStartup.EditorToggleKey, true);
        EditorPrefs.SetBool(MainMenuStartup.EditorToggleKey, on);
    }

    [MenuItem(MenuPath, true)]
    private static bool ToggleValidate()
    {
        Menu.SetChecked(MenuPath, EditorPrefs.GetBool(MainMenuStartup.EditorToggleKey, true));
        return true;
    }

    [MenuItem("Degelo/Borrar partida guardada")]
    private static void ClearSave()
    {
        SaveGame.Clear();
        IntroVideo.ResetSeen();   // el vídeo vuelve a salir, para poder probarlo
        EditorUtility.DisplayDialog("Partida guardada", "Borrada. El juego empezará desde el principio y volverá a salir el vídeo.", "OK");
    }
}
