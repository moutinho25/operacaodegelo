using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Monta el sonido del juego (13/12, a petición del usuario: "te puse los sonidos del juego en la carpeta").
// Sonidos en Assets/_Audio (Musica y Efectos; entrega original: Descargas\Soundtrack-20261213T232831Z-1-001.zip).
// 1) Ajusta la importación: músicas en Streaming (no cargan entera la memoria), efectos Decompress On Load.
// 2) En Nivel1 y Nivel2 crea (o actualiza) el objeto "Sonido" con GameAudio y le pone los clips.
//    Nivel1 y Nivel2 = "nivel 1 soundtrack fondo"; vídeo de introducción = "inicio antes de caer al hueco";
//    en checkpoints (Cientista Louco) = "Dialogos con el cientifico". Se cambian en el Inspector de "Sonido".
// Grupos (14/12): cada subcarpeta de Efectos (Agarre de esquina, Salto de pared, Mitad salto y mitad caida,
// Muerte caida, Muerte globo) suena entera a la vez en su momento. Entrega: C:\Users\rictu\Proyectos\SONIDOS.
// Guarda las dos escenas. Menú: Degelo → Montar sonido del juego
public static class GameAudioSetup
{
    const string MusicDir = "Assets/_Audio/Musica/";
    const string SfxDir = "Assets/_Audio/Efectos/";
    static readonly string[] ScenePaths = { "Assets/_Scenes/Nivel1.unity", "Assets/_Scenes/Nivel2.unity" };
    static readonly string[] SceneMusic = { "nivel 1 soundtrack fondo.mp3", "nivel 1 soundtrack fondo.mp3" };
    const string IntroMusic = "inicio antes de caer al hueco.mp3";   // vídeo de introducción

    [MenuItem("Degelo/Montar sonido del juego")]
    private static void Run()
    {
        if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("Sonido", "Sal del modo Play primero.", "OK"); return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        var log = new System.Text.StringBuilder();
        AssetDatabase.Refresh();
        int imported = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/_Audio" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var importer = AssetImporter.GetAtPath(path) as AudioImporter;
            if (importer == null) continue;
            bool music = path.StartsWith(MusicDir);
            AudioImporterSampleSettings s = importer.defaultSampleSettings;
            s.loadType = music ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = music ? 0.6f : 0.8f;
            importer.defaultSampleSettings = s;
            importer.loadInBackground = music;
            importer.SaveAndReimport();
            imported++;
        }
        log.AppendLine($"• {imported} sonidos importados en Assets/_Audio.");

        for (int i = 0; i < ScenePaths.Length; i++)
        {
            string path = ScenePaths[i];
            if (!System.IO.File.Exists(path)) { log.AppendLine($"• No encuentro {path}."); continue; }
            string musicName = SceneMusic[i];
            Edit(path, scene =>
            {
                GameObject go = null;
                foreach (GameObject r in scene.GetRootGameObjects())
                    if (r.name == "Sonido") { go = r; break; }
                if (go == null)
                {
                    go = new GameObject("Sonido");
                    SceneManager.MoveGameObjectToScene(go, scene);
                }
                GameAudio a = go.GetComponent<GameAudio>();
                if (a == null) a = go.AddComponent<GameAudio>();

                a.levelMusic = Clip(MusicDir + musicName);
                a.introMusic = Clip(MusicDir + IntroMusic);
                a.checkpointMusic = Clip(MusicDir + "Dialogos con el cientifico.mp3");
                a.walkLoop = Clip(SfxDir + "Andar.mp3");
                a.slideLoop = Clip(SfxDir + "Deslizar.mp3");
                a.jump = Clip(SfxDir + "Saltar.mp3");
                a.land = Clip(SfxDir + "Aterrar depois do salto.mp3");
                a.combIdle = Clip(SfxDir + "Pentear (jogador parado).mp3");
                a.sleepLoop = Clip(SfxDir + "Dormir (jogador parado).mp3");
                a.openBackpack = Clip(SfxDir + "Abrir mochila.mp3");
                a.purge = Clip(SfxDir + "Rasgar pele.mp3");
                a.clicks = new[]
                {
                    Clip(SfxDir + "Click rato 1.mp3"), Clip(SfxDir + "Click rato 2.mp3"), Clip(SfxDir + "Click rato 3.mp3")
                };
                // Grupos (14/12): todos los sonidos de cada carpeta suenan a la vez
                a.ledgeGrab = Folder(SfxDir + "Agarre de esquina");
                a.wallJumpGroup = Folder(SfxDir + "Salto de pared");
                a.jumpApex = Folder(SfxDir + "Mitad salto y mitad caida");
                a.fallDeath = Folder(SfxDir + "Muerte caida");
                a.spikeDeath = Folder(SfxDir + "Muerte globo");
                EditorUtility.SetDirty(a);
                log.AppendLine($"• {scene.name}: \"Sonido\" listo (música: {musicName}).");
            });
        }

        EditorUtility.DisplayDialog("Sonido", log + "\nEscenas guardadas. Dale a Play para oírlo.", "OK");
    }

    private static AudioClip[] Folder(string dir)
    {
        var list = new System.Collections.Generic.List<AudioClip>();
        if (!AssetDatabase.IsValidFolder(dir)) { Debug.LogWarning("Sonido: no encuentro la carpeta " + dir); return list.ToArray(); }
        foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { dir }))
        {
            var c = AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(guid));
            if (c != null) list.Add(c);
        }
        return list.ToArray();
    }

    private static AudioClip Clip(string path)
    {
        var c = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        if (c == null) Debug.LogWarning("Sonido: no encuentro " + path);
        return c;
    }

    private static void Edit(string path, System.Action<Scene> change)
    {
        Scene scene = SceneManager.GetSceneByPath(path);
        bool wasOpen = scene.IsValid() && scene.isLoaded;
        if (!wasOpen) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        change(scene);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
    }
}
