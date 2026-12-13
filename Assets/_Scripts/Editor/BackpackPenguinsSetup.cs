using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Pone los pingüinos dibujados dentro de la mochila: dos huecos por especie, cada uno en su sitio sobre las rocas
// (como en D:\operacaodegelo\mochila\referencia pinguinos.png). Los huecos empiezan escondidos; BackpackUI enseña
// tantos como pingüinos de esa especie haya en la mochila (máximo 2: Backpack.maxPerSpecies).
// Dibujos: D:\operacaodegelo\mochila\1..14.png (lienzos de 1920×1080 con cada pingüino ya en su sitio), recortados
// el 13/12 a Assets/_Sprites/Mochila/Pinguins/Mochila_<Especie>_<n>.png. Aquí se guarda dónde estaba cada recorte.
// Menú: Degelo → Montar pingüinos de la mochila (se puede repetir; antes, "Montar dibujo de la mochila").
public static class BackpackPenguinsSetup
{
    const string Folder = "Assets/_Sprites/Mochila/Pinguins";
    const string ContainerName = "Pinguins";
    const string ArtName = "Interfaz";   // el dibujo de la mochila (BackpackArtSetup)

    // Recorte de cada dibujo en el lienzo de 1920×1080 (px desde arriba a la izquierda): x0, y0, x1, y1
    static readonly (PenguinSpecies species, string file, float x0, float y0, float x1, float y1)[] Slots =
    {
        (PenguinSpecies.Adelie,     "Adelie_1",     186, 382, 343, 567),   // 4.png
        (PenguinSpecies.Adelie,     "Adelie_2",     338, 410, 471, 575),   // 12.png
        (PenguinSpecies.Chinstrap,  "Chinstrap_1",  206, 638, 423, 859),   // 10.png
        (PenguinSpecies.Chinstrap,  "Chinstrap_2",  418, 626, 587, 831),   // 7.png
        (PenguinSpecies.Macaroni,   "Macaroni_1",   318, 174, 487, 367),   // 8.png
        (PenguinSpecies.Macaroni,   "Macaroni_2",   478, 138, 643, 343),   // 11.png
        (PenguinSpecies.Gentoo,     "Gentoo_1",     510, 506, 671, 699),   // 3.png
        (PenguinSpecies.Gentoo,     "Gentoo_2",     606, 646, 759, 835),   // 2.png
        (PenguinSpecies.Magellanic, "Magellanic_1", 558, 310, 707, 499),   // 6.png
        (PenguinSpecies.Magellanic, "Magellanic_2", 698, 290, 899, 499),   // 9.png
        (PenguinSpecies.King,       "King_1",       810, 522, 963, 755),   // 5.png
        (PenguinSpecies.King,       "King_2",       934, 518, 1111, 739),  // 13.png
        (PenguinSpecies.Rockhopper, "Rockhopper_1", 554, 758, 711, 963),   // 1.png
        (PenguinSpecies.Rockhopper, "Rockhopper_2", 714, 842, 967, 967),   // 14.png
    };

