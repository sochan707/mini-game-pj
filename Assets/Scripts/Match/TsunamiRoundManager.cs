using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Tracks eliminations and finish-line rankings in Tsunami without modifying TsunamiGame.cs
public class TsunamiRoundManager : MonoBehaviour
{
    public static TsunamiRoundManager instance;

    // Drag the 4 Blobs in order: [0] = Player (You), [1] = Bot 1, [2] = Bot 2, [3] = Bot 3
    [SerializeField] private PlayerMovement[] blobs = new PlayerMovement[4];
    [SerializeField] private Transform finishLine;

    // Must be slightly shorter than TsunamiGame.resultTime (2s) so Results opens instead of old EndGame
    [SerializeField] private float resultsDelaySeconds = 1.5f;
    [SerializeField] private int defaultTestRounds = 1;

    private List<int> aliveBlobIds = new List<int> { 0, 1, 2, 3 };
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

        // Auto-create ScoreManager if testing Tsunami directly without starting from MainMenu/Lobby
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
    }

    private void Update()
    {
        // Wait briefly for the win banner, then open Results (unscaled because TsunamiGame sets Time.timeScale = 0)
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

        if (blobs == null || blobs.Length == 0)
            return;

        // 1. Detect any Blob that drowned or was eliminated behind the wave
        for (int i = 0; i < blobs.Length; i++)
        {
            if (blobs[i] != null && blobs[i].IsDead() && aliveBlobIds.Contains(i))
            {
                OnBlobEliminated(i);
            }
        }

        // If every Blob drowned, end the round and go to Results
        if (aliveBlobIds.Count == 0)
        {
            roundEnded = true;
            loadResultsCountdown = resultsDelaySeconds;
            return;
        }

        // 2. Check if any still-alive Blob crossed the finish line (matching TsunamiGame.CheckFinish)
        if (finishLine != null)
        {
            int winnerId = -1;
            float bestZ = float.MinValue;

            for (int i = 0; i < aliveBlobIds.Count; i++)
            {
                int id = aliveBlobIds[i];
                if (id < blobs.Length && blobs[id] != null)
                {
                    float z = blobs[id].transform.position.z;
                    if (z >= finishLine.position.z && z > bestZ)
                    {
                        bestZ = z;
                        winnerId = id;
                    }
                }
            }

            if (winnerId != -1)
            {
                OnBlobReachedShip(winnerId);
            }
        }
    }

    // Records a Blob eliminated by wave/water from bottom up (1st out = Top 4, 2nd = Top 3, etc.)
    public void OnBlobEliminated(int blobId)
    {
        if (roundEnded || !aliveBlobIds.Contains(blobId))
            return;

        int rank = aliveBlobIds.Count;
        aliveBlobIds.Remove(blobId);

        if (ScoreManager.instance != null)
        {
            ScoreManager.instance.RecordRoundRank(blobId, rank);
        }
    }

    // Called when the first Blob crosses the finish line / reaches the ship
    public void OnBlobReachedShip(int winnerId)
    {
        if (roundEnded || !aliveBlobIds.Contains(winnerId))
            return;

        roundEnded = true;
        aliveBlobIds.Remove(winnerId);

        if (ScoreManager.instance != null)
        {
            ScoreManager.instance.RecordRoundRank(winnerId, 1);
        }

        // Rank remaining still-alive Blobs by who is furthest ahead (closest to the finish line)
        aliveBlobIds.Sort(CompareByProgressZ);

        for (int i = 0; i < aliveBlobIds.Count; i++)
        {
            int rank = i + 2; // Top 2, Top 3, Top 4
            if (ScoreManager.instance != null)
            {
                ScoreManager.instance.RecordRoundRank(aliveBlobIds[i], rank);
            }
        }

        loadResultsCountdown = resultsDelaySeconds;
    }

    private int CompareByProgressZ(int idA, int idB)
    {
        float zA = GetProgressZ(idA);
        float zB = GetProgressZ(idB);
        return zB.CompareTo(zA); // Larger Z = closer to / past finishLine = better rank
    }

    private float GetProgressZ(int blobId)
    {
        if (blobs == null || blobId < 0 || blobId >= blobs.Length || blobs[blobId] == null)
            return float.MinValue;

        return blobs[blobId].transform.position.z;
    }
}
