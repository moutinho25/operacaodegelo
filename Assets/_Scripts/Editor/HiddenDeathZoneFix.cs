using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// (13/12, a petición del usuario) Al caer por el hueco entre la forma gris y la repisa de la zona de reaparición
// (la primera plataforma del Nivel 2) el jugador moría. Causa: "ZonaMuerte (1)" (prefab ZonaMuerte, hijo de "Nivel 1")
// está justo en ese hueco, con el dibujo (SpriteRenderer) apagado: no se ve, pero su DeathZone sigue matando.
// El nivel sigue hacia abajo por ahí, así que este menú DESACTIVA ese objeto (no lo borra) en las escenas
// Nivel1 y Nivel2 y las guarda. Para volver a tenerlo: marcar su casilla en el Inspector.
// Menú: Degelo → Quitar la zona de muerte invisible del hueco
public static class HiddenDeathZoneFix
{
    const string ZoneName = "ZonaMuerte (1)";
    static readonly string[] Scenes = { "Assets/_Scenes/Nivel1.unity", "Assets/_Scenes/Nivel2.unity" };

    [MenuItem("Degelo/Quitar la zona de muerte invisible del hueco")]
    private static void Run()
    {
        if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("Zona de muerte", "Sal del modo Play primero.", "OK"); return; }

        var log = new System.Text.StringBuilder();
        foreach (string path in Scenes)
        {
            if (!System.IO.File.Exists(path)) continue;
            Scene scene = SceneManager.GetSceneByPath(path);
            bool wasOpen = scene.IsValid() && scene.isLoaded;
            if (!wasOpen) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);

            int n = 0;
            foreach (GameObject r in scene.GetRootGameObjects())
                foreach (DeathZone z in r.GetComponentsInChildren<DeathZone>(true))
                    if (z.gameObject.name == ZoneName && z.gameObject.activeSelf)
                    {
                        Undo.RecordObject(z.gameObject, "Desactivar zona de muerte");
                        z.gameObject.SetActive(false);
                        n++;
                    }
            if (n > 0)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            log.AppendLine($"• {System.IO.Path.GetFileNameWithoutExtension(path)}: {(n > 0 ? "desactivada" : "no estaba activa")}.");
            if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
        }

        EditorUtility.DisplayDialog("Zona de muerte",
            $"\"{ZoneName}\" (invisible, en el hueco) ya no mata:\n" + log + "\nEscenas guardadas.", "OK");
    }
}
