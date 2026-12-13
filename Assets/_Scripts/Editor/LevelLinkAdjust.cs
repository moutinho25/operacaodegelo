using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Ajuste de la salida del Nivel 1 y la entrada del Nivel 2 (13/12, a petición del usuario: el corte tiene que pasar
// en cuanto se EMPIEZA a bajar por el pozo). Abre las dos escenas (si no están abiertas), y:
// - Nivel1: "Salida al Nivel 2" pasa a la ENTRADA del pozo (arriba, entre la pared de la 11 y la columna de la 8),
//   más grande para cubrir todo el ancho.
// - Nivel2: "Entrada del Nivel 2", el Jugador y la cámara al final del pozo, junto a la columna (ahí aparece
//   deslizándose hasta la repisa del checkpoint).
// Guarda las dos escenas y vuelve a poner Nivel1 y Nivel2 en Build Settings. Posiciones en unidades locales de
// "Arte Escenario 3"; se pueden mover a mano después (el menú las vuelve a poner donde dice aquí).
// Menú: Degelo → Ajustar salida del Nivel 1 y entrada del Nivel 2
public static class LevelLinkAdjust
{
    const string Level1Path = "Assets/_Scenes/Nivel1.unity";
    const string Level2Path = "Assets/_Scenes/Nivel2.unity";
    const string RootName = "Arte Escenario 3";

    // Medidas sacadas de las hitboxes: pared izquierda (11_0) hasta x ≈ -5,8; columna (8_0) desde x ≈ -2,1,
    // con la parte de arriba en y ≈ -27 y el final en y ≈ -57,6. La salida empieza 1 unidad por debajo de la
    // parte de arriba de la columna (andando por encima no salta) y cubre todo el ancho del pozo, con margen.
    static readonly Vector2 ExitLocal = new Vector2(-4.55f, -31f);
    static readonly Vector2 ExitSizeLocal = new Vector2(5.9f, 6f);
    // Pegado a la columna (el collider del jugador está desplazado de su punto de origen) y un poco antes de que acabe
    static readonly Vector2 EntryLocal = new Vector2(-3.6f, -54f);

    [MenuItem("Degelo/Ajustar salida del Nivel 1 y entrada del Nivel 2")]
    private static void Run()
    {
        if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("Niveles", "Sal del modo Play primero.", "OK"); return; }
        if (!System.IO.File.Exists(Level1Path) || !System.IO.File.Exists(Level2Path))
        {
            EditorUtility.DisplayDialog("Niveles", "Primero usa Degelo → Separar Nivel 1 y Nivel 2.", "OK");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        var log = new System.Text.StringBuilder();

        Edit(Level1Path, (scene, root) =>
        {
            Transform exit = Find(scene, "Salida al Nivel 2");
            if (exit == null)
            {
                exit = new GameObject("Salida al Nivel 2").transform;
                SceneManager.MoveGameObjectToScene(exit.gameObject, scene);
                exit.gameObject.AddComponent<BoxCollider2D>().isTrigger = true;
                exit.gameObject.AddComponent<LevelExit>();
            }
            exit.gameObject.SetActive(true);
            exit.position = root.TransformPoint(ExitLocal);
            var box = exit.GetComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.offset = Vector2.zero;
            box.size = Vector2.Scale(ExitSizeLocal, (Vector2)root.lossyScale);
            log.AppendLine("• Nivel 1: salida puesta en la entrada del pozo (cubre todo el ancho).");
        });

        Edit(Level2Path, (scene, root) =>
        {
            Vector3 entry = root.TransformPoint(EntryLocal);
            Transform marker = Find(scene, "Entrada del Nivel 2");
            if (marker == null)
            {
                marker = new GameObject("Entrada del Nivel 2").transform;
                SceneManager.MoveGameObjectToScene(marker.gameObject, scene);
            }
            marker.position = entry;
            foreach (GameObject r in scene.GetRootGameObjects())
            {
                foreach (PlayerController p in r.GetComponentsInChildren<PlayerController>(true))
                    p.transform.position = entry;
                foreach (CameraFollow c in r.GetComponentsInChildren<CameraFollow>(true))
                    c.transform.position = new Vector3(entry.x, entry.y, c.transform.position.z);
            }
            log.AppendLine("• Nivel 2: jugador y cámara al final del pozo, junto a la columna.");
        });

        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(Level1Path, true),
            new EditorBuildSettingsScene(Level2Path, true)
        };
        AssetDatabase.SaveAssets();
        log.AppendLine("• Build Settings: Nivel1 y Nivel2.");

        EditorUtility.DisplayDialog("Niveles", log + "\nLas dos escenas ya están guardadas. Abre Nivel1 y prueba.", "OK");
    }

    private static void Edit(string path, System.Action<Scene, Transform> change)
    {
        Scene scene = SceneManager.GetSceneByPath(path);
        bool wasOpen = scene.IsValid() && scene.isLoaded;
        if (!wasOpen) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        Transform root = Find(scene, RootName);
        if (root != null)
        {
            change(scene, root);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
        else Debug.LogWarning($"No encuentro {RootName} en {path}.");
        if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
    }

    private static Transform Find(Scene scene, string name)
    {
        foreach (GameObject r in scene.GetRootGameObjects())
            foreach (Transform t in r.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
        return null;
    }
}
