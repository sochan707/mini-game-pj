using UnityEngine;
using TMPro;

public class FallingTileGame : MonoBehaviour
{
    [SerializeField] PlatformManager platforms;
    [SerializeField] PlayerMovement[] blobs;
    [SerializeField] float spawnHeight = 1f;
    [SerializeField] TMP_Text countdownText;
    [SerializeField] TMP_Text timerText;
    [SerializeField] float matchTime = 120f;
    [SerializeField] float countdownTime = 3f;
    [SerializeField] CameraFollow cameraFollow;
    [SerializeField] GameObject pausePanel;
    [SerializeField] float overviewHeight = 38f;
    [SerializeField] float overviewBack = 8f;   // a bit behind the middle, so the view is not flat
    [SerializeField] float overviewSpeed = 20f; // how fast the camera flies up
    [SerializeField] GameObject fastForwardButton;
    [SerializeField] TMP_Text fastForwardText;
    [SerializeField] GameObject cameraButtons;

    float timeLeft;
    bool started;
    bool matchOver;
    bool fastForward;

    float matchTimeLeft;
    PlayerKeyboardInput playerInput;
    void Awake()
    {
        PlaceOnCorners();
    }

    void Start()
    {
        Time.timeScale = 0f;
        timeLeft = countdownTime;
        playerInput = blobs[0].GetComponent<PlayerKeyboardInput>();
        playerInput.enabled = false;
        matchTimeLeft = matchTime;
        fastForwardButton.SetActive(false);
        ShowTime();
    }

    void Update()
    {
        // Check after the minigame finished fully & pause
        if (pausePanel.activeSelf)
        {
            return;
        }
        
        if (matchOver)
        {
            fastForwardButton.SetActive(false);
            Time.timeScale = 0f;
            return;
        }

        timeLeft = timeLeft - Mathf.Min(Time.unscaledDeltaTime, 0.1f);

        if (timeLeft > 0f)
        {
            Time.timeScale = 0f;
            countdownText.text = Mathf.Ceil(timeLeft).ToString();
        }
        else if (!started)
        {
            started = true;
            Time.timeScale = 1f;
            playerInput.enabled = true;
            countdownText.text = "GO!";
        }
        else if (timeLeft < -1f)
        {
            countdownText.text = "";
        }

        // set the speed every frame, because PauseMenu.ResumeGame puts it back to 1
        if (started)
        {
            if (fastForward)
            {
                Time.timeScale = 2f;
            }
            else
            {
                Time.timeScale = 1f;
            }
        }

        if (started)
        {
            CheckLastStanding();
        }

        if (started && !matchOver)
        {
            UpdateSpectate();

            matchTimeLeft = matchTimeLeft - Time.deltaTime;
            if (matchTimeLeft <= 0f)
            {
                matchTimeLeft = 0f;
                TimeUp();
            }
            ShowTime();
        }
    }

    void OnDestroy()
    {
        Time.timeScale = 1f;
    }

    void CheckLastStanding()
    {
        int standing = 0;
        PlayerMovement lastOne = null;

        for (int i = 0; i < blobs.Length; i++)
        {
            if (!blobs[i].IsDead())
            {
                standing += 1;
                lastOne = blobs[i];
            }
        }

        if (standing <= 1)
        {
            EndMatch(lastOne);
        }
    }

    void EndMatch(PlayerMovement winner)
    {
        matchOver = true;

        if (winner == null)
        {
            countdownText.text = "Nobody wins!";
        }
        else if (blobs[0] == winner)
        {
            countdownText.text = "You win!";
        }
        else
        {
            countdownText.text = winner.name + " wins!";
        }

        Time.timeScale = 0f;
    }

    void TimeUp()
    {
        matchOver = true;
        countdownText.text = "Time's up! Draw!";
        Time.timeScale = 0f;
    }

    void ShowTime()
    {
        int seconds = Mathf.CeilToInt(matchTimeLeft);
        int minutes = seconds / 60;
        seconds %= 60;
        timerText.text = minutes + ":" + seconds.ToString("00");
    }

    // when the player is out, fly the camera above the arena and look down at the bots
    void UpdateSpectate()
    {
        if (!blobs[0].IsOut())
        {
            return;
        }

        // CameraFollow would pull the camera back to the sunk player
        if (cameraFollow.enabled)
        {
            cameraFollow.enabled = false;
            cameraButtons.SetActive(false);
            fastForwardButton.SetActive(true);
        }

        float far = (platforms.size - 1) * platforms.spacing;
        Vector3 center = new Vector3(far / 2f, 0f, far / 2f);
        Vector3 overview = center + new Vector3(0f, overviewHeight, -overviewBack);

        Transform cam = cameraFollow.transform;
        // unscaled, so fast forward does not make the camera faster
        cam.position = Vector3.MoveTowards(cam.position, overview, overviewSpeed * Time.unscaledDeltaTime);
        cam.LookAt(center);
    }

    // called by FastForwardButton's On Click
    public void ToggleFastForward()
    {
        fastForward = !fastForward;
        if (fastForward)
        {
            fastForwardText.text = "2x";
        }
        else
        {
            fastForwardText.text = "1x";
        }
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