using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class CrownScoreTests
{
    // [0] = Player, [1] = Bot1, [2] = Bot2, [3] = Bot3, same order as the blob ids
    static string[] blobNames = { "Player", "Bot1", "Bot2", "Bot3" };

    [UnityTest]
    public IEnumerator FourHoldTimesReachResults()
    {
        yield return new EnterPlayMode();
        EditorSceneManager.LoadSceneInPlayMode(
            "Assets/Scenes/Crownrush.unity", new LoadSceneParameters(LoadSceneMode.Single));
        yield return null;

        // the bot scripts would fight over the crown, so only the test moves the blobs
        var movers = Object.FindObjectsByType<BotMover>(FindObjectsSortMode.None);
        Assert.AreEqual(3, movers.Length);
        for (int i = 0; i < movers.Length; i++)
        {
            var scripts = movers[i].GetComponents<MonoBehaviour>();
            for (int j = 0; j < scripts.Length; j++)
            {
                if (scripts[j].GetType().Name.Contains("Bot"))
                {
                    scripts[j].enabled = false;
                }
            }
            movers[i].GetComponent<PlayerMovement>().SetMoveInput(Vector3.zero);
        }

        Time.timeScale = 1f;
        Time.captureDeltaTime = Time.fixedDeltaTime;
        GameObject.Find("Player").GetComponent<PlayerKeyboardInput>().enabled = false;
        var crown = Object.FindFirstObjectByType<Crown>();
        var center = crown.transform.position;
        for (float end = Time.time + 0.6f; Time.time < end;) yield return null;

        // Bot1 longest, then Bot3, the player, Bot2: a ranking that is not the id order
        float[] wanted = { 1.5f, 3f, 0.75f, 2.25f };
        float[] held = new float[4];
        for (int i = 0; i < blobNames.Length; i++)
        {
            var holder = GameObject.Find(blobNames[i]).GetComponent<CrownHolder>();
            var body = holder.GetComponent<Rigidbody>();
            body.position = new Vector3(center.x, body.position.y, center.z);
            body.linearVelocity = Vector3.zero;
            for (float end = Time.time + 2f; crown.Holder != holder && Time.time < end;) yield return null;
            Assert.AreSame(holder, crown.Holder, blobNames[i] + " did not pick up the crown");
            for (float end = Time.time + 6f; holder.HoldingTime < wanted[i] && Time.time < end;) yield return null;

            // drowning is the sure way to send the crown back to the middle
            body.position = new Vector3(50f, -3f, i * 5f);
            for (float end = Time.time + 1f; crown.Holder != null && Time.time < end;) yield return null;
            Assert.IsNull(crown.Holder);
            held[i] = holder.HoldingTime;
            Assert.AreEqual(wanted[i], held[i], 0.1f);
        }

        CrownRushRoundManager.instance.FinishRound();
        Assert.AreEqual(0f, Time.timeScale);

        var scores = ScoreManager.instance;
        int[] ranks = { 3, 1, 4, 2 };
        int[] points = { 50, 100, 25, 75 };
        // every time first, so a blob missing from the holders shows up by name
        for (int i = 0; i < 4; i++)
        {
            Assert.AreEqual(held[i], scores.blobs[i].lastCrownTime, blobNames[i] + " time");
        }
        for (int i = 0; i < 4; i++)
        {
            Assert.AreEqual(ranks[i], scores.blobs[i].lastRoundRank, blobNames[i] + " rank");
            Assert.AreEqual(points[i], scores.blobs[i].lastRoundPoints, blobNames[i] + " points");
            Assert.AreEqual(points[i], scores.blobs[i].totalScore, blobNames[i] + " total");
        }

        // game time is stopped here, so the wait is in real time
        for (float end = Time.realtimeSinceStartup + 20f;
            SceneManager.GetActiveScene().name != "Results" && Time.realtimeSinceStartup < end;) yield return null;
        Assert.AreEqual("Results", SceneManager.GetActiveScene().name);
        yield return null;
        yield return null;
        Assert.AreEqual(1f, Time.timeScale);
        Assert.AreSame(scores, ScoreManager.instance);

        var results = new SerializedObject(Object.FindFirstObjectByType<ResultsController>());
        string[] podiumNames = { "Bot 1", "Bot 3", "You", "Bot 2" };
        string[] podiumScores = { "100 pts", "75 pts", "50 pts", "25 pts" };
        for (int i = 0; i < 4; i++)
        {
            Assert.AreEqual(podiumNames[i], Text(results, "spotNameTexts", i));
            Assert.AreEqual(podiumScores[i], Text(results, "spotScoreTexts", i));
        }
    }

    static string Text(SerializedObject results, string field, int index)
    {
        var text = (TMP_Text)results.FindProperty(field).GetArrayElementAtIndex(index).objectReferenceValue;
        return text.text;
    }

    [UnityTearDown]
    public IEnumerator ExitScene()
    {
        Time.captureDeltaTime = 0;
        yield return new ExitPlayMode();
    }
}
