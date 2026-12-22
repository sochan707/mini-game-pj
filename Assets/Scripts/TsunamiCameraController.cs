using TMPro;
using UnityEngine;

// A fixed camera route for Tsunami. The player never determines camera progress.
[DefaultExecutionOrder(-100)]
[RequireComponent(typeof(Camera))]
public class TsunamiCameraController : MonoBehaviour
{
    [Header("Camera poses (world position and rotation)")]
    [SerializeField] Transform openingPose;
    [SerializeField] Transform startPose;
    [SerializeField] Transform goalPose;

    [Header("Opening")]
    [SerializeField] TMP_Text countdownText;
    [SerializeField, Min(0f)] float zoomDuration = 0.65f;

    [Header("Automatic scrolling")]
    [Tooltip("World units per second. Independent of player movement. Zero holds the camera still.")]
    [SerializeField, Min(0f)] float scrollSpeed = 3f;

    [Header("Controls locked during countdown and zoom")]
    [SerializeField] PlayerKeyboardInput[] playerInputs;

    const float CountdownDuration = 3f;
    float introElapsed;
    float distanceTravelled;
    bool controlsLocked;
    bool[] inputWasEnabled;

    public float ScrollSpeed => Mathf.Max(0f, scrollSpeed);
    public bool HasStarted { get; private set; }
    public bool HasReachedGoal { get; private set; }

    void OnEnable()
    {
        if (openingPose == null || startPose == null || goalPose == null || countdownText == null)
        {
            Debug.LogError("Tsunami camera needs Opening, Start, Goal poses and countdown text.", this);
            enabled = false;
            return;
        }

        introElapsed = 0f;
        distanceTravelled = 0f;
        HasStarted = false;
        HasReachedGoal = false;
        LockControls();
        SetPose(openingPose);
        countdownText.gameObject.SetActive(true);
        countdownText.text = "3";
    }

    void LateUpdate()
    {
        // Scaled time also stops the countdown, zoom and scrolling when the game is paused.
        Advance(Time.deltaTime);
    }

    void Advance(float deltaTime)
    {
        if (!HasStarted)
        {
            introElapsed += deltaTime;
            if (introElapsed < CountdownDuration)
            {
                countdownText.text = Mathf.CeilToInt(CountdownDuration - introElapsed).ToString();
                return;
            }

            countdownText.gameObject.SetActive(false);
            float zoomElapsed = introElapsed - CountdownDuration;
            if (zoomElapsed < Mathf.Max(0f, zoomDuration))
            {
                float t = Mathf.SmoothStep(0f, 1f, zoomElapsed / zoomDuration);
                BlendPoses(openingPose, startPose, t);
                return;
            }

            SetPose(startPose);
            HasStarted = true;
            RestoreControls();
            // Only the part of this frame after the intro counts towards scrolling.
            deltaTime = Mathf.Max(0f, zoomElapsed - Mathf.Max(0f, zoomDuration));
        }

        if (HasReachedGoal) return;

        float routeLength = Vector3.Distance(startPose.position, goalPose.position);
        distanceTravelled = Mathf.Min(routeLength, distanceTravelled + ScrollSpeed * deltaTime);
        float progress = routeLength > 0f ? distanceTravelled / routeLength : 1f;
        BlendPoses(startPose, goalPose, progress);
        HasReachedGoal = distanceTravelled >= routeLength;
    }

    void SetPose(Transform pose)
    {
        transform.SetPositionAndRotation(pose.position, pose.rotation);
    }

    void BlendPoses(Transform from, Transform to, float progress)
    {
        transform.SetPositionAndRotation(
            Vector3.Lerp(from.position, to.position, progress),
            Quaternion.Slerp(from.rotation, to.rotation, progress));
    }

    void LockControls()
    {
        if (playerInputs == null) return;

        inputWasEnabled = new bool[playerInputs.Length];
        controlsLocked = true;
        for (int i = 0; i < playerInputs.Length; i++)
        {
            if (playerInputs[i] == null) continue;
            inputWasEnabled[i] = playerInputs[i].enabled;
            playerInputs[i].enabled = false;
        }
    }

    void RestoreControls()
    {
        if (!controlsLocked) return;

        for (int i = 0; i < inputWasEnabled.Length; i++)
        {
            if (playerInputs[i] != null) playerInputs[i].enabled = inputWasEnabled[i];
        }
        controlsLocked = false;
    }

    void OnDisable()
    {
        RestoreControls();
        if (countdownText != null) countdownText.gameObject.SetActive(false);
    }

    void OnDrawGizmosSelected()
    {
        if (openingPose == null || startPose == null || goalPose == null) return;

        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(openingPose.position, 1f);
        Gizmos.DrawLine(openingPose.position, startPose.position);
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(startPose.position, 0.7f);
        Gizmos.DrawLine(startPose.position, goalPose.position);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(goalPose.position, 0.7f);
    }
}
