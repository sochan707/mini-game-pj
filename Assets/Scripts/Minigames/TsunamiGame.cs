using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

// Decides who wins Tsunami. TsunamiCameraController already runs the countdown.
public class TsunamiGame : MonoBehaviour
{
    [SerializeField] PlayerMovement[] blobs;      // 0 is the player
    [SerializeField] TsunamiCameraController scrollingCamera;
    [SerializeField] Transform wave;
    [SerializeField] Transform finishLine;
    [SerializeField] TMP_Text messageText;
    [SerializeField] GameObject pausePanel;
    [SerializeField] float resultTime = 2f;
    [SerializeField] float behindWave = 8f;       // this far behind the wave = out
    [SerializeField] GameObject fastForwardButton;
    [SerializeField] TMP_Text fastForwardText;
    [SerializeField] float drownedTextTime = 2f;  // then it hides, so it does not cover the race

    PlayerKeyboardInput playerInput;
    bool matchOver;
    bool playerWon;
    float resultLeft;
    bool spectating;
    bool fastForward;
    float drownedTextLeft;

    void Start()
    {
        playerInput = blobs[0].GetComponent<PlayerKeyboardInput>();
        fastForwardButton.SetActive(false);
    }

    void Update()
    {
        if (matchOver)
        {
            // set every frame, so a drowning player cannot load EndGame first
            Time.timeScale = 0f;
            resultLeft = resultLeft - Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            if (resultLeft <= 0f)
            {
                EndGameController.PlayerWon = playerWon;
                SceneManager.LoadScene("EndGame");
            }
            return;
        }

        if (!scrollingCamera.HasStarted)
        {
            return;
        }

        // without this, E could push while the game is paused
        playerInput.enabled = !pausePanel.activeSelf;
        if (pausePanel.activeSelf)
        {
            return;
        }

        if (blobs[0].IsDead())
        {
            Spectate();
        }

        DrownBehindWave();
        CheckFinish();
    }

    void OnDestroy()
    {
        Time.timeScale = 1f;
    }

    // the wave only hits what it touches, so a blob left behind it would be safe forever
    void DrownBehindWave()
    {
        for (int i = 0; i < blobs.Length; i++)
        {
            if (blobs[i].transform.position.z < wave.position.z - behindWave)
            {
                blobs[i].Drown();
            }
        }
    }

    // the player is out: the camera keeps scrolling and they watch the bots
    void Spectate()
    {
        if (!spectating)
        {
            spectating = true;
            fastForwardButton.SetActive(true);
            drownedTextLeft = drownedTextTime;
            ShowMessage("You drowned!");
        }
        else if (drownedTextLeft > 0f)
        {
            drownedTextLeft = drownedTextLeft - Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            if (drownedTextLeft <= 0f)
            {
                messageText.gameObject.SetActive(false);
            }
        }

        // set the speed every frame, because PauseMenu.ResumeGame puts it back to 1
        if (fastForward)
        {
            Time.timeScale = 2f;
        }
        else
        {
            Time.timeScale = 1f;
        }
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

    // first over the line wins. Two in one frame: the one further past it
    void CheckFinish()
    {
        int winner = -1;
        bool anyoneLeft = false;
        for (int i = 0; i < blobs.Length; i++)
        {
            if (!blobs[i].IsDead())
            {
                anyoneLeft = true;
            }

            float z = blobs[i].transform.position.z;
            if (!blobs[i].IsDead() && z >= finishLine.position.z)
            {
                if (winner == -1 || z > blobs[winner].transform.position.z)
                {
                    winner = i;
                }
            }
        }

        if (winner != -1 || !anyoneLeft)
        {
            EndMatch(winner);
        }
    }

    void EndMatch(int winner)
    {
        matchOver = true;
        playerWon = winner == 0;
        resultLeft = resultTime;
        playerInput.enabled = false;
        fastForwardButton.SetActive(false);

        if (winner == -1)
        {
            ShowMessage("Nobody wins!");
        }
        else if (playerWon)
        {
            ShowMessage("You win!");
        }
        else
        {
            ShowMessage(blobs[winner].name + " wins!");
        }
    }

    void ShowMessage(string message)
    {
        // the camera script switches this object off after the countdown
        messageText.gameObject.SetActive(true);
        messageText.text = message;
    }
}
