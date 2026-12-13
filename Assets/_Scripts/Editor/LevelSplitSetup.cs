using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Separar el Nivel 1 y el Nivel 2 en dos escenas (13/12, a petición del usuario).
// El Nivel 1 termina bajando por el pozo entre la pared de la izquierda (11) y la columna de la 8 ("CORTE" en su
// captura); el Nivel 2 empieza al final de ese pozo, cayendo hasta la repisa de la zona de reaparición (el checkpoint
// donde se habla con el Cientista Louco).
// 1. Guarda la escena actual y la renombra a Nivel1 (si se llamaba TestMovimiento; el GUID no cambia).
// 2. Crea Nivel2.unity como COPIA (si aún no existe; si existe, no la toca).
// 3. Nivel 1: desactiva la zona de reaparición y su dibujo (son del Nivel 2) y pone "Salida al Nivel 2"
//    (trigger + LevelExit) en la entrada (parte alta) del pozo.
// 4. Nivel 2: desactiva las piezas de arriba (1, 2, 3, 4, 5 y 7), los pingüinos rescatables y checkpoints del Nivel 1
//    (todo lo que esté por encima de la entrada), quita la salida, y pone al jugador en "Entrada del Nivel 2"
//    (final del pozo). Nada se borra: solo se desactiva.
// 5. Pone Nivel1 y Nivel2 en Build Settings (las dos primeras, en ese orden).
// Las posiciones están en unidades locales de "Arte Escenario 3" medidas sobre las piezas; se pueden mover a mano.
// Menú: Degelo → Separar Nivel 1 y Nivel 2
public static class LevelSplitSetup
{
    const string ScenesFolder = "Assets/_Scenes";
    const string Level1Path = ScenesFolder + "/Nivel1.unity";
    const string Level2Path = ScenesFolder + "/Nivel2.unity";
    const string RootName = "Arte Escenario 3";
    const string ExitName = "Salida al Nivel 2";
    const string EntryName = "Entrada del Nivel 2";
    const string ZoneName = "Zona de reaparición";
    const string ZoneArtName = "Zona de reaparición (dibujo)";

    // Pozo entre la 11 (borde derecho ≈ −6,3) y la columna de la 8 (borde izquierdo ≈ −2,0)
    static readonly Vector2 ExitLocal = new Vector2(-5.3f, -32.5f);
    static readonly Vector2 ExitSizeLocal = new Vector2(6.6f, 5f);
    static readonly Vector2 EntryLocal = new Vector2(-3.6f, -58f);
    static readonly string[] UpperPieces = { "1_0", "2_0", "3_0", "4_0", "5_0", "7_1" };

    [MenuItem("Degelo/Separar Nivel 1 y Nivel 2")]
    private static void Run()
    {
        if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("Niveles", "Sal del modo Play primero.", "OK"); return; }

        Scene scene = SceneManager.GetActiveScene();
        if (scene.path == Level2Path) { EditorUtility.DisplayDialog("Niveles", "Abre la escena del Nivel 1 (no la del 2) y vuelve a usar el menú.", "OK"); return; }
        if (GameObject.Find(RootName) == null) { EditorUtility.DisplayDialog("Niveles", $"No encuentro {RootName} en la escena abierta.", "OK"); return; }
        if (scene.isDirty && !EditorSceneManager.SaveScene(scene)) { EditorUtility.DisplayDialog("Niveles", "No he podido guardar la escena.", "OK"); return; }

        var log = new System.Text.StringBuilder();

        // 1. Renombrar a Nivel1
        if (scene.path != Level1Path && !System.IO.File.Exists(Level1Path))
        {
            string err = AssetDatabase.MoveAsset(scene.path, Level1Path);
            if (string.IsNullOrEmpty(err)) log.AppendLine("• La escena ahora se llama Nivel1.");
            else log.AppendLine("• No he podido renombrarla a Nivel1: " + err);
            scene = SceneManager.GetActiveScene();
        }
        string level1 = scene.path;

        // 2. Copia para el Nivel 2
        bool level2Created = false;
        if (!System.IO.File.Exists(Level2Path))
        {
            level2Created = EditorSceneManager.SaveScene(scene, Level2Path, true);
            log.AppendLine(level2Created ? "• Creada la escena Nivel2 (copia)." : "• No he podido crear Nivel2.");
        }
        else log.AppendLine("• Nivel2 ya existía: no la he tocado.");

