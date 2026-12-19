using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Fondos del Nivel 2 con parallax (16/12, a petición del usuario). Sustituye a "Montar fondo del Nivel 2":
//  - "Fondo Nivel 2": los mismos trozos unidos en una sola imagen (NIVEL 2/FONDO/Unido), con los cortes rectos
//    difuminados y sin las manchas blancas. Parallax suave.
//  - "Fondo2": el mismo dibujo del Nivel 2, desenfocado, oscurecido y completado en espejo (FondoLejano_blur), centrado y agrandado para cubrir todo el Nivel 2. Parallax fuerte.
//  - Los fondos se dibujan siempre detrás de todas las piezas jugables, tengan el orden que tengan.
// Se puede repetir. Ctrl+Z lo deshace.
// Menú: Degelo → Montar fondos con parallax del Nivel 2
public static class Nivel2Backgrounds
{
    const string ScenePath = "Assets/_Scenes/Nivel2.unity";
    const string ZoneName = "Zona de reaparición (dibujo)";
    const string RootName = "Fondo Nivel 2", CaveName = "Fondo1", FarName = "Fondo2";
    const string Folder = "Assets/_Sprites/NIVEL 2/FONDO/Unido/";
    const string FarPath = Folder + "FondoLejano_blur.png";

    // Parallax (ver ParallaxLayer). Si ya existen, se respeta lo que haya puesto el usuario en el Inspector.
    static readonly Vector2 MidFactor = new Vector2(0.15f, 0.15f);
    static readonly Vector2 FarFactor = new Vector2(0.75f, 0.75f);

    // Imagen unida (píxeles): tamaño, paso entre trozos (se pisan 4 px) y tamaño de cada trozo
    const float CanvasW = 12580f, CanvasH = 10396f, StepX = 3144f, StepY = 3464f, TileW = 3148f, TileH = 3468f;
    // Esquina de arriba a la izquierda respecto al centro de la zona de reaparición (unidades locales)
    static readonly Vector2 Corner = new Vector2(-71.03f, 22.83f);

