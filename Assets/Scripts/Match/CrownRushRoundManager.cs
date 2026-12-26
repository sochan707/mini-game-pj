using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Tracks Crown Rush hold times from each Blob's CrownHolder, runs the round timer, and opens Results
public class CrownRushRoundManager : MonoBehaviour
{
    public static CrownRushRoundManager instance;

    // Drag the 4 Blobs' CrownHolder components: [0] = Player (You), [1] = Bot 1, [2] = Bot 2, [3] = Bot 3
    [SerializeField] private CrownHolder[] holders = new CrownHolder[4];

    // GDD round length (120 seconds = 2 minutes)
    [SerializeField] private float roundDurationSeconds = 120f;

    // Optional UI timer text on Canvas; if left empty, one is made at the top of the screen
    [SerializeField] private TMP_Text timerText;
    [SerializeField] private TMP_Text countdownText;
    [SerializeField] private GameObject pausePanel;

    private float countdownRemaining;
    private float goRemaining;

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
        if (timerText == null)
        {
            timerText = MakeTimerText();
        }
        UpdateTimerDisplay();
        
        if (countdownText != null)
        {
            countdownRemaining = 3f;
            countdownText.text = "3";
            countdownText.gameObject.SetActive(true);
            Time.timeScale = 0f;
        }
    }

    private void Update()
    {
        if (countdownRemaining > 0f)
        {
            Time.timeScale = 0f;

            if (pausePanel != null && pausePanel.activeSelf)
                return;

            countdownRemaining -= Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            
            if (countdownRemaining > 0f)
            {
                countdownText.text = Mathf.CeilToInt(countdownRemaining).ToString();
                return;
            }

            countdownText.text = "GO!";
            goRemaining = 1f;
            Time.timeScale = 1f;
            return;
        }

        if (goRemaining > 0f)
        {
            goRemaining -= Time.deltaTime;

            if (goRemaining <= 0f)
                countdownText.gameObject.SetActive(false);
        }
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

    // Crownrush.unity has no canvas, so the round time gets its own
    private TMP_Text MakeTimerText()
    {
        GameObject canvasObject = new GameObject("Round Timer UI", typeof(Canvas), typeof(CanvasScaler));
        canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);

        TextMeshProUGUI text = new GameObject("Round Time", typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        text.transform.SetParent(canvasObject.transform, false);
        text.fontSize = 64f;
        text.fontStyle = FontStyles.Bold;
        text.alignment = TextAlignmentOptions.Center;

        RectTransform box = text.rectTransform;
        box.anchorMin = new Vector2(0.5f, 1f);
        box.anchorMax = new Vector2(0.5f, 1f);
        box.anchoredPosition = new Vector2(0f, -55f);
        box.sizeDelta = new Vector2(300f, 80f);
        return text;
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