        // 3. Nivel 1
        Transform root = GameObject.Find(RootName).transform;
        int off = SetActiveByName(scene, false, ZoneName, ZoneArtName);
        log.AppendLine($"• Nivel 1: desactivados {off} objetos de la zona de reaparición.");
        Transform exit = FindInScene(scene, ExitName);
        if (exit == null)
        {
            var go = new GameObject(ExitName);
            Undo.RegisterCreatedObjectUndo(go, ExitName);
            go.transform.position = root.TransformPoint(ExitLocal);
            var box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = Vector2.Scale(ExitSizeLocal, (Vector2)root.lossyScale);
            go.AddComponent<LevelExit>();
            log.AppendLine("• Nivel 1: puesta la salida en la parte alta del pozo.");
        }
        else log.AppendLine("• Nivel 1: la salida ya existía (no la he movido).");
        EditorSceneManager.SaveScene(scene);

        // 4. Nivel 2
        if (level2Created)
        {
            Scene s2 = EditorSceneManager.OpenScene(Level2Path, OpenSceneMode.Single);
            Transform root2 = GameObject.Find(RootName).transform;
            Vector3 entry = root2.TransformPoint(EntryLocal);
            int pieces = SetActiveByName(s2, false, UpperPieces);
            SetActiveByName(s2, true, ZoneName, ZoneArtName);
            int extra = 0;
            foreach (var p in Object.FindObjectsByType<PenguinPickup>(FindObjectsInactive.Exclude))
                if (p.transform.position.y > entry.y) { p.gameObject.SetActive(false); extra++; }
            foreach (var c in Object.FindObjectsByType<Checkpoint>(FindObjectsInactive.Exclude))
                if (c.gameObject.name != ZoneName && c.transform.position.y > entry.y) { c.gameObject.SetActive(false); extra++; }
            foreach (var n in Object.FindObjectsByType<NpcPenguinAnimator>(FindObjectsInactive.Exclude))
                if (n.transform.position.y > entry.y) { n.gameObject.SetActive(false); extra++; }
            Transform exit2 = FindInScene(s2, ExitName);
            if (exit2 != null) exit2.gameObject.SetActive(false);

            var marker = new GameObject(EntryName);
            marker.transform.position = entry;
            PlayerController player = Object.FindAnyObjectByType<PlayerController>();
            if (player != null) player.transform.position = entry;
            CameraFollow follow = Object.FindAnyObjectByType<CameraFollow>();
            if (follow != null) follow.transform.position = new Vector3(entry.x, entry.y, follow.transform.position.z);

            CompositeCollider2D composite = root2.GetComponent<CompositeCollider2D>();
            if (composite != null) composite.GenerateGeometry();
            EditorSceneManager.SaveScene(s2);
            log.AppendLine($"• Nivel 2: desactivadas {pieces} piezas de arriba y {extra} pingüinos/checkpoints del Nivel 1; " +
                           "jugador puesto al final del pozo. (Está abierta la escena Nivel2.)");
        }

        // 5. Build Settings
        var list = new List<EditorBuildSettingsScene>
        {
            new EditorBuildSettingsScene(level1, true),
            new EditorBuildSettingsScene(Level2Path, true)
        };
        foreach (var s in EditorBuildSettings.scenes)
            if (s.path != level1 && s.path != Level2Path) list.Add(new EditorBuildSettingsScene(s.path, false));
        EditorBuildSettings.scenes = list.ToArray();
        log.AppendLine("• Build Settings: Nivel1 y Nivel2 (las demás desactivadas).");

        EditorUtility.DisplayDialog("Niveles", log + "\nYa está guardado. Prueba desde el Nivel 1 bajando por el pozo.", "OK");
    }

    private static int SetActiveByName(Scene scene, bool active, params string[] names)
    {
        int n = 0;
        foreach (string name in names)
        {
            Transform t = FindInScene(scene, name);
            if (t != null && t.gameObject.activeSelf != active)
            {
                Undo.RecordObject(t.gameObject, "Activar");
                t.gameObject.SetActive(active);
                n++;
            }
        }
        return n;
    }

    // Busca también objetos desactivados
    private static Transform FindInScene(Scene scene, string name)
    {
        foreach (GameObject r in scene.GetRootGameObjects())
            foreach (Transform t in r.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
        return null;
    }
}
