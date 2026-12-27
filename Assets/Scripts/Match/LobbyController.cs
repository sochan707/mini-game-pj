using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Lobby screen: lets the player choose how many rounds of each mini-game to play, then starts the match
public class LobbyController : MonoBehaviour
{
    [Header("Scene Names")]
    [SerializeField] private string fallingTileSceneName = "FallingTile";
    [SerializeField] private string tsunamiSceneName = "Tsunami";
    [SerializeField] private string crownRushSceneName = "Crownrush";
    [SerializeField] private string mainMenuSceneName = "MainMenuV2";

    [Header("Settings")]
    [SerializeField] private int maxRoundsPerGame = 5;

    [Header("Count & Total Texts")]
    [SerializeField] private TMP_Text fallingTileCountText;
    [SerializeField] private TMP_Text tsunamiCountText;
    [SerializeField] private TMP_Text crownRushCountText;
    [SerializeField] private TMP_Text totalRoundsText;
    [SerializeField] private TMP_Text statusText;

    [Header("Button Sprites (Optional Auto-Swap)")]
    [SerializeField] private Sprite checkedSprite;
    [SerializeField] private Sprite uncheckedSprite;
    [SerializeField] private Sprite minusActiveSprite;
    [SerializeField] private Sprite minusDisabledSprite;
    [SerializeField] private Sprite plusActiveSprite;
    [SerializeField] private Sprite plusDisabledSprite;
    [SerializeField] private Sprite startActiveSprite;
    [SerializeField] private Sprite startDisabledSprite;

    [Header("Start Button Image")]
    [SerializeField] private Image startButtonImage;

    [Header("Row 1: Color Tiles Images")]
    [SerializeField] private Image fallingTileCheckboxImage;
    [SerializeField] private Image fallingTileMinusImage;
    [SerializeField] private Image fallingTilePlusImage;

    [Header("Row 2: Tsunami Images")]
    [SerializeField] private Image tsunamiCheckboxImage;
    [SerializeField] private Image tsunamiMinusImage;
    [SerializeField] private Image tsunamiPlusImage;

    [Header("Row 3: Coin Rush Images")]
    [SerializeField] private Image crownRushCheckboxImage;
    [SerializeField] private Image crownRushMinusImage;
    [SerializeField] private Image crownRushPlusImage;

    [Header("Bot Difficulty")]
    [SerializeField] private TMP_Text difficultyText;
    [SerializeField] private Image difficultyButtonImage;
    [SerializeField] private Sprite easyBotsSprite;
    [SerializeField] private Sprite hardBotsSprite;

    private int fallingTileRounds = 0;
    private int tsunamiRounds = 0;
    private int crownRushRounds = 0;

    void Start()
    {
        Time.timeScale = 1f;
        UpdateUI();
    }

    // --- Falling Tile (Color Tiles) buttons ---
    public void ToggleFallingTile()
    {
        if (fallingTileRounds > 0)
            fallingTileRounds = 0;
        else
            fallingTileRounds = 1;

        UpdateUI();
    }

    public void AddFallingTile()
    {
        fallingTileRounds = Mathf.Clamp(fallingTileRounds + 1, 0, maxRoundsPerGame);
        UpdateUI();
    }

    public void RemoveFallingTile()
    {
        fallingTileRounds = Mathf.Clamp(fallingTileRounds - 1, 0, maxRoundsPerGame);
        UpdateUI();
    }

    // --- Tsunami buttons ---
    public void ToggleTsunami()
    {
        if (tsunamiRounds > 0)
            tsunamiRounds = 0;
        else
            tsunamiRounds = 1;

        UpdateUI();
    }

    public void AddTsunami()
    {
        tsunamiRounds = Mathf.Clamp(tsunamiRounds + 1, 0, maxRoundsPerGame);
        UpdateUI();
    }

    public void RemoveTsunami()
    {
        tsunamiRounds = Mathf.Clamp(tsunamiRounds - 1, 0, maxRoundsPerGame);
        UpdateUI();
    }

    // --- Crown Rush (Coin Rush) buttons ---
    public void ToggleCrownRush()
    {
        if (crownRushRounds > 0)
            crownRushRounds = 0;
        else
            crownRushRounds = 1;

        UpdateUI();
    }

    public void AddCrownRush()
    {
        crownRushRounds = Mathf.Clamp(crownRushRounds + 1, 0, maxRoundsPerGame);
        UpdateUI();
    }

