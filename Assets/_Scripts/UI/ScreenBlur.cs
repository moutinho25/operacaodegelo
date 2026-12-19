using UnityEngine;

// Copia borrosa de una imagen, sin shaders: se reduce a la mitad varias veces y se vuelve a ampliar paso a paso.
// Quien la pide tiene que liberarla (Release + Destroy).
public static class ScreenBlur
{
    public static RenderTexture Make(Texture source, int steps)
    {
        int w = source.width, h = source.height;
        RenderTexture current = Temp(w, h);
        Graphics.Blit(source, current);
        for (int i = 0; i < steps * 2; i++)
        {
            bool shrink = i < steps;
            w = shrink ? Mathf.Max(1, w / 2) : w * 2;
            h = shrink ? Mathf.Max(1, h / 2) : h * 2;
            RenderTexture next = Temp(w, h);
            Graphics.Blit(current, next);
            RenderTexture.ReleaseTemporary(current);
            current = next;
        }
        var result = new RenderTexture(w, h, 0) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        Graphics.Blit(current, result);
        RenderTexture.ReleaseTemporary(current);
        return result;
    }

    private static RenderTexture Temp(int w, int h)
    {
        RenderTexture t = RenderTexture.GetTemporary(w, h, 0);
        t.filterMode = FilterMode.Bilinear;
        return t;
    }
}