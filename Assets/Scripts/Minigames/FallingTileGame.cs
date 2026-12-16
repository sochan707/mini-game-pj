using UnityEngine;
using TMPro;

public class FallingTileGame : MonoBehaviour
{
    [SerializeField] PlatformManager platforms;
    [SerializeField] PlayerMovement[] blobs;
    [SerializeField] float spawnHeight = 1f;
    [SerializeField] TMP_Text countdownText;
    [SerializeField] float countdownTime = 3f;

    float timeLeft;
    bool started;

    void Awake()
    {
        PlaceOnCorners();

    }

    void Start()
    {
        Time.timeScale = 0f;
        timeLeft = countdownTime;
    }

    void Update()
    {
        timeLeft = timeLeft - Mathf.Min(Time.unscaledDeltaTime, 0.1f);

        if (timeLeft > 0f)
        {
            countdownText.text = Mathf.Ceil(timeLeft).ToString();
        }
        else if (!started)
        {
            started = true;
            Time.timeScale = 1f;
            countdownText.text = "GO!";
        }
        else if (timeLeft < -1f)
        {
            countdownText.text = "";
        }
    }

    void OnDestroy()
    {
        Time.timeScale = 1f;
    }

    void PlaceOnCorners()
    {
        float far = (platforms.size - 1) * platforms.spacing;

        Vector3[] corners = new Vector3[4];
        corners[0] = new Vector3(0f, spawnHeight, 0f);
        corners[1] = new Vector3(far, spawnHeight, far);
        corners[2] = new Vector3(far, spawnHeight, 0f);
        corners[3] = new Vector3(0f, spawnHeight, far);

        Vector3 center = new Vector3(far / 2f, spawnHeight, far / 2f);

        for (int i = 0; i < blobs.Length && i < corners.Length; i++)
        {
            Quaternion facing = Quaternion.LookRotation(center - corners[i]);

            // Move the player and the bots to their position (corners)
            Rigidbody body = blobs[i].GetComponent<Rigidbody>();
            body.position = corners[i];
            body.rotation = facing;

            blobs[i].transform.position = corners[i];
            blobs[i].transform.rotation = facing;
        }
    }
}