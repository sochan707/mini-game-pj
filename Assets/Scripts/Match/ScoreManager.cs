using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

[Serializable]
public class BlobScoreData
{
    public int blobId;          // 0 = You, 1 = Bot 1, 2 = Bot 2, 3 = Bot 3
    public string blobName;
    public bool isHuman;

    public int totalScore;      // Sum of all rounds played so far
    public int lastRoundRank;   // 1, 2, 3, or 4 in the round that just ended
    public int lastRoundPoints; // 100, 75, 50, or 25 earned in the round that just ended
    public float lastCrownTime; // Crown Rush hold time (seconds) in the last round
}

public class ScoreManager : MonoBehaviour
{
    public static ScoreManager instance;

    // Static because Play Again destroys the ScoreManager object, but a static value stays
    public static bool hardBots = false;

    [SerializeField] private int[] rankPoints = { 100, 75, 50, 25 };
    [SerializeField] private string resultsSceneName = "Results";

    public List<BlobScoreData> blobs = new List<BlobScoreData>();
    public List<string> roundQueue = new List<string>();
    public int currentRoundIndex = 0;
    public string lastPlayedScene = "";
    public bool isTieBreakerRound = false;

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);

        if (blobs.Count == 0)
        {
            ResetMatch();
        }
    }

    private void OnDestroy()
    {
        if (instance == this)
        {
            instance = null;
        }
    }

    public void ResetMatch()
    {
        blobs = new List<BlobScoreData>();
        blobs.Add(new BlobScoreData { blobId = 0, blobName = "You", isHuman = true });
        blobs.Add(new BlobScoreData { blobId = 1, blobName = "Bot 1", isHuman = false });
        blobs.Add(new BlobScoreData { blobId = 2, blobName = "Bot 2", isHuman = false });
        blobs.Add(new BlobScoreData { blobId = 3, blobName = "Bot 3", isHuman = false });

        roundQueue = new List<string>();
        currentRoundIndex = 0;
        lastPlayedScene = "";
        isTieBreakerRound = false;
    }

    // Called by Lobby when the player finishes selecting minigames and round counts
    public void StartMatch(List<string> selectedScenes)
    {
        ResetMatch();

        if (selectedScenes == null || selectedScenes.Count == 0)
            return;

        roundQueue = new List<string>(selectedScenes);
        currentRoundIndex = 0;
        Time.timeScale = 1f;
        SceneManager.LoadScene(roundQueue[currentRoundIndex]);
    }

    // Replays the exact same match from Round 1 with all scores reset to 0
    public bool RestartSameMatch()
    {
        if (roundQueue == null || roundQueue.Count == 0)
            return false;

        List<string> savedRounds = new List<string>(roundQueue);
        StartMatch(savedRounds);
        return true;
    }

    // Called at the start of each minigame scene to prepare for a new round
    public void BeginRound(string sceneName)
    {
        lastPlayedScene = sceneName;

        for (int i = 0; i < blobs.Count; i++)
        {
            blobs[i].lastRoundRank = 0;
            blobs[i].lastRoundPoints = 0;
            blobs[i].lastCrownTime = 0f;
        }
    }

    // Records a Blob's placement (1-4) for the current round and adds 100/75/50/25 to totalScore
    public void RecordRoundRank(int blobId, int rank)
    {
        BlobScoreData blob = FindBlob(blobId);
        if (blob == null)
            return;

        int clampedRank = Mathf.Clamp(rank, 1, 4);
        int earnedPoints = rankPoints[clampedRank - 1];

        blob.lastRoundRank = clampedRank;
        blob.lastRoundPoints = earnedPoints;
        blob.totalScore += earnedPoints;
    }

    // Used by Crown Rush: sorts longest hold times -> converts to 100/75/50/25
    public void RecordCrownRushTimes(float[] holdTimes)
    {
        for (int i = 0; i < blobs.Count; i++)
        {
            int id = blobs[i].blobId;
            if (id >= 0 && id < holdTimes.Length)
            {
                blobs[i].lastCrownTime = holdTimes[id];
            }
        }

        List<BlobScoreData> sorted = new List<BlobScoreData>(blobs);
        sorted.Sort(CompareByCrownTime);

        int rank = 1;
        for (int i = 0; i < sorted.Count; i++)
        {
            if (i > 0 && sorted[i].lastCrownTime < sorted[i - 1].lastCrownTime)
            {
                rank = i + 1;
            }
            RecordRoundRank(sorted[i].blobId, rank);
        }
    }

    public void LoadResultsScene()
    {
        if (!string.IsNullOrEmpty(resultsSceneName))
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(resultsSceneName);
        }
    }

    public bool HasMoreRounds()
    {
        return currentRoundIndex + 1 < roundQueue.Count;
    }

    public bool HasTieForFirst()
    {
        List<BlobScoreData> standings = GetStandings();
        if (standings.Count < 2)
            return false;

        return standings[0].totalScore == standings[1].totalScore;
    }

    public bool IsTieBreakerNeeded()
    {
        return !HasMoreRounds() && HasTieForFirst();
    }

    public bool IsMatchFinished()
    {
        return !HasMoreRounds() && !HasTieForFirst();
    }

    // Called by the "Next" button on the Minigame Result screen
    public void LoadNextStep()
    {
        if (HasMoreRounds())
        {
            isTieBreakerRound = false;
            currentRoundIndex++;
            Time.timeScale = 1f;
            SceneManager.LoadScene(roundQueue[currentRoundIndex]);
            return;
        }

        // GDD Tie-Breaker Rule: if two blobs tie for first, play the last minigame once more
        if (HasTieForFirst() && !string.IsNullOrEmpty(lastPlayedScene))
        {
            isTieBreakerRound = true;
            Time.timeScale = 1f;
            SceneManager.LoadScene(lastPlayedScene);
        }
    }

    public List<BlobScoreData> GetStandings()
    {
        List<BlobScoreData> sorted = new List<BlobScoreData>(blobs);
        sorted.Sort(CompareByTotalScore);
        return sorted;
    }

    public List<BlobScoreData> GetLastRoundStandings()
    {
        List<BlobScoreData> sorted = new List<BlobScoreData>(blobs);
        sorted.Sort(CompareByLastRoundRank);
        return sorted;
    }

    public int GetHumanRank()
    {
        List<BlobScoreData> standings = GetStandings();
        for (int i = 0; i < standings.Count; i++)
        {
            if (standings[i].isHuman)
            {
                return i + 1;
            }
        }
        return 4;
    }

    public bool DidHumanWin()
    {
        return IsMatchFinished() && GetHumanRank() == 1;
    }

    private BlobScoreData FindBlob(int blobId)
    {
        for (int i = 0; i < blobs.Count; i++)
        {
            if (blobs[i].blobId == blobId)
            {
                return blobs[i];
            }
        }
        return null;
    }

    private int CompareByCrownTime(BlobScoreData a, BlobScoreData b)
    {
        return b.lastCrownTime.CompareTo(a.lastCrownTime);
    }

    private int CompareByTotalScore(BlobScoreData a, BlobScoreData b)
    {
        return b.totalScore.CompareTo(a.totalScore);
    }

    private int CompareByLastRoundRank(BlobScoreData a, BlobScoreData b)
    {
        return a.lastRoundRank.CompareTo(b.lastRoundRank);
    }
}
