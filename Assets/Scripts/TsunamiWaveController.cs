using UnityEngine;

// The root marks the leading edge at water level; the model sits behind it.
[RequireComponent(typeof(Rigidbody))]
public class TsunamiWaveController : MonoBehaviour
{
    [Header("Route")]
    [SerializeField] TsunamiCameraController scrollingCamera;
    [Tooltip("The wave's leading edge stops here, independently of the camera's Goal.")]
    [SerializeField] Transform goal;

    [Header("Rise after the camera intro")]
    [SerializeField, Min(0f)] float riseDuration = 2.5f;
    [Tooltip("Distance below water to hide the entire wave before it rises.")]
    [SerializeField, Min(0f)] float submergedDepth = 14.1f;
    [SerializeField] Collider damageTrigger;
    [SerializeField] Renderer[] waveRenderers;

    Rigidbody body;
    Vector3 surfaceStart;
    Vector3 surfaceGoal;
    float riseElapsed;
    float distanceTravelled;

    public bool HasReachedGoal { get; private set; }

    void Awake()
    {
        body = GetComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;
        body.interpolation = RigidbodyInterpolation.Interpolate;
    }

    void OnEnable()
    {
        if (scrollingCamera == null || goal == null || damageTrigger == null)
        {
            Debug.LogError("Tsunami wave needs its scrolling camera, goal and damage trigger.", this);
            enabled = false;
            return;
        }

        surfaceStart = transform.position;
        surfaceGoal = new Vector3(goal.position.x, surfaceStart.y, goal.position.z);
        riseElapsed = 0f;
        distanceTravelled = 0f;
        HasReachedGoal = false;
        body.position = surfaceStart - Vector3.up * Mathf.Max(0f, submergedDepth);
        SetVisible(false);
        damageTrigger.enabled = false;
    }

    void FixedUpdate()
    {
        Advance(Time.fixedDeltaTime);
    }

    void Advance(float deltaTime)
    {
        // Do not begin rising until the countdown and camera zoom finish.
        // FixedUpdate stops with scaled time, so pausing freezes both rise and chase.
        if (!scrollingCamera.HasStarted || HasReachedGoal || deltaTime <= 0f) return;

        SetVisible(true);
        damageTrigger.enabled = true;
        float duration = Mathf.Max(0f, riseDuration);
        if (riseElapsed < duration)
        {
            float riseStep = Mathf.Min(deltaTime, duration - riseElapsed);
            riseElapsed += riseStep;
            deltaTime -= riseStep;
            float progress = Mathf.SmoothStep(0f, 1f, riseElapsed / duration);
            body.MovePosition(surfaceStart - Vector3.up * Mathf.Max(0f, submergedDepth) * (1f - progress));
            if (deltaTime <= 0f) return;
        }

        // Read the same speed as the camera; keep moving after that camera stops.
        float routeLength = Vector3.Distance(surfaceStart, surfaceGoal);
        distanceTravelled = Mathf.Min(routeLength, distanceTravelled + scrollingCamera.ScrollSpeed * deltaTime);
        float routeProgress = routeLength > 0f ? distanceTravelled / routeLength : 1f;
        body.MovePosition(Vector3.Lerp(surfaceStart, surfaceGoal, routeProgress));
        HasReachedGoal = distanceTravelled >= routeLength;
    }

    void SetVisible(bool visible)
    {
        if (waveRenderers == null) return;
        foreach (Renderer waveRenderer in waveRenderers)
        {
            if (waveRenderer != null) waveRenderer.enabled = visible;
        }
    }

    void OnTriggerEnter(Collider other)
    {
        DrownPlayer(other);
    }

    void OnTriggerStay(Collider other)
    {
        DrownPlayer(other);
    }

    void DrownPlayer(Collider other)
    {
        PlayerMovement player = other.GetComponentInParent<PlayerMovement>();
        if (player != null) player.Drown();
    }

    void OnDisable()
    {
        if (damageTrigger != null) damageTrigger.enabled = false;
        SetVisible(false);
        // Re-enabling starts from the same authored surface position.
        if (body != null && scrollingCamera != null && goal != null) body.position = surfaceStart;
    }

    void OnDrawGizmosSelected()
    {
        if (goal == null) return;
        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(transform.position, goal.position);
        Gizmos.DrawWireSphere(goal.position, 0.75f);
    }
}
