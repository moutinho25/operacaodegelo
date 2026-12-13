using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Pone en la escena abierta los valores nuevos del aviso de calor y la transición de muerte (13/12):
// - HeatDangerEffect (Main Camera): empieza a un cuarto de la barra, muy suave al principio y como antes al final.
// - DeathScreenTransition (Main Camera): zoom + reloj negro al morir (si no está, PlayerRespawn la añade sola en Play;
//   aquí se añade para poder ver y cambiar sus tiempos en el Inspector).
// Menú: Degelo → Ajustar aviso de calor y transición de muerte
public static class HeatAndDeathSetup
{
    [MenuItem("Degelo/Ajustar aviso de calor y transición de muerte")]
    private static void Setup()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Calor y muerte", "Sal del modo Play primero.", "OK");
            return;
        }

        CameraFollow follow = Object.FindAnyObjectByType<CameraFollow>(FindObjectsInactive.Include);
        GameObject camObject = follow != null ? follow.gameObject : (Camera.main != null ? Camera.main.gameObject : null);
        if (camObject == null)
        {
            EditorUtility.DisplayDialog("Calor y muerte", "No encuentro la cámara del juego (CameraFollow).", "OK");
            return;
        }

        Undo.SetCurrentGroupName("Ajustar aviso de calor y transición de muerte");

        HeatDangerEffect heat = camObject.GetComponent<HeatDangerEffect>();
        bool heatAdded = heat == null;
        if (heat == null) heat = Undo.AddComponent<HeatDangerEffect>(camObject);
        Undo.RecordObject(heat, "Aviso de calor");
        heat.startFraction = 0.25f;
        heat.intensityCurve = 2f;
        heat.edgeAlphaStart = 0.03f;
        heat.blurStrengthAtStart = 0.2f;
        // edgeAlphaEnd y el resto se quedan como estén: al final se ve igual que antes

        bool deathAdded = false;
        if (camObject.GetComponent<DeathScreenTransition>() == null)
        {
            Undo.AddComponent<DeathScreenTransition>(camObject);
            deathAdded = true;
        }

        EditorSceneManager.MarkSceneDirty(camObject.scene);
        Selection.activeGameObject = camObject;
        EditorUtility.DisplayDialog("Calor y muerte",
            (heatAdded ? "Añadido el aviso de calor a la cámara.\n" : "") +
            "Aviso de calor: empieza a un cuarto de la barra, muy suave, y al final queda como antes.\n" +
            (deathAdded ? "Añadida la transición de muerte (zoom + reloj) a la cámara.\n" : "") +
            "\nGuarda la escena con Ctrl+S.", "OK");
    }
}
