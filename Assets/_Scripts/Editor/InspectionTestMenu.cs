using UnityEditor;
using UnityEngine;

// Entra en Play y abre la prueba de análisis y purga en cuanto se cierre el menú principal (en Play también vale F8)
public static class InspectionTestMenu
{
    [MenuItem("Degelo/Probar análisis y purga (F8 en Play)")]
    private static void Run()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Análisis y purga", "Ya estás en Play: pulsa F8 en la ventana Game.", "OK");
            return;
        }
        PlayerPrefs.SetInt(InspectionTest.StartKey, 1);
        EditorApplication.isPlaying = true;
    }
}