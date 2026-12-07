using UnityEngine;
using UnityEngine.InputSystem;

// Reads the keyboard and passes it to PlayerMovement and PlayerPush.
// Untick this script on a dummy. A bot will later have its own script that calls the same methods.
//   W A S D = move, Space = jump, Left Ctrl = dive, E = push
[RequireComponent(typeof(PlayerMovement))]
public class PlayerKeyboardInput : MonoBehaviour
{
    PlayerMovement movement;
    PlayerPush push;

    void Awake()
    {
        movement = GetComponent<PlayerMovement>();
        push = GetComponent<PlayerPush>();
    }

    void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
        {
            movement.SetMoveInput(Vector3.zero);
            return;
        }

        float x = 0f;
        float z = 0f;
        if (keyboard.dKey.isPressed) x = x + 1f;
        if (keyboard.aKey.isPressed) x = x - 1f;
        if (keyboard.wKey.isPressed) z = z + 1f;
        if (keyboard.sKey.isPressed) z = z - 1f;
        movement.SetMoveInput(new Vector3(x, 0f, z));

        if (keyboard.spaceKey.wasPressedThisFrame)
        {
            movement.PressJump();
        }
        if (keyboard.leftCtrlKey.wasPressedThisFrame)
        {
            movement.PressDive();
        }
        if (keyboard.eKey.wasPressedThisFrame && push != null)
        {
            push.TryPush();
        }
    }

    // Stop walking if this script gets turned off while a key is held.
    void OnDisable()
    {
        if (movement != null)
        {
            movement.SetMoveInput(Vector3.zero);
        }
    }
}
