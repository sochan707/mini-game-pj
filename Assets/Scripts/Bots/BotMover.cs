using UnityEngine;

[RequireComponent(typeof(PlayerMovement))]
public class BotMover : MonoBehaviour
{
    [SerializeField] float arriveDistance = 0.4f;
    [SerializeField] float edgeCheckAhead = 0.8f;
    [SerializeField] Transform testGoal;
    [SerializeField] bool canJumpGaps = true;
    [SerializeField] float jumpDistance = 4.5f;
    [SerializeField] float longJumpDistance = 7.8f;

    PlayerMovement movement;
    Vector3 goal;
    bool hasGoal;

    void Awake()
    {
        movement = GetComponent<PlayerMovement>();
    }

    public void SetGoal(Vector3 point)
    {
        goal = point;
        hasGoal = true;
    }

    public void Stop()
    {
        hasGoal = false;
    }

    // true if there is tile under the point
    // bot will use small sphere instead of a thin ray,
    // so the cracks between tiles still count as ground
    // but not the holes i guess
    public bool HasGroundAt(Vector3 point)
    {
        RaycastHit hit;
        return Physics.SphereCast(point, 0.3f, Vector3.down, out hit, 1.2f, ~0, QueryTriggerInteraction.Ignore);
    }

    public bool IsInFront(Vector3 target, float range)
    {
        Vector3 toTarget = target - transform.position;
        toTarget.y = 0f;
        if (toTarget.magnitude > range)
        {
            return false;
        }
        return Vector3.Angle(transform.forward, toTarget) < 30f;
    }

    void Update()
    {
        if (testGoal != null)
        {
            SetGoal(testGoal.position);
        }

        if (!hasGoal)
        {
            movement.SetMoveInput(Vector3.zero);
            return;
        }

        Vector3 toGoal = goal - transform.position;
        toGoal.y = 0;

        if (toGoal.magnitude < arriveDistance)
        {
            movement.SetMoveInput(Vector3.zero);
            return;
        }

        Vector3 direction = toGoal.normalized;
        if (!movement.IsGrounded())
        {
            movement.SetMoveInput(direction);
            return;
        }

        if (!HasGroundAt(transform.position + direction * edgeCheckAhead))
        {
            bool groundAfterGap = HasGroundAt(transform.position + direction * jumpDistance) || HasGroundAt(transform.position + direction * longJumpDistance);
            if (canJumpGaps && groundAfterGap)
            {
                movement.SetMoveInput(direction);
                movement.PressJump();
                return;
            }
            movement.SetMoveInput(Vector3.zero);
            return;
        }

        movement.SetMoveInput(direction);
    }

    void OnDrawGizmos()
    {
        if (hasGoal)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(transform.position, goal);
        }
    }
}