    public void RemoveCrownRush()
    {
        crownRushRounds = Mathf.Clamp(crownRushRounds - 1, 0, maxRoundsPerGame);
        UpdateUI();
    }

    // --- Bot difficulty button ---
    public void ToggleDifficulty()
    {
        ScoreManager.hardBots = !ScoreManager.hardBots;
        UpdateUI();
    }

    // --- Start Match button ---
    public void StartMatch()
    {
        List<string> selectedScenes = new List<string>();

        AddRoundsToList(selectedScenes, fallingTileSceneName, fallingTileRounds);
        AddRoundsToList(selectedScenes, tsunamiSceneName, tsunamiRounds);
        AddRoundsToList(selectedScenes, crownRushSceneName, crownRushRounds);

        if (selectedScenes.Count == 0)
        {
            ShowStatus("Pick at least 1 round to start!");
            return;
        }

        // Make sure ScoreManager exists even if testing Lobby directly
        if (ScoreManager.instance == null)
        {
            GameObject managerObj = new GameObject("ScoreManager");
            managerObj.AddComponent<ScoreManager>();
        }

        ScoreManager.instance.StartMatch(selectedScenes);
    }

    // --- Back button ---
    public void BackToMainMenu()
    {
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

    private void AddRoundsToList(List<string> list, string sceneName, int count)
    {
        if (count <= 0)
            return;

        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogWarning("LobbyController: Scene '" + sceneName + "' is not in Build Settings yet, skipping.");
            ShowStatus(sceneName + " is not ready yet!");
            return;
        }

        for (int i = 0; i < count; i++)
        {
            list.Add(sceneName);
        }
    }

    private void UpdateUI()
    {
        UpdateRowVisuals(fallingTileRounds, fallingTileCountText, fallingTileCheckboxImage, fallingTileMinusImage, fallingTilePlusImage);
        UpdateRowVisuals(tsunamiRounds, tsunamiCountText, tsunamiCheckboxImage, tsunamiMinusImage, tsunamiPlusImage);
        UpdateRowVisuals(crownRushRounds, crownRushCountText, crownRushCheckboxImage, crownRushMinusImage, crownRushPlusImage);

        int total = fallingTileRounds + tsunamiRounds + crownRushRounds;
        if (totalRoundsText != null)
        {
            if (total == 1)
                totalRoundsText.text = "1 play total";
            else
                totalRoundsText.text = total + " plays total";
        }

        if (difficultyText != null)
        {
            if (ScoreManager.hardBots)
            {
                difficultyText.text = "Hard Bots";
            }
            else
            {
                difficultyText.text = "Easy Bots";
            }
        }

        // green pill for Easy, red pill for Hard
        if (difficultyButtonImage != null)
        {
            if (ScoreManager.hardBots && hardBotsSprite != null)
            {
                difficultyButtonImage.sprite = hardBotsSprite;
            }
            else if (!ScoreManager.hardBots && easyBotsSprite != null)
            {
                difficultyButtonImage.sprite = easyBotsSprite;
            }
        }

        if (startButtonImage != null)
        {
            if (total > 0 && startActiveSprite != null)
                startButtonImage.sprite = startActiveSprite;
            else if (total == 0 && startDisabledSprite != null)
                startButtonImage.sprite = startDisabledSprite;
        }

        ShowStatus("");
    }

    private void UpdateRowVisuals(int count, TMP_Text countText, Image checkboxImg, Image minusImg, Image plusImg)
    {
        if (countText != null)
            countText.text = count.ToString();

        if (checkboxImg != null)
        {
            if (count > 0 && checkedSprite != null)
                checkboxImg.sprite = checkedSprite;
            else if (count == 0 && uncheckedSprite != null)
                checkboxImg.sprite = uncheckedSprite;
        }

        if (minusImg != null)
        {
            if (count > 0 && minusActiveSprite != null)
                minusImg.sprite = minusActiveSprite;
            else if (count == 0 && minusDisabledSprite != null)
                minusImg.sprite = minusDisabledSprite;
        }

        if (plusImg != null)
        {
            if (count < maxRoundsPerGame && plusActiveSprite != null)
                plusImg.sprite = plusActiveSprite;
            else if (count >= maxRoundsPerGame && plusDisabledSprite != null)
                plusImg.sprite = plusDisabledSprite;
        }
    }

    private void ShowStatus(string message)
    {
        if (statusText != null)
        {
            statusText.text = message;
        }
    }
}
