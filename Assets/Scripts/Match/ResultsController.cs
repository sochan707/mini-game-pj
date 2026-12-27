using System.Collections.Generic;
using TMPro;
using UnityEngine;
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

    // Name and Score text boxes on each podium bar: [0] = Top 1, [1] = Top 2, [2] = Top 3, [3] = Top 4
    [SerializeField] private TMP_Text[] spotNameTexts = new TMP_Text[4];
    [SerializeField] private TMP_Text[] spotScoreTexts = new TMP_Text[4];

    // Top banner text (e.g. "CURRENT STANDINGS", "TIE-BREAKER!", or "WINNER: YOU!")
    [SerializeField] private TMP_Text titleText;

    // Buttons: Next (during the match) vs Main Menu / Play Again (at the very end)
    [SerializeField] private GameObject nextButton;
    [SerializeField] private GameObject finalButtonsPanel;

    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip winSound;

    [SerializeField] private string mainMenuSceneName = "MainMenuV2";
    [SerializeField] private string lobbySceneName = "Lobby";

    void Start()
    {
        Time.timeScale = 1f;
        if (titleText == null)
        {
            titleText = MakeTitle();
        }
        RefreshResultsUI();
    }

    void Update()
    {
        // Shortcut for testing before NextButton is added: press Space or Enter to start the next round / tie-breaker
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && ScoreManager.instance != null && !ScoreManager.instance.IsMatchFinished())
        {
            if (keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame)
            {
                OnNextButtonClicked();
            }
        }
    }

    public void RefreshResultsUI()
    {
        if (ScoreManager.instance == null)
        {
            Debug.LogWarning("ResultsController: No ScoreManager found.");
            return;
        }

        bool isFinal = ScoreManager.instance.IsMatchFinished();
        List<BlobScoreData> standings = ScoreManager.instance.GetStandings();

        // 1. Update all 4 podium spots (Top 1 -> Top 4)
        for (int i = 0; i < standings.Count; i++)
        {
            BlobScoreData blob = standings[i];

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

        // 2. Update the top title and buttons
        if (isFinal)
        {
            GameMusic.StopMusic();

            if (titleText != null && standings.Count > 0)
            {
                titleText.text = "WINNER: " + standings[0].blobName + "!";
            }

            SetActiveSafe(nextButton, false);
            SetActiveSafe(finalButtonsPanel, true);

            if (ScoreManager.instance.DidHumanWin() && winSound != null)
            {
                if (audioSource == null)
                {
                    audioSource = GetComponent<AudioSource>();
                    if (audioSource == null)
                    {
                        audioSource = gameObject.AddComponent<AudioSource>();
                    }
                }
                audioSource.PlayOneShot(winSound);
            }
        }
        else
        {
            if (titleText != null)
            {
                if (ScoreManager.instance.IsTieBreakerNeeded())
                {
                    titleText.text = "TIE FOR 1ST! PLAY TIE-BREAKER!";
                }
                else
                {
                    titleText.text = "CURRENT STANDINGS";
                }
            }

            SetActiveSafe(nextButton, true);
            SetActiveSafe(finalButtonsPanel, false);
        }
    }

    // Connect to the "Next" button (loads next minigame, or replays last game on a tie)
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

    // Results.unity has no title box, so it is made here, between the buttons and the faces
    private TMP_Text MakeTitle()
    {
        TextMeshProUGUI title = new GameObject("TitleText", typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        title.transform.SetParent(nextButton.transform.parent, false);
        title.fontSize = 48f;
        title.fontStyle = FontStyles.Bold;
        title.alignment = TextAlignmentOptions.Center;
        title.color = new Color(0.05f, 0.3f, 0.1f);

        RectTransform box = title.rectTransform;
        box.anchorMin = new Vector2(0.5f, 1f);
        box.anchorMax = new Vector2(0.5f, 1f);
        box.anchoredPosition = new Vector2(0f, -333f);
        box.sizeDelta = new Vector2(1200f, 60f);
        return title;
    }

    private void SetActiveSafe(GameObject obj, bool active)
    {
        if (obj != null)
        {
            obj.SetActive(active);
        }
    }
}
