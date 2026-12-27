using System.Collections;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

// Checks the menus, the HUD and the Crown Rush controls of a match.
public class MatchFlowTests
{
    [UnityTest]
    public IEnumerator BuildStartsOnNewMenu()
    {
        StringAssert.EndsWith("MainMenuV2.unity", EditorBuildSettings.scenes[0].path);
        yield return null;
    }

    [UnityTest]
    public IEnumerator PauseExitGoesToMainMenu()
    {
        Load("FallingTile");
        yield return null;
        yield return null;
        Object.FindFirstObjectByType<PauseMenuExit>(FindObjectsInactive.Include).ReturnToMainMenu();
        for (int i = 0; i < 600 && SceneManager.GetActiveScene().name != "MainMenuV2"; i++) yield return null;
        Assert.AreEqual("MainMenuV2", SceneManager.GetActiveScene().name);
    }

    [UnityTest]
    public IEnumerator EveryLobbyButtonCanBeClicked()
    {
        Load("Lobby");
        yield return null;
        yield return null;
        Button[] buttons = Object.FindObjectsByType<Button>(FindObjectsSortMode.None);
        for (int i = 0; i < buttons.Length; i++)
        {
            Graphic[] graphics = buttons[i].GetComponentsInChildren<Graphic>();
            bool clickable = false;
            for (int j = 0; j < graphics.Length; j++)
            {
                if (graphics[j].raycastTarget)
                {
                    clickable = true;
                }
            }
            Assert.IsTrue(clickable, buttons[i].transform.parent.name + "/" + buttons[i].name);
        }
    }

    [UnityTest]
    public IEnumerator PodiumsUseSharedRanksForAllScorePatterns()
    {
        var scores = SetUpResults();
        yield return null;
        yield return null;
        var results = Object.FindFirstObjectByType<ResultsController>();
        var cases = new[]
        {
            (totals: new[] { 200, 150, 100, 50 }, ranks: "1234"),
            (totals: new[] { 175, 175, 100, 50 }, ranks: "1134"),
            (totals: new[] { 200, 125, 125, 50 }, ranks: "1224"),
            (totals: new[] { 200, 150, 75, 75 }, ranks: "1233"),
            (totals: new[] { 150, 150, 100, 100 }, ranks: "1133"),
            (totals: new[] { 150, 150, 150, 50 }, ranks: "1114"),
            (totals: new[] { 200, 100, 100, 100 }, ranks: "1222"),
            (totals: new[] { 125, 125, 125, 125 }, ranks: "1111")
        };
        float[] heights = new float[4];

        foreach (var (totals, pattern) in cases)
        {
            for (int i = 0; i < 4; i++)
                scores.blobs[i].totalScore = totals[i];

            // Check both the intermediate and the final presentation of the same scores.
            for (int round = 0; round < 2; round++)
            {
                scores.currentRoundIndex = round;
                results.RefreshResultsUI();
                Assert.AreEqual(round == 1, scores.IsMatchFinished(), pattern);
                Assert.AreEqual(round == 1, scores.DidHumanWin(), pattern);
                for (int i = 0; i < 4; i++)
                {
                    int rank = pattern[i] - '0';
                    var pillar = (RectTransform)results.transform.Find("Podium_" + (i + 1));
                    var badge = pillar.Find("RankBadge").GetComponent<Image>();
                    Assert.AreEqual("Badge_" + rank, badge.sprite.name, pattern);
                    if (pattern == "1234")
                        heights[i] = pillar.rect.height;
                    Assert.AreEqual(heights[rank - 1], pillar.rect.height, pattern);
                    Assert.AreEqual(rank, scores.GetOverallRank(scores.blobs[i]), pattern);
                }
            }
        }
        Assert.Greater(heights[0], heights[1]);
        Assert.Greater(heights[1], heights[2]);
        Assert.Greater(heights[2], heights[3]);
    }

