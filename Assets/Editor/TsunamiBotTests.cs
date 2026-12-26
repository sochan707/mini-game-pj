using System.Collections;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

// Checks the Easy Tsunami bots in play mode, the scene is not changed.
public class TsunamiBotTests
{
    [UnityTest]
    public IEnumerator SceneBotsAreEasy()
    {
        yield return null;
        BotMover[] bots = Bots();
        Assert.AreEqual(3, bots.Length);
        for (int i = 0; i < bots.Length; i++)
        {
            // by name, so a missing class fails here and does not stop the compile
            Assert.IsNotNull(bots[i].GetComponent("EasyTsunamiBot"), bots[i].name);
        }
    }

    [UnityTest]
    public IEnumerator BotsStartLate()
    {
        BotMover[] bots = Bots();
        yield return WaitForCountdown();

        Vector3[] spawns = new Vector3[bots.Length];
        for (int i = 0; i < bots.Length; i++)
        {
            spawns[i] = bots[i].transform.position;
        }

        for (float end = Time.time + 0.75f; Time.time < end;) yield return null;
        for (int i = 0; i < bots.Length; i++)
        {
            Assert.Less(Flat(bots[i].transform.position - spawns[i]), 0.1f, bots[i].name + " left too early");
        }

        for (float end = Time.time + 1.5f; Time.time < end;) yield return null;
        for (int i = 0; i < bots.Length; i++)
        {
            Assert.Greater(Flat(bots[i].transform.position - spawns[i]), 1f, bots[i].name + " never left");
        }
    }

    [UnityTest]
    public IEnumerator BotsDoNotPush()
    {
        BotMover[] bots = Bots();
        var player = GameObject.Find("Player");
        var movement = player.GetComponent<PlayerMovement>();
        var body = player.GetComponent<Rigidbody>();
        yield return WaitForCountdown();
        for (float end = Time.time + 1.8f; Time.time < end;) yield return null;

        // keep the player right in front of one bot
        for (float end = Time.time + 1.5f; Time.time < end;)
        {
            body.position = bots[0].transform.position + bots[0].transform.forward;
            body.linearVelocity = Vector3.zero;
            player.transform.position = body.position;
            yield return null;
            Assert.IsFalse(movement.IsStunned(), "a bot pushed the player");
        }
    }

    [UnityTest]
    public IEnumerator IdleRaceEveryBotCrossesWithoutDiving()
    {
        BotMover[] bots = Bots();
        var wave = GameObject.FindFirstObjectByType<TsunamiWaveController>().transform;
        var finishZ = GameObject.Find("FinishLine").transform.position.z;
        yield return WaitForCountdown();

        int crossed = 0;
        for (float end = Time.time + 60f; crossed < bots.Length && Time.time < end;)
        {
            yield return null;
            crossed = 0;
            for (int i = 0; i < bots.Length; i++)
            {
                if (!bots[i].gameObject.activeSelf)
                {
                    crossed++;
                    continue;
                }

                var movement = bots[i].GetComponent<PlayerMovement>();
                Assert.IsFalse(movement.IsDead(), bots[i].name + " died at " + bots[i].transform.position + ", wave z " + wave.position.z);
                Assert.IsFalse(movement.IsDiving(), bots[i].name + " dived");
                if (bots[i].transform.position.z >= finishZ)
                {
                    bots[i].gameObject.SetActive(false);
                }
            }
        }
        Assert.AreEqual(bots.Length, crossed, "not every bot crossed");
    }

    [UnitySetUp]
    public IEnumerator LoadTsunami()
    {
        yield return new EnterPlayMode();
        EditorSceneManager.LoadSceneInPlayMode(
            "Assets/Scenes/Tsunami.unity", new LoadSceneParameters(LoadSceneMode.Single));
        yield return null;
        Time.timeScale = 1f;
        Time.captureDeltaTime = Time.fixedDeltaTime;

        // they end the match at the first finisher, the tests need it to go on
        Object.FindFirstObjectByType<TsunamiGame>().enabled = false;
        Object.FindFirstObjectByType<TsunamiRoundManager>().enabled = false;
    }

    static IEnumerator WaitForCountdown()
    {
        var scrolling = Object.FindFirstObjectByType<TsunamiCameraController>();
        while (!scrolling.HasStarted) yield return null;
    }

    static BotMover[] Bots()
    {
        return Object.FindObjectsByType<BotMover>(FindObjectsSortMode.InstanceID);
    }

    static float Flat(Vector3 offset)
    {
        offset.y = 0f;
        return offset.magnitude;
    }

    [UnityTearDown]
    public IEnumerator ExitScene()
    {
        Time.captureDeltaTime = 0;
        yield return new ExitPlayMode();
    }
}