    [MenuItem("Degelo/Montar pingüinos de la mochila")]
    private static void Setup()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Mochila", "Sal del modo Play primero.", "OK");
            return;
        }

        BackpackUI ui = Object.FindAnyObjectByType<BackpackUI>(FindObjectsInactive.Include);
        if (ui == null || ui.panel == null)
        {
            EditorUtility.DisplayDialog("Mochila", "No hay ningún BackpackUI con 'Panel' asignado en la escena abierta.", "OK");
            return;
        }
        RectTransform panel = ui.panel.GetComponent<RectTransform>();

        // ---------- 1. Contenedor, justo encima del dibujo de la mochila ----------
        Transform old = panel.Find(ContainerName);
        if (old != null) Undo.DestroyObjectImmediate(old.gameObject);

        GameObject container = new GameObject(ContainerName, typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(container, "Pingüinos de la mochila");
        RectTransform containerRect = (RectTransform)container.transform;
        containerRect.SetParent(panel, false);
        containerRect.anchorMin = Vector2.zero;
        containerRect.anchorMax = Vector2.one;
        containerRect.offsetMin = containerRect.offsetMax = Vector2.zero;
        Transform art = panel.Find(ArtName);
        containerRect.SetSiblingIndex(art != null ? art.GetSiblingIndex() + 1 : 0);

        // ---------- 2. Un hueco por dibujo. Los de más arriba primero: los de delante tapan a los de detrás ----------
        var ordered = new List<(PenguinSpecies species, string file, float x0, float y0, float x1, float y1)>(Slots);
        ordered.Sort((a, b) => a.y1.CompareTo(b.y1));

        var slotsBySpecies = new Dictionary<PenguinSpecies, List<Image>>();
        int missing = 0;
        foreach (var s in ordered)
        {
            Sprite sprite = ImportSprite($"{Folder}/Mochila_{s.file}.png");
            if (sprite == null) { missing++; continue; }

            GameObject go = new GameObject(s.file, typeof(RectTransform), typeof(Image), typeof(Button), typeof(Outline));
            Undo.RegisterCreatedObjectUndo(go, "Pingüinos de la mochila");
            RectTransform rect = (RectTransform)go.transform;
            rect.SetParent(containerRect, false);
            BackpackArtSetup.Place(rect, new Vector2((s.x0 + s.x1) * 0.5f, (s.y0 + s.y1) * 0.5f), new Vector2(s.x1 - s.x0, s.y1 - s.y0));

            Image image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.alphaHitTestMinimumThreshold = 0.5f;   // los clics solo cuentan sobre el dibujo (no en lo transparente)

            go.GetComponent<Button>().transition = Selectable.Transition.None;   // el borde de selección ya lo marca
            go.GetComponent<Outline>().enabled = false;
            go.SetActive(false);   // BackpackUI enseña solo los que hay en la mochila

            if (!slotsBySpecies.TryGetValue(s.species, out List<Image> list))
                slotsBySpecies[s.species] = list = new List<Image>();
            list.Add(image);
        }

        // Dentro de cada especie, el hueco 1 primero (el primer rescatado va ahí)
        foreach (List<Image> list in slotsBySpecies.Values)
            list.Sort((a, b) => string.CompareOrdinal(a.name, b.name));

        // ---------- 3. Asignar los huecos a cada especie en BackpackUI ----------
        Undo.RecordObject(ui, "Pingüinos de la mochila");
        foreach (var pair in slotsBySpecies)
        {
            BackpackUI.SpeciesVisual visual = ui.speciesVisuals.Find(v => v.species == pair.Key);
            if (visual == null)
            {
                visual = new BackpackUI.SpeciesVisual(pair.Key, pair.Key.ToString(), Color.white);
                ui.speciesVisuals.Add(visual);
            }
            visual.slots = pair.Value.ToArray();
        }
        EditorUtility.SetDirty(ui);

        EditorSceneManager.MarkSceneDirty(panel.gameObject.scene);
        Selection.activeGameObject = container;
        EditorUtility.DisplayDialog("Mochila",
            $"Hecho: {Slots.Length - missing} pingüinos colocados sobre las rocas (en \"{ContainerName}\", escondidos hasta que los rescates)." +
            (missing > 0 ? $"\n\nFaltan {missing} dibujos en {Folder}." : "") +
            "\n\nGuarda la escena con Ctrl+S y dale a Play.", "OK");
    }

    private static Sprite ImportSprite(string path)
    {
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return null;
        }
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.textureCompression = TextureImporterCompression.Uncompressed;   // pequeños y nítidos
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.isReadable = true;   // necesario para alphaHitTestMinimumThreshold
        TextureImporterSettings settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        importer.SetTextureSettings(settings);
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
}
