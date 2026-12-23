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

    PlayerKeyboardInput playerInput;
    bool matchOver;
    bool playerWon;
    float resultLeft;

    void Start()
    {
        playerInput = blobs[0].GetComponent<PlayerKeyboardInput>();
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

        if (blobs[0].IsDead())
        {
            ShowMessage("You drowned!");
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

    // first over the line wins. Two in one frame: the one further past it
    void CheckFinish()
    {
        int winner = -1;
        for (int i = 0; i < blobs.Length; i++)
        {
            float z = blobs[i].transform.position.z;
            if (!blobs[i].IsDead() && z >= finishLine.position.z)
            {
                if (winner == -1 || z > blobs[winner].transform.position.z)
                {
                    winner = i;
                }
            }
        }

        if (winner != -1)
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

        if (playerWon)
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
