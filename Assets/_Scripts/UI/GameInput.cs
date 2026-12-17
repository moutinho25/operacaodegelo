using UnityEngine;
using UnityEngine.InputSystem;

// Qué está usando el jugador: mando o teclado/ratón (lo último que tocó). Se crea solo.
// Los menús, carteles y avisos miran UsingGamepad para enseñar los botones que tocan. Con el mando se esconde el ratón.
[DefaultExecutionOrder(-200)]
public class GameInput : MonoBehaviour
{
    public static bool UsingGamepad { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Create()
    {
        UsingGamepad = Gamepad.current != null && Keyboard.current == null;
        GameObject go = new GameObject("Detector de mando (auto)");
        DontDestroyOnLoad(go);
        go.AddComponent<GameInput>();
    }

    private void Update()
    {
        Keyboard k = Keyboard.current;
        Mouse m = Mouse.current;
        Gamepad g = Gamepad.current;
        bool was = UsingGamepad;
        if (g != null && PadUsed(g)) UsingGamepad = true;
        else if ((k != null && k.anyKey.wasPressedThisFrame)
                 || (m != null && (m.leftButton.wasPressedThisFrame || m.delta.ReadValue().sqrMagnitude > 9f))) UsingGamepad = false;
        if (was != UsingGamepad) Cursor.visible = !UsingGamepad;
    }

    private static bool PadUsed(Gamepad g) =>
        g.leftStick.ReadValue().magnitude > 0.5f || g.rightStick.ReadValue().magnitude > 0.5f || g.dpad.ReadValue().magnitude > 0.5f
        || g.buttonSouth.wasPressedThisFrame || g.buttonEast.wasPressedThisFrame || g.buttonWest.wasPressedThisFrame
        || g.buttonNorth.wasPressedThisFrame || g.startButton.wasPressedThisFrame || g.selectButton.wasPressedThisFrame
        || g.leftShoulder.wasPressedThisFrame || g.rightShoulder.wasPressedThisFrame;

    // Analógico izquierdo y cruceta juntos
    public static Vector2 PadDirection()
    {
        Gamepad g = Gamepad.current;
        return g == null ? Vector2.zero : Vector2.ClampMagnitude(g.leftStick.ReadValue() + g.dpad.ReadValue(), 1f);
    }

    private void OnDestroy() => Cursor.visible = true;
}