using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// One shared Podium Results screen: automatically updates Top 1-4 names, scores, and player/bot visuals
public class ResultsController : MonoBehaviour
{
    // Option A (2D Face Sprites): [0] = You, [1] = Bot 1, [2] = Bot 2, [3] = Bot 3
    [SerializeField] private Sprite[] blobFaceSprites = new Sprite[4];
    [SerializeField] private Color[] blobColors =
    {
        Color.white, // 0 = You (use PlayerBlob.png original colors)
        Color.white, // 1 = Bot 1 (use BotBlob.png original colors)
        Color.white, // 2 = Bot 2 (use BotBlob.png original colors)
        Color.white  // 3 = Bot 3 (use BotBlob.png original colors)
    };
    [SerializeField] private Image[] spotFaceImages = new Image[4];

    // Option B (Player & Bot character objects on podium spots): [0] = Top 1 .. [3] = Top 4
    [SerializeField] private Transform[] podiumSpots = new Transform[4];
    [SerializeField] private Transform[] blobCharacters = new Transform[4];

    // Slots are ordered left to right. Multiple slots can show the same rank.
    [SerializeField] private PodiumController podium;
    [SerializeField] private TMP_Text[] spotNameTexts = new TMP_Text[4];
    [SerializeField] private TMP_Text[] spotScoreTexts = new TMP_Text[4];

    [SerializeField] private TMP_Text titleText;
    [SerializeField] private GameObject nextButton;
    [SerializeField] private GameObject playAgainButton;

    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip winSound;
    private bool winSoundPlayed;

    [SerializeField] private string mainMenuSceneName = "MainMenuV2";
    [SerializeField] private string lobbySceneName = "Lobby";

    void Start()
    {
        Time.timeScale = 1f;
        RefreshResultsUI();
    }

    void Update()
    {
        // Let the UI handle Submit when a button already has keyboard focus.
        if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null)
            return;

        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && nextButton.activeInHierarchy &&
            (keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame))
        {
            OnNextButtonClicked();
        }
    }

    public void RefreshResultsUI()
    {
        ScoreManager scores = ScoreManager.instance;
        if (scores == null)
        {
            Debug.LogWarning("ResultsController: No ScoreManager found.");
            return;
        }

        bool isFinal = scores.IsMatchFinished();
        List<BlobScoreData> standings = scores.GetStandings();

        for (int i = 0; i < standings.Count; i++)
        {
            BlobScoreData blob = standings[i];
            podium.SetRank(i, (PodiumRank)scores.GetOverallRank(blob));

            // Option A: Update 2D face image if assigned
            if (i < spotFaceImages.Length && spotFaceImages[i] != null)
            {
                if (blob.blobId >= 0 && blob.blobId < blobFaceSprites.Length && blobFaceSprites[blob.blobId] != null)
                {
                    spotFaceImages[i].sprite = blobFaceSprites[blob.blobId];
                }

                if (blob.blobId >= 0 && blob.blobId < blobColors.Length)
                {
                    spotFaceImages[i].color = blobColors[blob.blobId];
                }
            }

            // Option B: Move actual Player/Bot character object onto podium spot i if assigned
            if (blob.blobId >= 0 && blob.blobId < blobCharacters.Length
                && i < podiumSpots.Length
                && blobCharacters[blob.blobId] != null
                && podiumSpots[i] != null)
            {
                blobCharacters[blob.blobId].position = podiumSpots[i].position;
                blobCharacters[blob.blobId].rotation = podiumSpots[i].rotation;
            }

            // Show the Blob's name on podium spot i
            if (i < spotNameTexts.Length && spotNameTexts[i] != null)
            {
                spotNameTexts[i].text = blob.blobName;
            }

            // Show the Blob's score on podium spot i
            if (i < spotScoreTexts.Length && spotScoreTexts[i] != null)
            {
                if (isFinal)
                {
                    spotScoreTexts[i].text = blob.totalScore + " pts";
                }
                else
                {
                    spotScoreTexts[i].text = blob.totalScore + " pts (+" + blob.lastRoundPoints + ")";
                }
            }
        }

        nextButton.SetActive(!isFinal);
        playAgainButton.SetActive(isFinal);

        if (!isFinal)
        {
            if (titleText == null)
                titleText = MakeTitle();

            titleText.text = "CURRENT STANDINGS";
            return;
        }

        if (titleText != null)
            titleText.text = string.Empty;

        GameMusic.StopMusic();
        if (!winSoundPlayed && scores.DidHumanWin() && winSound != null)
        {
            if (audioSource == null && !TryGetComponent(out audioSource))
                audioSource = gameObject.AddComponent<AudioSource>();

            audioSource.PlayOneShot(winSound);
            winSoundPlayed = true;
        }
    }

    public void OnNextButtonClicked()
    {
        if (ScoreManager.instance != null)
        {
            ScoreManager.instance.LoadNextStep();
        }
    }

    // Connect to "Play Again" button: resets all scores to 0 and restarts the same match from Round 1
    public void GoToLobby()
    {
        if (ScoreManager.instance != null && ScoreManager.instance.RestartSameMatch())
        {
            return;
        }

        // Fallback if Results was opened directly without a round queue
        string sceneToLoad = lobbySceneName;

        if (!Application.CanStreamedLevelBeLoaded(sceneToLoad))
        {
            if (ScoreManager.instance != null && !string.IsNullOrEmpty(ScoreManager.instance.lastPlayedScene))
            {
                sceneToLoad = ScoreManager.instance.lastPlayedScene;
            }
            else
            {
                sceneToLoad = "FallingTile";
            }
        }

        if (ScoreManager.instance != null)
        {
            Destroy(ScoreManager.instance.gameObject);
        }

        Time.timeScale = 1f;
        SceneManager.LoadScene(sceneToLoad);
    }

    // Connect to "Main Menu" button
    public void GoToMainMenu()
    {
        if (ScoreManager.instance != null)
        {
            ScoreManager.instance.ResetMatch();
        }

        Time.timeScale = 1f;
        if (Application.CanStreamedLevelBeLoaded(mainMenuSceneName))
        {
            SceneManager.LoadScene(mainMenuSceneName);
        }
        else
        {
            SceneManager.LoadScene("MainMenu");
        }
    }

    // Results.unity has no title box, so place it below the banner and above the ranking.
    private TMP_Text MakeTitle()
    {
        TextMeshProUGUI title = new GameObject("TitleText", typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        title.transform.SetParent(transform, false);
        title.fontSize = 48f;
        title.fontStyle = FontStyles.Bold;
        title.alignment = TextAlignmentOptions.Center;
        title.color = new Color(0.05f, 0.3f, 0.1f);

        RectTransform box = title.rectTransform;
        box.anchorMin = new Vector2(0.5f, 1f);
        box.anchorMax = new Vector2(0.5f, 1f);
        box.anchoredPosition = new Vector2(0f, -260f);
        box.sizeDelta = new Vector2(1200f, 60f);
        return title;
    }
}
