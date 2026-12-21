using UnityEngine;
using UnityEngine.InputSystem;

public class CameraFollow : MonoBehaviour
{
    public Transform target;
    [SerializeField] public Vector3 offset = new Vector3(0f, 6f, -4f);
    [SerializeField] float turnSpeed = 120f; // degrees per second while [ or ] is held

    float yaw; // current left and right angle around the target

    void LateUpdate()
    {
        // unscaled, so pause and fast forward do not change the turn speed
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null)
        {
            if (keyboard.leftBracketKey.isPressed)
            {
                yaw = yaw - turnSpeed * Time.unscaledDeltaTime;
            }
            if (keyboard.rightBracketKey.isPressed)
            {
                yaw = yaw + turnSpeed * Time.unscaledDeltaTime;
            }
        }

        // turn the offset around the target, so the camera circles the player
        Vector3 turnedOffset = Quaternion.Euler(0f, yaw, 0f) * offset;
        transform.position = target.position + turnedOffset;
        transform.LookAt(target);
    }
}
