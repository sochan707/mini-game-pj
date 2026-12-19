using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class TsunamiRoundManager : MonoBehaviour
{
    public static TsunamiRoundManager instance;

    [SerializeField] private Transform shipTransform;
    [SerializeField] private BlobIdentity[] stageBlobs;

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

    // Call this when a Blob is caught by the tsunami wave or falls into water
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

    // Call this when the first Blob reaches the ship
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

        // Rank remaining still-alive Blobs by who is closest to the ship
        aliveBlobIds.Sort(CompareByDistanceToShip);

        for (int i = 0; i < aliveBlobIds.Count; i++)
        {
            int rank = i + 2; // Top 2, Top 3, Top 4
            if (ScoreManager.instance != null)
            {
                ScoreManager.instance.RecordRoundRank(aliveBlobIds[i], rank);
            }
        }

        if (ScoreManager.instance != null)
        {
            ScoreManager.instance.LoadResultsScene();
        }
    }

    private int CompareByDistanceToShip(int idA, int idB)
    {
        float distA = GetDistanceToShip(idA);
        float distB = GetDistanceToShip(idB);
        return distA.CompareTo(distB);
    }

    private float GetDistanceToShip(int blobId)
    {
        if (shipTransform == null || stageBlobs == null)
            return float.MaxValue;

        for (int i = 0; i < stageBlobs.Length; i++)
        {
            if (stageBlobs[i] != null && stageBlobs[i].blobId == blobId)
            {
                return Vector3.Distance(stageBlobs[i].transform.position, shipTransform.position);
            }
        }
        return float.MaxValue;
    }
}
