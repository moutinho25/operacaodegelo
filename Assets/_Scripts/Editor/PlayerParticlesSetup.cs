using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Pone las partículas del pingüino (PlayerParticles) en el Jugador de la escena abierta y le asigna un
// material sin luz guardado como archivo (así el shader entra también en la build).
// Se puede repetir: si ya las tiene, solo vuelve a asignar el material.
// Menú: Degelo → Añadir partículas al pingüino
public static class PlayerParticlesSetup
{
    const string MaterialFolder = "Assets/_Materials";
    const string MaterialPath = MaterialFolder + "/ParticulasNieve.mat";

    [MenuItem("Degelo/Añadir partículas al pingüino")]
    private static void Setup()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Partículas del pingüino", "Sal del modo Play primero.", "OK");
            return;
        }

        PlayerController player = Object.FindAnyObjectByType<PlayerController>(FindObjectsInactive.Include);
        if (player == null)
        {
            EditorUtility.DisplayDialog("Partículas del pingüino", "No hay ningún objeto con PlayerController en la escena abierta.", "OK");
            return;
        }

        Material mat = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (mat == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            if (!Directory.Exists(MaterialFolder)) AssetDatabase.CreateFolder("Assets", "_Materials");
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, MaterialPath);
            AssetDatabase.SaveAssets();
        }

        PlayerParticles particles = player.GetComponent<PlayerParticles>();
        bool added = false;
        if (particles == null)
        {
            particles = Undo.AddComponent<PlayerParticles>(player.gameObject);
            added = true;
        }
        Undo.RecordObject(particles, "Añadir partículas al pingüino");
        particles.particleMaterial = mat;
        EditorUtility.SetDirty(particles);

        EditorSceneManager.MarkSceneDirty(player.gameObject.scene);
        Selection.activeGameObject = player.gameObject;
        EditorUtility.DisplayDialog("Partículas del pingüino",
            (added ? $"Hecho: \"{player.name}\" tiene ahora el componente Player Particles." : $"\"{player.name}\" ya tenía Player Particles: se ha vuelto a asignar el material.") +
            "\n\nAl caminar sale nieve de los pies y al deslizarte por la pared (Shift) sale escarcha del piolet. " +
            "Cantidad, tamaño, color y velocidad se cambian en el Inspector, también en Play.\n\nGuarda la escena con Ctrl+S.", "OK");
    }
}