    [UnityTest]
    public IEnumerator TiedFinalEndsAndPlayAgainRestartsTheQueue()
    {
        var scores = SetUpResults();
        scores.currentRoundIndex = 1;
        scores.lastPlayedScene = "Tsunami";
        scores.blobs[0].totalScore = scores.blobs[2].totalScore = 150;
        yield return null;
        yield return null;

        var results = Object.FindFirstObjectByType<ResultsController>();
        Assert.IsTrue(scores.DidHumanWin());
        Assert.IsNotNull(results.GetComponent<AudioSource>());
        Assert.IsFalse(HasText("CURRENT STANDINGS"));
        Assert.IsNull(GameObject.Find("NextButton"));
        Assert.IsNotNull(GameObject.Find("MainMenuButton"));
        Assert.IsTrue(HasText("150 pts"));
        foreach (TMP_Text text in results.GetComponentsInChildren<TMP_Text>())
        {
            StringAssert.DoesNotContain("WINNER", text.text);
            StringAssert.DoesNotContain("TIE-BREAKER", text.text);
        }

        scores.LoadNextStep();
        yield return null;
        Assert.AreEqual("Results", SceneManager.GetActiveScene().name);
        GameObject.Find("PlayAgainButton").GetComponent<Button>().onClick.Invoke();
        yield return null;
        Assert.AreEqual("FallingTile", SceneManager.GetActiveScene().name);
        Assert.AreEqual(0, scores.currentRoundIndex);
        Assert.AreEqual(2, scores.roundQueue.Count);
        Assert.AreEqual(0, scores.blobs[0].totalScore);
    }

    [UnityTest]
    public IEnumerator MainMenuImmediatelyClearsAnUnfinishedMatch()
    {
        var scores = SetUpResults();
        scores.RecordRoundRank(0, 1);
        scores.RecordRoundRank(1, 1);
        yield return null;
        yield return null;

        Assert.IsTrue(HasText("CURRENT STANDINGS"));
        Assert.IsTrue(HasText("100 pts (+100)"));
        Assert.IsNull(GameObject.Find("PlayAgainButton"));
        Assert.IsNull(Object.FindFirstObjectByType<ResultsController>().GetComponent<AudioSource>());
        var next = GameObject.Find("NextButton");
        var menu = GameObject.Find("MainMenuButton");
        Assert.Less(next.transform.position.x, menu.transform.position.x);
        Assert.AreEqual(next.transform.position.y, menu.transform.position.y);
        menu.GetComponent<Button>().onClick.Invoke();
        yield return null;
        Assert.AreEqual("MainMenuV2", SceneManager.GetActiveScene().name);
        Assert.IsEmpty(scores.roundQueue);
        Assert.IsTrue(scores.blobs.TrueForAll(blob => blob.totalScore == 0));
    }

    [UnityTest]
    public IEnumerator OnlyBotsShareFirstAndMainMenuExitsFinalResults()
    {
        var scores = SetUpResults();
        scores.currentRoundIndex = 1;
        scores.blobs[1].totalScore = scores.blobs[3].totalScore = 175;
        scores.blobs[0].totalScore = scores.blobs[2].totalScore = 75;
        yield return null;
        yield return null;

        var results = Object.FindFirstObjectByType<ResultsController>();
        Assert.IsFalse(scores.DidHumanWin());
        Assert.AreEqual(3, scores.GetHumanRank());
        Assert.IsNull(results.GetComponent<AudioSource>());
        string[] names = { "Bot 1", "Bot 3", "You", "Bot 2" };
        for (int i = 0; i < names.Length; i++)
        {
            var slot = results.transform.Find("Podium_" + (i + 1));
            Assert.AreEqual(names[i], slot.Find("NameText").GetComponent<TMP_Text>().text);
        }

        GameObject.Find("MainMenuButton").GetComponent<Button>().onClick.Invoke();
        yield return null;
        Assert.AreEqual("MainMenuV2", SceneManager.GetActiveScene().name);
        Assert.IsEmpty(scores.roundQueue);
    }

