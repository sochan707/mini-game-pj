using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

// Checks the Easy / Hard button in the lobby and that the choice reaches the bots.
public class BotDifficultyTests
{
    [UnityTest]
    public IEnumerator LobbyButtonSwitchesAndRemembers()
    {
        yield return Load("Lobby");
        Assert.IsFalse(ScoreManager.hardBots, "a new game starts on Easy");
        CheckButton("Easy Bots", "Button");

        GameObject.Find("DifficultyButton").GetComponent<Button>().onClick.Invoke();
        Assert.IsTrue(ScoreManager.hardBots);
        CheckButton("Hard Bots", "Button_Red");

        // Play Again opens the lobby a second time
        yield return Load("Lobby");
        CheckButton("Hard Bots", "Button_Red");

        GameObject.Find("DifficultyButton").GetComponent<Button>().onClick.Invoke();
        Assert.IsFalse(ScoreManager.hardBots);
        CheckButton("Easy Bots", "Button");
    }

    [UnityTest]
    public IEnumerator EasyAddsNoHardScripts()
    {
        ScoreManager.hardBots = false;
        yield return Load("FallingTile");
        Assert.AreEqual(0, Object.FindObjectsByType<HardFallingTileBot>(FindObjectsSortMode.None).Length);
        yield return Load("Tsunami");
        Assert.AreEqual(0, Object.FindObjectsByType<HardTsunamiBot>(FindObjectsSortMode.None).Length);
        yield return Load("Crownrush");
        Assert.AreEqual(0, Object.FindObjectsByType<HardCrownRushBot>(FindObjectsSortMode.None).Length);
    }

    [UnityTest]
    public IEnumerator HardFallingTileBotsReactAtOnce()
    {
        Random.InitState(1);
        ScoreManager.hardBots = true;
        yield return Load("FallingTile");
        BotMover[] bots = CheckSwitched("EasyFallingTileBot", "HardFallingTileBot");
        // these two freeze time for 3-2-1 and open Results, not wanted in a test
        Object.FindFirstObjectByType<FallingTileGame>().enabled = false;
        Object.FindFirstObjectByType<FallingTileRoundManager>().enabled = false;
        Time.timeScale = 1f;
        Time.captureDeltaTime = Time.fixedDeltaTime;

        Vector3[] start = Positions(bots);
        yield return Wait(1f);

        // Easy bots stand still for 1.2 s. One is enough, a bot already on the right colour stays
        Assert.Greater(CountMoved(bots, start), 0, "no bot moved, they still act like Easy");
    }

    [UnityTest]
    public IEnumerator HardTsunamiBotsRun()
    {
        ScoreManager.hardBots = true;
        yield return Load("Tsunami");
        BotMover[] bots = CheckSwitched("EasyTsunamiBot", "HardTsunamiBot");
        // they end the match at the first finisher
        Object.FindFirstObjectByType<TsunamiGame>().enabled = false;
        Object.FindFirstObjectByType<TsunamiRoundManager>().enabled = false;
        Time.timeScale = 1f;
        Time.captureDeltaTime = Time.fixedDeltaTime;

        TsunamiCameraController scrolling = Object.FindFirstObjectByType<TsunamiCameraController>();
        while (!scrolling.HasStarted) yield return null;
        Vector3[] start = Positions(bots);
        yield return Wait(2f);
        Assert.AreEqual(3, CountMoved(bots, start), "bots that left the beach");
    }

    [UnityTest]
    public IEnumerator HardCrownBotsKnowEachOther()
    {
        ScoreManager.hardBots = true;
        yield return Load("Crownrush");
        BotMover[] bots = CheckSwitched("EasyCrownRushBot", "HardCrownRushBot");

        // they share out jobs, so every bot needs all three in its list
        FieldInfo field = typeof(HardCrownRushBot).GetField("allBots", BindingFlags.NonPublic | BindingFlags.Instance);
        for (int i = 0; i < bots.Length; i++)
        {
            List<HardCrownRushBot> known = (List<HardCrownRushBot>)field.GetValue(bots[i].GetComponent<HardCrownRushBot>());
            Assert.AreEqual(3, known.Count, bots[i].name);
        }

        Time.timeScale = 1f;
        Time.captureDeltaTime = Time.fixedDeltaTime;
        Vector3[] start = Positions(bots);
        yield return Wait(3f);
        // the waiting bots may already stand in the right place
        Assert.Greater(CountMoved(bots, start), 0, "no bot went for the crown");
    }

    // every bot has the Hard script on and the Easy one off
    static BotMover[] CheckSwitched(string easyName, string hardName)
    {
        BotMover[] bots = Object.FindObjectsByType<BotMover>(FindObjectsSortMode.InstanceID);
        Assert.AreEqual(3, bots.Length);
        for (int i = 0; i < bots.Length; i++)
        {
            MonoBehaviour easy = (MonoBehaviour)bots[i].GetComponent(easyName);
            MonoBehaviour hard = (MonoBehaviour)bots[i].GetComponent(hardName);
            Assert.IsNotNull(hard, bots[i].name + " has no " + hardName);
            Assert.IsTrue(hard.enabled, bots[i].name + " Hard is off");
            Assert.IsFalse(easy.enabled, bots[i].name + " Easy is still on");
        }
        return bots;
    }

    // the text and the colour have to change together
    static void CheckButton(string label, string spriteName)
    {
        GameObject button = GameObject.Find("DifficultyButton");
        Assert.AreEqual(label, button.GetComponentInChildren<TMP_Text>().text);
        Assert.AreEqual(spriteName, button.GetComponent<Image>().sprite.name);
    }

    static Vector3[] Positions(BotMover[] bots)
    {
        Vector3[] positions = new Vector3[bots.Length];
        for (int i = 0; i < bots.Length; i++)
        {
            positions[i] = bots[i].transform.position;
        }
        return positions;
    }

    // how many bots are more than 1 away from where they started
    static int CountMoved(BotMover[] bots, Vector3[] start)
    {
        int moved = 0;
        for (int i = 0; i < bots.Length; i++)
        {
            Vector3 offset = bots[i].transform.position - start[i];
            offset.y = 0f;
            if (offset.magnitude > 1f)
            {
                moved++;
            }
        }
        return moved;
    }

    static IEnumerator Wait(float seconds)
    {
        for (float end = Time.time + seconds; Time.time < end;) yield return null;
    }

    static IEnumerator Load(string scene)
    {
        EditorSceneManager.LoadSceneInPlayMode(
            "Assets/Scenes/" + scene + ".unity", new LoadSceneParameters(LoadSceneMode.Single));
        yield return null;
        yield return null;
    }

    [UnitySetUp]
    public IEnumerator Play()
    {
        yield return new EnterPlayMode();
    }

    [UnityTearDown]
    public IEnumerator ExitScene()
    {
        Time.captureDeltaTime = 0;
        ScoreManager.hardBots = false;
        yield return new ExitPlayMode();
    }
}
