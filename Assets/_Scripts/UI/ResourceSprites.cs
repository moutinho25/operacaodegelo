using System.Collections.Generic;
using UnityEngine;

// Crea sprites con los dibujos numerados de Resources (nombre_1, nombre_2...). Quien los pide los libera con Release.
public static class ResourceSprites
{
    // pivotPx: punto de apoyo en píxeles desde arriba a la izquierda
    public static Sprite[] Load(string path, float pixelsPerUnit, System.Func<int, Vector2> pivotPx)
    {
        var list = new List<Sprite>();
        for (int i = 1; ; i++)
        {
            Texture2D tex = Resources.Load<Texture2D>(path + "_" + i);
            if (tex == null) break;
            Vector2 p = pivotPx(i);
            list.Add(Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(p.x / tex.width, 1f - p.y / tex.height),
                                   pixelsPerUnit, 0, SpriteMeshType.FullRect));
        }
        return list.ToArray();
    }

    public static void Release(Sprite[] sprites)
    {
        if (sprites == null) return;
        foreach (Sprite s in sprites) if (s != null) Object.Destroy(s);
    }
}