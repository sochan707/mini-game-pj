using UnityEngine;

// Third-person camera for Color Drop and Crown Rush.
// Stays behind the player's back, swings around when the player turns,
// and moves in front of walls so it never looks through them.
public class PlayerCamera : MonoBehaviour
{
    [SerializeField] Transform target;              // the Player

    [Header("Position")]
    [SerializeField] float distance = 5f;           // how far behind
    [SerializeField] float height = 3f;             // how far above
    [SerializeField] float lookHeight = 1f;         // aim at the chest, not the feet

    [Header("Smoothing")]
    [SerializeField] float turnSmooth = 0.4f;       // seconds to swing behind the player
    [SerializeField] float followSmooth = 0.1f;     // seconds for the position to catch up
    [SerializeField] float deadZone = 135f;         // don't swing when the player faces the camera (S key)

    [Header("Walls")]
    [SerializeField] LayerMask obstacleLayers;      // Everything except the Player layer
    [SerializeField] float cameraRadius = 0.3f;     // size of the wall-check sphere
    [SerializeField] float minDistance = 1.2f;      // never closer than this, or we are inside the blob
    [SerializeField] float maxTurnSpeed = 120f;     // fastest the camera can swing, degrees per second
    [SerializeField] float returnSpeed = 4f;        // how fast we move back out after a wall

    float angleY;            // the camera's left-right angle (around the Y axis)
    float angleYVelocity;    // used by SmoothDampAngle
    Vector3 followVelocity;  // used by SmoothDamp
    float currentDistance;

    void Start()
    {
        angleY = target.eulerAngles.y;
        currentDistance = distance;
    }

    void LateUpdate()
    {
        // Swing toward the player's back, unless the player is facing us.
        float playerAngleY = target.eulerAngles.y;
        float difference = Mathf.DeltaAngle(angleY, playerAngleY);
        if (Mathf.Abs(difference) < deadZone)
        {
            angleY = Mathf.SmoothDampAngle(angleY, playerAngleY, ref angleYVelocity, turnSmooth, maxTurnSpeed);
        }

        // Where the camera wants to be: behind and above the player.
        Quaternion rotation = Quaternion.Euler(0f, angleY, 0f);
        Vector3 pivot = target.position + Vector3.up * lookHeight;
        Vector3 wanted = target.position - rotation * Vector3.forward * distance + Vector3.up * height;
        Vector3 direction = (wanted - pivot).normalized;
        float fullDistance = Vector3.Distance(pivot, wanted);

        // Is a wall between the player and that spot?
        RaycastHit hit;
        bool blocked = Physics.SphereCast(pivot, cameraRadius, direction, out hit, fullDistance, obstacleLayers, QueryTriggerInteraction.Ignore);

        if (blocked)
        {
            // Jump in front of the wall right away. A smooth move would show the wall for a few frames.
            currentDistance = Mathf.Max(hit.distance, minDistance);
            transform.position = pivot + direction * currentDistance;
        }
        else
        {
            // Path is clear: slowly move back out to the full distance.
            currentDistance = Mathf.MoveTowards(currentDistance, fullDistance, returnSpeed * Time.deltaTime);
            Vector3 goal = pivot + direction * currentDistance;
            transform.position = Vector3.SmoothDamp(transform.position, goal, ref followVelocity, followSmooth);
        }

        transform.LookAt(pivot);
    }
}
