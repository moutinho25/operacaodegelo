using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Monta los dibujos de los pingüinos NPC (los que se rescatan) en el prefab Assets/_Prefabs/Pinguim.prefab.
// Originales: D:\operacaodegelo\Animações pinguins npc_s\<especie>\ (10 PNG 1920×1200 cada una, en orden de nombre),
// recortados todos igual (480, 40, 980×1110) a Assets/_Sprites/NPC/<Especie>/<Especie>_1..10.png.
// El 1 es parado; del 2 al 10, saludar. Miran a la derecha.
// - Importa los PNG con el pivote en los pies (el mismo en todos los de una especie: no saltan al saludar)
//   y el dibujo parado midiendo 1 unidad; NpcPenguinAnimator lo escala al tamaño real de cada especie
//   respecto al protagonista (emperador, el más grande): ver HeightVsPlayer.
// - En el prefab: apaga el cuadrado del greybox (no lo borra), crea el hijo "Visual" en la base del cuadrado
//   y añade NpcPenguinAnimator con los dibujos de cada especie.
// - En la escena abierta: añade a la mochila (BackpackUI) las especies nuevas que le falten (Rei, Magalhães...).
// Menú: Degelo → Montar sprites de los pingüinos NPC
public static class NpcSpriteSetup
{
    const string PrefabPath = "Assets/_Prefabs/Pinguim.prefab";
    const string Folder = "Assets/_Sprites/NPC";
    const int FrameCount = 10;
    const int SortingOrder = -1;         // justo detrás del jugador (0)

    static readonly (PenguinSpecies species, string folder)[] Species =
    {
        (PenguinSpecies.Adelie, "Adelie"),
        (PenguinSpecies.Chinstrap, "Chinstrap"),
        (PenguinSpecies.Gentoo, "Gentoo"),
        (PenguinSpecies.King, "King"),
        (PenguinSpecies.Macaroni, "Macaroni"),
        (PenguinSpecies.Magellanic, "Magellanic"),
        (PenguinSpecies.Rockhopper, "Rockhopper"),
    };

    // Alto de cada especie respecto al protagonista (pingüino emperador, el más grande). Orden de la tabla del usuario:
    // (13/12: suavizado a petición del usuario, "solo que se note que son más pequeños", no las medidas reales)
    // Emperor > King > Gentoo > Magellanic > Macaroni > Adélie > Chinstrap > Rockhopper
    private static float HeightVsPlayer(PenguinSpecies s)
    {
        switch (s)
        {
            case PenguinSpecies.King: return 0.90f;
            case PenguinSpecies.Gentoo: return 0.80f;
            case PenguinSpecies.Magellanic: return 0.76f;
            case PenguinSpecies.Macaroni: return 0.73f;
            case PenguinSpecies.Adelie: return 0.70f;
            case PenguinSpecies.Chinstrap: return 0.67f;
            case PenguinSpecies.Rockhopper: return 0.64f;
            default: return 1f;
        }
    }

