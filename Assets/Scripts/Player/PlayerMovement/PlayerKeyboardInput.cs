using UnityEngine;
using UnityEngine.InputSystem;

// Reads the keyboard and passes it to PlayerMovement and PlayerPush.
// Untick this script on a dummy. A bot will later have its own script that calls the same methods.
//   W A S D = move, Space = jump, Left Ctrl = dive, E = push
[RequireComponent(typeof(PlayerMovement))]
public class PlayerKeyboardInput : MonoBehaviour
{
    [SerializeField] Transform cameraTransform;   // Main Camera with PlayerCamera. Leave empty for world-axis controls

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
        Vector3 input = new Vector3(x, 0f, z);

        // With a PlayerCamera, W means "away from the camera". Only the camera's left-right angle
        // is used, so the camera looking down does not push the player into the ground.
        if (cameraTransform != null)
        {
            input = Quaternion.Euler(0f, cameraTransform.eulerAngles.y, 0f) * input;
        }
        movement.SetMoveInput(input);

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