    [UnityTest]
    public IEnumerator NextAdvancesEvenIfTheLeadIsShared()
    {
        var scores = SetUpResults();
        scores.blobs[1].totalScore = scores.blobs[3].totalScore = 100;
        yield return null;
        yield return null;
        GameObject.Find("NextButton").GetComponent<Button>().onClick.Invoke();
        yield return null;
        Assert.AreEqual("Tsunami", SceneManager.GetActiveScene().name);
        Assert.AreEqual(1, scores.currentRoundIndex);
        Assert.IsFalse(scores.DidHumanWin());
        Assert.AreEqual(3, scores.GetHumanRank());
    }

    static ScoreManager SetUpResults()
    {
        var scores = ScoreManager.instance;
        if (scores == null)
            scores = new GameObject("ScoreManager").AddComponent<ScoreManager>();
        scores.ResetMatch();
        scores.roundQueue.Add("FallingTile");
        scores.roundQueue.Add("Tsunami");
        Load("Results");
        return scores;
    }

    [UnityTest]
    public IEnumerator CrownRushShowsRoundTime()
    {
        Load("Crownrush");
        yield return null;
        yield return null;
        Assert.IsTrue(HasText("3:00") || HasText("2:59"));
    }

    // WASD follows the camera given to the player, so it has to be the one on screen
    [UnityTest]
    public IEnumerator CrownRushKeysFollowTheViewOnScreen()
    {
        Load("Crownrush");
        yield return null;
        yield return null;
        Camera onScreen = Camera.allCameras[0];
        for (int i = 1; i < Camera.allCameras.Length; i++)
        {
            if (Camera.allCameras[i].depth > onScreen.depth)
            {
                onScreen = Camera.allCameras[i];
            }
        }
        SerializedObject input = new SerializedObject(GameObject.Find("Player").GetComponent<PlayerKeyboardInput>());
        Assert.AreSame(onScreen.transform, input.FindProperty("cameraTransform").objectReferenceValue);

        int listeners = 0;
        AudioListener[] all = Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None);
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i].enabled)
            {
                listeners++;
            }
        }
        Assert.AreEqual(1, listeners);
    }

    // pausing during the countdown must not leave the number on top of the panel
    [UnityTest]
    public IEnumerator FallingTilePausePanelCoversCountdown()
    {
        Load("FallingTile");
        yield return null;
        yield return null;
        Transform canvas = GameObject.Find("CountdownText").transform.parent;
        Assert.Greater(canvas.Find("PausePanel").GetSiblingIndex(), canvas.Find("CountdownText").GetSiblingIndex());
    }

    [UnityTest]
    public IEnumerator TsunamiPausePanelCoversCountdown()
    {
        Load("Tsunami");
        yield return null;
        yield return null;
        int hud = GameObject.Find("GameUI").GetComponent<Canvas>().sortingOrder;
        int countdown = GameObject.Find("Tsunami Countdown UI").GetComponent<Canvas>().sortingOrder;
        Assert.Greater(hud, countdown);
    }

    static bool HasText(string wanted)
    {
        TMP_Text[] texts = Object.FindObjectsByType<TMP_Text>(FindObjectsSortMode.None);
        for (int i = 0; i < texts.Length; i++)
        {
            if (texts[i].text == wanted)
            {
                return true;
            }
        }
        return false;
    }

    static void Load(string scene)
    {
        EditorSceneManager.LoadSceneInPlayMode(
            "Assets/Scenes/" + scene + ".unity", new LoadSceneParameters(LoadSceneMode.Single));
    }

    [UnitySetUp]
    public IEnumerator Play()
    {
        yield return new EnterPlayMode();
    }

    [UnityTearDown]
    public IEnumerator ExitScene()
    {
        yield return new ExitPlayMode();
    }
}
