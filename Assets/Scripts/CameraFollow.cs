using UnityEngine;
using UnityEngine.InputSystem;

public class CameraFollow : MonoBehaviour
{
    public Transform target;
    [SerializeField] public Vector3 offset = new Vector3(0f, 6f, -4f);
    [SerializeField] float turnStep = 45f;   // degrees per key press or button click
    [SerializeField] float turnSpeed = 240f; // degrees per second while easing to the new angle

    float yaw;        // current left and right angle around the target
    float targetYaw;  // the angle we are turning to

    // called by TurnLeftButton and the [ key
    public void TurnLeft()
    {
        targetYaw = targetYaw - turnStep;
    }

    // called by TurnRightButton and the ] key
    public void TurnRight()
    {
        targetYaw = targetYaw + turnStep;
    }

    void LateUpdate()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null)
        {
            if (keyboard.leftBracketKey.wasPressedThisFrame)
            {
                TurnLeft();
            }
            if (keyboard.rightBracketKey.wasPressedThisFrame)
            {
                TurnRight();
            }
        }

        // unscaled, so pause and fast forward do not change the turn speed
        yaw = Mathf.MoveTowardsAngle(yaw, targetYaw, turnSpeed * Time.unscaledDeltaTime);

        // turn the offset around the target, so the camera circles the player
        Vector3 turnedOffset = Quaternion.Euler(0f, yaw, 0f) * offset;
        transform.position = target.position + turnedOffset;
        transform.LookAt(target);
    }
}