    [MenuItem("Degelo/Montar fondos con parallax del Nivel 2")]
    internal static void Setup()
    {
        if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("Nivel 2", "Sal del modo Play primero.", "OK"); return; }
        if (EditorSceneManager.GetActiveScene().path != ScenePath)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(ScenePath);
        }
        GameObject zone = Find(ZoneName);
        if (zone == null) { EditorUtility.DisplayDialog("Nivel 2", "No encuentro la zona de reaparición.", "OK"); return; }

        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName("Fondos del Nivel 2");
        Material material = zone.GetComponent<SpriteRenderer>() != null ? zone.GetComponent<SpriteRenderer>().sharedMaterial : null;

        Vector2 midFactor = MidFactor;
        GameObject old = Find(RootName);
        if (old != null)
        {
            ParallaxLayer p = old.GetComponent<ParallaxLayer>();
            if (p != null) midFactor = p.factor;
            Undo.DestroyObjectImmediate(old);
        }

        // Orden de dibujo: todo lo que no es fondo queda delante
        GameObject cave = Find(CaveName), far = Find(FarName);
        var pieces = new List<SpriteRenderer>();
        var level = new Bounds();
        bool any = false;
        foreach (SpriteRenderer sr in Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Exclude))
        {
            if (cave != null && sr.transform.IsChildOf(cave.transform)) continue;
            if (far != null && sr.transform.IsChildOf(far.transform)) continue;
            string top = sr.transform.root.name;
            if (top != "Arte Nivel 2" && top != "Arte Escenario 3") continue;
            pieces.Add(sr);
            if (any) level.Encapsulate(sr.bounds); else { level = sr.bounds; any = true; }
        }
        // Las piezas mandadas muy atrás (por debajo de −15) se recolocan seguidas (−16, −17...) sin cambiar cuál tapa a cuál
        List<int> deep = pieces.Select(x => x.sortingOrder).Where(o => o < -15).Distinct().OrderByDescending(o => o).ToList();
        foreach (SpriteRenderer sr in pieces)
        {
            int rank = deep.IndexOf(sr.sortingOrder);
            if (rank < 0) continue;
            Undo.RecordObject(sr, "Fondos del Nivel 2");
            sr.sortingOrder = -16 - rank;
        }
        // Números fijos: fondo nuevo −25, cuevas −33..−30, lejano −40 (más abajo solo si hubiera muchísimas piezas)
        int midOrder = Mathf.Min(-25, -17 - deep.Count), caveOrder = midOrder - 8, farOrder = midOrder - 15;

        // 1. Fondo del Nivel 2. Suelto en la escena: dentro de "Arte Escenario 3" contaría como nivel para la cámara
        float scale = zone.transform.lossyScale.x;
        Vector2 center = (Vector2)zone.transform.position + (Corner + new Vector2(CanvasW, -CanvasH) / 200f) * scale;
        var root = new GameObject(RootName);
        Undo.RegisterCreatedObjectUndo(root, RootName);
        root.transform.position = center;
        root.transform.localScale = new Vector3(scale, scale, 1f);
        root.AddComponent<ParallaxLayer>().factor = midFactor;
        int count = 0;
        for (int r = 0; r < 3; r++)
            for (int c = 0; c < 4; c++)
            {
                if (r == 0 && c == 3) continue;   // trozo vacío
                Sprite sprite = Import($"{Folder}Fondo_{r}_{c}.png");
                if (sprite == null) continue;
                var go = new GameObject($"Fondo {r}_{c}");
                go.transform.SetParent(root.transform, false);
                go.transform.localPosition = new Vector3((c * StepX + (TileW - CanvasW) * 0.5f) / 100f,
                                                         ((CanvasH - TileH) * 0.5f - r * StepY) / 100f, 0f);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sprite;
                sr.sortingOrder = midOrder;
                if (material != null) sr.sharedMaterial = material;
                count++;
            }
        if (any) level.Encapsulate(new Bounds(center, new Vector3(CanvasW, CanvasH) * scale / 100f));

        // 2. Las cuevas del Nivel 1 (se ven en la bajada), detrás del fondo nuevo y en su mismo orden entre ellas
        if (cave != null)
        {
            List<SpriteRenderer> parts = cave.GetComponentsInChildren<SpriteRenderer>(true).OrderBy(x => x.sortingOrder).ToList();
            for (int i = 0; i < parts.Count; i++)
            {
                Undo.RecordObject(parts[i], "Fondos del Nivel 2");
                parts[i].sortingOrder = caveOrder + i;
            }
        }

        // 3. El fondo lejano desenfocado, cubriendo todo el recorrido de la cámara
        Sprite farSprite = Import(FarPath);
        if (far == null)
        {
            far = new GameObject(FarName, typeof(SpriteRenderer), typeof(ParallaxLayer));
            Undo.RegisterCreatedObjectUndo(far, FarName);
            far.GetComponent<ParallaxLayer>().factor = FarFactor;
            if (material != null) far.GetComponent<SpriteRenderer>().sharedMaterial = material;
        }
        var farRenderer = far.GetComponent<SpriteRenderer>();
        Vector2 f = far.GetComponent<ParallaxLayer>().factor;
        Undo.RecordObject(far.transform, "Fondos del Nivel 2");
        Undo.RecordObject(farRenderer, "Fondos del Nivel 2");
        if (farSprite != null) farRenderer.sprite = farSprite;
        farRenderer.sortingOrder = farOrder;
        CameraFollow follow = Object.FindAnyObjectByType<CameraFollow>();
        float halfH = (follow != null ? follow.cameraSize + follow.lookDownExtraZoom : 3.5f) + 0.5f;
        float halfW = halfH * 2.4f;   // también en pantallas muy anchas
        Vector2 size = farRenderer.sprite.bounds.extents;
        float needX = Mathf.Abs(1f - f.x) * level.extents.x + halfW;
        float needY = Mathf.Abs(1f - f.y) * (level.extents.y + (follow != null ? follow.lookDownDistance : 4f)) + halfH;
        float farScale = Mathf.Max(needX / size.x, needY / size.y);
        far.transform.position = level.center;
        far.transform.localScale = new Vector3(farScale, farScale, 1f);

        EditorSceneManager.MarkSceneDirty(root.scene);
        Selection.activeGameObject = root;
        EditorUtility.DisplayDialog("Fondos del Nivel 2",
            $"Hecho: {count} de 11 trozos.\n\n" +
            $"Fondo Nivel 2: orden {midOrder}, parallax {midFactor.x}.\nFondo2 (lejano, desenfocado): orden {farOrder}, parallax {f.x}.\n\n" +
            "El parallax se cambia en el componente Parallax Layer de cada uno.\n\nGuarda la escena con Ctrl+S.", "OK");
    }

    private static Sprite Import(string path)
    {
        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp == null)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            imp = AssetImporter.GetAtPath(path) as TextureImporter;
        }
        if (imp == null) { Debug.LogError("No encuentro " + path); return null; }
        var s = new TextureImporterSettings();
        imp.ReadTextureSettings(s);
        if (imp.maxTextureSize != 4096 || s.spriteMeshType != SpriteMeshType.FullRect || s.wrapMode != TextureWrapMode.Clamp)
        {
            s.textureType = TextureImporterType.Sprite;
            s.spriteMode = (int)SpriteImportMode.Single;
            s.spritePixelsPerUnit = 100f;
            s.spriteAlignment = (int)SpriteAlignment.Center;
            s.spriteMeshType = SpriteMeshType.FullRect;
            s.mipmapEnabled = false;
            s.alphaIsTransparency = true;
            s.wrapMode = TextureWrapMode.Clamp;
            imp.SetTextureSettings(s);
            imp.maxTextureSize = 4096;
            imp.textureCompression = TextureImporterCompression.CompressedHQ;
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    private static GameObject Find(string name)
    {
        foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
            if (t.name == name) return t.gameObject;
        return null;
    }
}