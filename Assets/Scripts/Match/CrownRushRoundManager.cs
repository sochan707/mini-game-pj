using UnityEngine;
using UnityEngine.SceneManagement;

public class CrownRushRoundManager : MonoBehaviour
{
    public static CrownRushRoundManager instance;

    private float[] holdTimes = new float[4];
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

    // Call this while a Blob is holding the crown (pass Time.deltaTime)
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

        return holdTimes[blobId];
    }

    // Call this when the 180-second timer reaches 0
    public void FinishRound()
    {
        if (roundEnded)
            return;

        roundEnded = true;

        if (ScoreManager.instance != null)
        {
            ScoreManager.instance.RecordCrownRushTimes(holdTimes);
            ScoreManager.instance.LoadResultsScene();
        }
    }
}
