using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

// Tracks Crown Rush hold times from each Blob's CrownHolder, runs the round timer, and opens Results
public class CrownRushRoundManager : MonoBehaviour
{
    public static CrownRushRoundManager instance;

    // Drag the 4 Blobs' CrownHolder components: [0] = Player (You), [1] = Bot 1, [2] = Bot 2, [3] = Bot 3
    [SerializeField] private CrownHolder[] holders = new CrownHolder[4];

    // GDD round length (180 seconds = 3 minutes)
    [SerializeField] private float roundDurationSeconds = 180f;

    // Optional UI timer text on Canvas; if left empty, the round still runs and finishes cleanly
    [SerializeField] private TMP_Text timerText;

    [SerializeField] private float resultsDelaySeconds = 1.5f;
    [SerializeField] private int defaultTestRounds = 1;

    private float[] holdTimes = new float[4];
    private float timeRemaining;
    private bool roundEnded = false;
    private float loadResultsCountdown = -1f;

    private void Awake()
    {
        instance = this;
    }

    private void OnDestroy()
    {
        if (instance == this)
        {
            instance = null;
        }
    }

    private void Start()
    {
        string currentScene = SceneManager.GetActiveScene().name;

        // Auto-create ScoreManager if testing Crownrush directly without starting from MainMenu/Lobby
        if (ScoreManager.instance == null)
        {
            GameObject managerObj = new GameObject("ScoreManager");
            ScoreManager sm = managerObj.AddComponent<ScoreManager>();
            sm.ResetMatch();

            for (int i = 0; i < defaultTestRounds; i++)
            {
                sm.roundQueue.Add(currentScene);
            }
            sm.currentRoundIndex = 0;
        }

        ScoreManager.instance.BeginRound(currentScene);
        timeRemaining = roundDurationSeconds;
        UpdateTimerDisplay();
    }

    private void Update()
    {
        if (roundEnded)
        {
            if (loadResultsCountdown > 0f)
            {
                loadResultsCountdown -= Mathf.Min(Time.unscaledDeltaTime, 0.1f);
                if (loadResultsCountdown <= 0f && ScoreManager.instance != null)
                {
                    ScoreManager.instance.LoadResultsScene();
                }
            }
            return;
        }

        // Sync live hold times from CrownHolder components if assigned
        SyncHoldTimesFromHolders();

        // Count down the round timer
        if (roundDurationSeconds > 0f)
        {
            timeRemaining = Mathf.Max(0f, timeRemaining - Time.deltaTime);
            UpdateTimerDisplay();

            if (timeRemaining <= 0f)
            {
                FinishRound();
            }
        }
    }

    // Can also be called manually if a Blob doesn't use CrownHolder
    public void AddHoldTime(int blobId, float deltaSeconds)
    {
        if (roundEnded || blobId < 0 || blobId >= holdTimes.Length)
            return;

        holdTimes[blobId] += deltaSeconds;
    }

    public float GetHoldTime(int blobId)
    {
        if (blobId < 0 || blobId >= holdTimes.Length)
            return 0f;

        if (holders != null && blobId < holders.Length && holders[blobId] != null)
            return holders[blobId].HoldingTime;

        return holdTimes[blobId];
    }

    public void FinishRound()
    {
        if (roundEnded)
            return;

        roundEnded = true;
        SyncHoldTimesFromHolders();

        if (ScoreManager.instance != null)
        {
            ScoreManager.instance.RecordCrownRushTimes(holdTimes);
        }

        Time.timeScale = 0f;
        loadResultsCountdown = resultsDelaySeconds;
    }

    private void SyncHoldTimesFromHolders()
    {
        if (holders == null)
            return;

        for (int i = 0; i < holders.Length && i < holdTimes.Length; i++)
        {
            if (holders[i] != null)
            {
                holdTimes[i] = holders[i].HoldingTime;
            }
        }
    }

    private void UpdateTimerDisplay()
    {
        if (timerText == null)
            return;

        int seconds = Mathf.CeilToInt(timeRemaining);
        int minutes = seconds / 60;
        seconds = seconds % 60;
        timerText.text = minutes + ":" + seconds.ToString("00");
    }
}
