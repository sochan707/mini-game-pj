using UnityEngine;
using UnityEngine.InputSystem;

public class CameraFollow : MonoBehaviour
{
    public Transform target;
    [SerializeField] public Vector3 offset = new Vector3(0f, 6f, -4f);
    [SerializeField] float dragSpeed = 0.2f; // degrees per pixel of mouse movement

    float yaw; // extra left and right angle from dragging

    void LateUpdate()
    {
        Mouse mouse = Mouse.current;
        if (mouse != null && mouse.rightButton.isPressed)
        {
            yaw = yaw + mouse.delta.ReadValue().x * dragSpeed;
            Cursor.lockState = CursorLockMode.Locked;
        }
        else
        {
            Cursor.lockState = CursorLockMode.None;
        }

        // turn the offset around the target, so the camera circles the player
        Vector3 turnedOffset = Quaternion.Euler(0f, yaw, 0f) * offset;
        transform.position = target.position + turnedOffset;
        transform.LookAt(target);
    }

    // spectate turns this script off. Free the cursor in case the button was still held.
    void OnDisable()
    {
        Cursor.lockState = CursorLockMode.None;
    }
}
