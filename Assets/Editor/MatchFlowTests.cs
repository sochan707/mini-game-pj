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
    public IEnumerator FinalResultsNameTheWinner()
    {
        Load("Results");
        yield return null;
        yield return null;
        ScoreManager scores = new GameObject("ScoreManager").AddComponent<ScoreManager>();
        scores.blobs[2].totalScore = 100;
        Object.FindFirstObjectByType<ResultsController>().RefreshResultsUI();
        yield return null;
        Assert.IsTrue(HasText("WINNER: Bot 2!"));
        Object.Destroy(scores.gameObject);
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
