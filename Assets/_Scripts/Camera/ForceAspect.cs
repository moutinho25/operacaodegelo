using UnityEngine;

// El juego siempre se ve en 16:9 (17/12). En pantallas con otra forma salen franjas negras en vez de enseñar más nivel.
// En la build se dibuja a la resolución 16:9 más grande que cabe en el monitor; la pantalla completa en ventana de Unity
// la amplía sin deformarla y pone las franjas (así valen igual la cámara, los menús, el vídeo y el ratón).
// En modo ventana, la ventana vuelve sola a 16:9. En el editor lo hace Editor/GameView16x9.cs.
public class ForceAspect : MonoBehaviour
{
    private const float Aspect = 16f / 9f;
    private const float Tolerance = 0.01f;
    private const float CheckEvery = 0.5f;   // segundos entre comprobaciones (cambio de monitor, Alt+Enter, estirar la ventana)

    private float nextCheck;
    private int lastWidth, lastHeight;

#if !UNITY_EDITOR && UNITY_STANDALONE
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Create()
    {
        GameObject go = new GameObject("Pantalla 16:9 (auto)");
        DontDestroyOnLoad(go);
        go.AddComponent<ForceAspect>();
        Apply();
    }
#endif

    private void Update()
    {
        if (Time.unscaledTime < nextCheck) return;
        nextCheck = Time.unscaledTime + CheckEvery;

        // Mientras se está estirando la ventana no se toca: se espera a que el tamaño se quede quieto
        bool still = Screen.width == lastWidth && Screen.height == lastHeight;
        lastWidth = Screen.width;
        lastHeight = Screen.height;
        if (still && !IsRight(Screen.width, Screen.height)) Apply();
    }

    private static bool IsRight(int width, int height) => height > 0 && Mathf.Abs((float)width / height - Aspect) <= Tolerance;

    private static void Apply()
    {
        bool windowed = Screen.fullScreenMode == FullScreenMode.Windowed;
        int width = windowed ? Screen.width : Display.main.systemWidth;
        int height = windowed ? Screen.height : Display.main.systemHeight;
        if (!IsRight(width, height))
        {
            // El rectángulo 16:9 más grande que cabe
            if ((float)width / height > Aspect) width = Mathf.RoundToInt(height * Aspect);
            else height = Mathf.RoundToInt(width / Aspect);
        }
        Screen.SetResolution(width, height, windowed ? FullScreenMode.Windowed : FullScreenMode.FullScreenWindow);
    }
}
