using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class FallingTileRoundManager : MonoBehaviour
{
    public static FallingTileRoundManager instance;

    private List<int> aliveBlobIds = new List<int> { 0, 1, 2, 3 };
    private bool roundEnded = false;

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
        if (ScoreManager.instance != null)
        {
            ScoreManager.instance.BeginRound(SceneManager.GetActiveScene().name);
        }
    }

    // Call this when a Blob falls (IsDead) or hits a moving wall
    public void OnBlobEliminated(int blobId)
    {
        if (roundEnded || !aliveBlobIds.Contains(blobId))
            return;

        int rank = aliveBlobIds.Count; // 1st out = Top 4, 2nd = Top 3, 3rd = Top 2
        aliveBlobIds.Remove(blobId);

        if (ScoreManager.instance != null)
        {
            ScoreManager.instance.RecordRoundRank(blobId, rank);
        }

        if (aliveBlobIds.Count == 1)
        {
            roundEnded = true;
            int winnerId = aliveBlobIds[0];

            if (ScoreManager.instance != null)
            {
                ScoreManager.instance.RecordRoundRank(winnerId, 1);
                ScoreManager.instance.LoadResultsScene();
            }
        }
    }
}
