using UnityEngine;
using UnityEngine.InputSystem;

public class CameraFollow : MonoBehaviour
{
    public Transform target;
    [SerializeField] public Vector3 offset = new Vector3(0f, 6f, -4f);
    [SerializeField] float dragSpeed = 0.2f; // degrees per pixel of mouse movement

    float yaw;          // extra left and right angle from dragging
    float lastMouseX;   // mouse x in the last frame of the drag
    bool dragging;

    void LateUpdate()
    {
        // The mouse position is used, not mouse.delta and not a locked cursor,
        // because a locked cursor gave no movement in the Editor.
        Mouse mouse = Mouse.current;
        if (mouse != null && mouse.rightButton.isPressed)
        {
            float x = mouse.position.ReadValue().x;
            if (dragging)
            {
                yaw = yaw + (x - lastMouseX) * dragSpeed;
            }
            lastMouseX = x;
            dragging = true;
        }
        else
        {
            dragging = false;
        }

        // turn the offset around the target, so the camera circles the player
        Vector3 turnedOffset = Quaternion.Euler(0f, yaw, 0f) * offset;
        transform.position = target.position + turnedOffset;
        transform.LookAt(target);
    }
}
