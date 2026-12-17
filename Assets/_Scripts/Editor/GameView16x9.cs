using UnityEditor;
using UnityEngine;

// Al dar a Play, la ventana Game pasa a 1920×1080 si no estaba en 16:9, para ver lo mismo que en el juego final.
[InitializeOnLoad]
public static class GameView16x9
{
    static GameView16x9()
    {
        EditorApplication.playModeStateChanged -= HandleChange;
        EditorApplication.playModeStateChanged += HandleChange;
    }

    private static void HandleChange(PlayModeStateChange change)
    {
        if (change != PlayModeStateChange.ExitingEditMode) return;
        PlayModeWindow.GetRenderingResolution(out uint width, out uint height);
        if (height > 0 && Mathf.Abs((float)width / height - 16f / 9f) <= 0.01f) return;
        PlayModeWindow.SetCustomRenderingResolution(1920, 1080, "Degelo 16:9");
    }
}
