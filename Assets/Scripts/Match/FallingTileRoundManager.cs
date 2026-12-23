using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Tracks elimination order in FallingTile without modifying FallingTileGame.cs
public class FallingTileRoundManager : MonoBehaviour
{
    public static FallingTileRoundManager instance;

    // Drag the 4 Blobs in order: [0] = Player (You), [1] = Bot 1, [2] = Bot 2, [3] = Bot 3
    [SerializeField] private PlayerMovement[] blobs = new PlayerMovement[4];

    // Delay (real seconds) after the last survivor wins before opening Results
    [SerializeField] private float resultsDelaySeconds = 1.5f;

    // Matches FallingTileGame's 120s match timer so a timeout draw also opens Results
    [SerializeField] private float matchTimeLimit = 120f;

    // If you press Play directly in FallingTile (without Lobby), auto-run this many rounds to test totalScore!
    [SerializeField] private int defaultTestRounds = 2;

    private List<int> aliveBlobIds = new List<int> { 0, 1, 2, 3 };
    private bool roundEnded = false;
    private float loadResultsCountdown = -1f;
    private float elapsedMatchTime = 0f;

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

        // Auto-create ScoreManager if testing FallingTile directly without starting from MainMenu/Lobby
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
        Debug.Log("[FallingTileRoundManager] Started in " + currentScene + ". First blob assigned: " + (blobs != null && blobs.Length > 0 && blobs[0] != null));
    }

    private void Update()
    {
        // Wait for the brief win banner, then open Results (unscaled because FallingTileGame sets Time.timeScale = 0)
        if (roundEnded)
        {
            if (loadResultsCountdown > 0f)
            {
                loadResultsCountdown -= Time.unscaledDeltaTime;
                if (loadResultsCountdown <= 0f && ScoreManager.instance != null)
                {
                    ScoreManager.instance.LoadResultsScene();
                }
            }
            return;
        }

        // Automatically detect whenever any Blob dies (IsDead() becomes true)
        if (blobs != null)
        {
            for (int i = 0; i < blobs.Length; i++)
            {
                if (blobs[i] != null && blobs[i].IsDead() && aliveBlobIds.Contains(i))
                {
                    OnBlobEliminated(i);
                }
            }
        }

        // Handle 120s match timeout draw (Time.deltaTime is 0 during countdown/pause)
        if (!roundEnded && matchTimeLimit > 0f)
        {
            elapsedMatchTime += Time.deltaTime;
            if (elapsedMatchTime >= matchTimeLimit)
            {
                FinishByTimeUp();
            }
        }
    }

    private void FinishByTimeUp()
    {
        if (roundEnded)
            return;

        roundEnded = true;
        if (ScoreManager.instance != null)
        {
            for (int i = 0; i < aliveBlobIds.Count; i++)
            {
                ScoreManager.instance.RecordRoundRank(aliveBlobIds[i], 1);
            }
        }
        loadResultsCountdown = resultsDelaySeconds;
    }

    // Can also be called directly by any other script when a Blob is eliminated
    public void OnBlobEliminated(int blobId)
    {
        if (roundEnded || !aliveBlobIds.Contains(blobId))
            return;

        int rank = aliveBlobIds.Count; // 1st out = Top 4 (25), 2nd = Top 3 (50), 3rd = Top 2 (75)
        aliveBlobIds.Remove(blobId);

        if (ScoreManager.instance != null)
        {
            ScoreManager.instance.RecordRoundRank(blobId, rank);
        }
        Debug.Log("[FallingTileRoundManager] Blob " + blobId + " eliminated -> Top " + rank);

        // Only 1 survivor left -> Top 1 (100), or 0 left on simultaneous death
        if (aliveBlobIds.Count <= 1)
        {
            roundEnded = true;

            if (aliveBlobIds.Count == 1 && ScoreManager.instance != null)
            {
                int winnerId = aliveBlobIds[0];
                ScoreManager.instance.RecordRoundRank(winnerId, 1);
                Debug.Log("[FallingTileRoundManager] Blob " + winnerId + " is Last Standing -> Top 1! Opening Results in " + resultsDelaySeconds + "s...");
            }

            loadResultsCountdown = resultsDelaySeconds;
        }
    }
}