    [MenuItem("Degelo/Montar sprites de los pingüinos NPC")]
    private static void Setup()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Pingüinos NPC", "Sal del modo Play primero.", "OK");
            return;
        }


        // ---------- 2. Importar ----------
        var list = new List<NpcPenguinAnimator.SpeciesFrames>();
        foreach (var (species, folder) in Species)
        {
            string first = $"{Folder}/{folder}/{folder}_1.png";
            if (!File.Exists(first)) { Debug.LogWarning($"Pingüinos NPC: falta {first}"); continue; }
            Measure(first, out float drawnHeight, out float feetY, out float feetX);
            float ppu = drawnHeight;   // el dibujo parado mide 1 unidad; NpcPenguinAnimator lo escala a su tamaño

            var frames = new List<Sprite>();
            for (int i = 1; i <= FrameCount; i++)
            {
                string path = $"{Folder}/{folder}/{folder}_{i}.png";
                if (!File.Exists(path)) break;
                Sprite s = ImportSprite(path, ppu, feetX, feetY);
                if (s != null) frames.Add(s);
            }
            list.Add(new NpcPenguinAnimator.SpeciesFrames { species = species, frames = frames.ToArray(), heightVsPlayer = HeightVsPlayer(species) });
        }

        // ---------- 3. Prefab ----------
        GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            SpriteRenderer square = root.GetComponent<SpriteRenderer>();
            int layerId = square != null ? square.sortingLayerID : 0;
            if (square != null) square.enabled = false;   // el cuadrado del greybox (se puede volver a encender)

            Transform visual = root.transform.Find("Visual");
            if (visual == null)
            {
                visual = new GameObject("Visual").transform;
                visual.SetParent(root.transform, false);
            }
            visual.localPosition = new Vector3(0f, -0.5f, 0f);   // base del cuadrado de 1×1 = los pies
            Vector3 sc = root.transform.localScale;
            visual.localScale = new Vector3(1f / Mathf.Abs(sc.x), 1f / Mathf.Abs(sc.y), 1f);

            SpriteRenderer sr = visual.GetComponent<SpriteRenderer>();
            if (sr == null) sr = visual.gameObject.AddComponent<SpriteRenderer>();
            sr.sortingLayerID = layerId;
            sr.sortingOrder = SortingOrder;
            sr.color = Color.white;
            if (square != null) sr.sharedMaterial = square.sharedMaterial;
            if (list.Count > 0 && list[0].frames.Length > 0) sr.sprite = list[0].frames[0];

            NpcPenguinAnimator anim = root.GetComponent<NpcPenguinAnimator>();
            if (anim == null) anim = root.AddComponent<NpcPenguinAnimator>();
            anim.spriteRenderer = sr;
            anim.speciesFrames = list.ToArray();

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        // ---------- 4. Nombres de las especies nuevas en la mochila ----------
        int added = 0;
        BackpackUI ui = Object.FindAnyObjectByType<BackpackUI>(FindObjectsInactive.Include);
        if (ui != null)
        {
            var defaults = new[]
            {
                new BackpackUI.SpeciesVisual(PenguinSpecies.King, "Rei", new Color(0.98f, 0.75f, 0.35f)),
                new BackpackUI.SpeciesVisual(PenguinSpecies.Magellanic, "Magalhães", new Color(0.75f, 0.75f, 0.8f)),
                new BackpackUI.SpeciesVisual(PenguinSpecies.Rockhopper, "Saltador-da-rocha", new Color(1f, 0.9f, 0.4f)),
            };
            Undo.RecordObject(ui, "Especies nuevas en la mochila");
            foreach (var d in defaults)
            {
                bool has = false;
                foreach (var v in ui.speciesVisuals) if (v.species == d.species) { has = true; break; }
                if (has) continue;
                ui.speciesVisuals.Add(new BackpackUI.SpeciesVisual(d.species, d.displayName, d.color));
                added++;
            }
            if (added > 0)
            {
                EditorUtility.SetDirty(ui);
                EditorSceneManager.MarkSceneDirty(ui.gameObject.scene);
            }
        }

        // Fuera del greybox: avisar si alguna copia de la escena tenía el cuadrado cambiado a mano
        int overridden = 0;
        foreach (PenguinPickup p in Object.FindObjectsByType<PenguinPickup>(FindObjectsInactive.Include))
        {
            SpriteRenderer rootSr = p.GetComponent<SpriteRenderer>();
            if (rootSr != null && rootSr.enabled) overridden++;
        }

        EditorUtility.DisplayDialog("Pingüinos NPC",
            $"Hecho: {list.Count} especies en el prefab Pinguim (se guarda solo).\n" +
            (added > 0 ? $"Añadidas {added} especies a la mochila: guarda la escena con Ctrl+S.\n" : "") +
            (overridden > 0 ? $"\nOjo: {overridden} pingüinos de la escena siguen mostrando el cuadrado (lo encendiste a mano en esa copia). Apágale el Sprite Renderer del objeto (no el de Visual).\n" : "") +
            "\nDale a Play: están parados y cada 4–8 s saludan.", "OK");
    }

    // Alto visible (px), fila de los pies desde arriba y centro de los pies (px desde la izquierda)
    private static void Measure(string path, out float height, out float feetYFromTop, out float feetCenterX)
    {
        Color32[] px = DegeloEditorUtils.ReadPixels(path, out int w, out int h);
        int bottom = -1, top = -1;   // fila 0 = abajo
        for (int y = 0; y < h && bottom < 0; y++)
            for (int x = 0; x < w; x++) if (px[y * w + x].a > 128) { bottom = y; break; }
        for (int y = h - 1; y >= 0 && top < 0; y--)
            for (int x = 0; x < w; x++) if (px[y * w + x].a > 128) { top = y; break; }
        if (bottom < 0) { height = h; feetYFromTop = h; feetCenterX = w * 0.5f; return; }

        height = top - bottom + 1;
        feetYFromTop = h - bottom;
        int band = bottom + Mathf.Max(1, Mathf.RoundToInt(height * 0.08f));
        double sum = 0; long n = 0;
        for (int y = bottom; y <= band; y++)
            for (int x = 0; x < w; x++) if (px[y * w + x].a > 128) { sum += x; n++; }
        feetCenterX = n > 0 ? (float)(sum / n) : w * 0.5f;
    }

    private static Sprite ImportSprite(string path, float ppu, float pivotX, float feetYFromTop)
    {
        TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp == null) return null;
        imp.GetSourceTextureWidthAndHeight(out int w, out int h);
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.spritePixelsPerUnit = ppu;
        imp.mipmapEnabled = false;
        imp.alphaIsTransparency = true;
        TextureImporterSettings s = new TextureImporterSettings();
        imp.ReadTextureSettings(s);
        s.spriteAlignment = (int)SpriteAlignment.Custom;
        s.spritePivot = new Vector2(pivotX / w, (h - feetYFromTop) / h);
        imp.SetTextureSettings(s);
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
}
