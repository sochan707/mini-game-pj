using System.Collections;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

// Checks the Easy bots in the real Falling Tile scene. The scene is not changed.
public class FallingTileBotTests
{
    [UnityTest]
    public IEnumerator EasyBotsReactLateAndSurviveTheFirstRound()
    {
        yield return new EnterPlayMode();
        yield return LoadFallingTile();

        EasyFallingTileBot[] bots = Object.FindObjectsByType<EasyFallingTileBot>(FindObjectsSortMode.InstanceID);
        Assert.AreEqual(3, bots.Length, "bots with the Easy script");

        Vector3[] start = new Vector3[bots.Length];
        for (int i = 0; i < bots.Length; i++)
        {
            start[i] = bots[i].transform.position;
        }
        for (float end = Time.time + 0.7f; Time.time < end;) yield return null;
        for (int i = 0; i < bots.Length; i++)
        {
            Vector3 moved = bots[i].transform.position - start[i];
            moved.y = 0f;
            Assert.Less(moved.magnitude, 0.3f, bots[i].name + " ran before reading the colour");
        }

        // round 1 is 5 seconds, then the wrong tiles drop
        for (float end = Time.time + 5.8f; Time.time < end;) yield return null;
        for (int i = 0; i < bots.Length; i++)
        {
            Assert.IsFalse(bots[i].GetComponent<PlayerMovement>().IsDead(), bots[i].name + " fell in round 1");
        }
    }

    [UnityTest]
    public IEnumerator EasyBotsNeverPushOrDiveAtRivals()
    {
        yield return new EnterPlayMode();
        yield return LoadFallingTile();

        EasyFallingTileBot[] bots = Object.FindObjectsByType<EasyFallingTileBot>(FindObjectsSortMode.InstanceID);
        for (int i = 1; i < bots.Length; i++)
        {
            bots[i].gameObject.SetActive(false);
        }
        PlayerMovement bot = bots[0].GetComponent<PlayerMovement>();
        GameObject player = GameObject.Find("Player");
        // no new round, so the floor stays whole
        Object.FindFirstObjectByType<PlatformManager>().CancelInvoke();

        // during the countdown, player right in front
        for (float end = Time.time + 1.6f; Time.time < end;) yield return null;
        yield return StandInFront(player, bot, 1.1f, 1.5f);

        // after the countdown the Hard bot hunts, pushes and dives
        for (float end = Time.time + 2.5f; Time.time < end;) yield return null;
        Place(bot.gameObject, new Vector3(12f, 1f, 12f));
        yield return StandInFront(player, bot, 1.1f, 1.5f);
        yield return StandInFront(player, bot, 2.2f, 1.5f);
    }

    static IEnumerator StandInFront(GameObject player, PlayerMovement bot, float distance, float time)
    {
        for (float end = Time.time + time; Time.time < end;)
        {
            Place(player, bot.transform.position + bot.transform.forward * distance);
            yield return null;
            Assert.IsFalse(player.GetComponent<PlayerMovement>().IsKnockedDown(), "the bot pushed, rival at " + distance);
            Assert.IsFalse(bot.IsDiving(), "the bot dived, rival at " + distance);
        }
    }

    static void Place(GameObject blob, Vector3 position)
    {
        Rigidbody body = blob.GetComponent<Rigidbody>();
        body.position = position;
        body.linearVelocity = Vector3.zero;
        blob.transform.position = position;
    }

    static IEnumerator LoadFallingTile()
    {
        Random.InitState(1);
        EditorSceneManager.LoadSceneInPlayMode(
            "Assets/Scenes/FallingTile.unity", new LoadSceneParameters(LoadSceneMode.Single));
        yield return null;
        yield return null;
        // these two freeze time for 3-2-1 and open Results, not wanted in a test
        Object.FindFirstObjectByType<FallingTileGame>().enabled = false;
        Object.FindFirstObjectByType<FallingTileRoundManager>().enabled = false;
        GameObject.Find("Player").GetComponent<PlayerKeyboardInput>().enabled = false;
        Time.timeScale = 1f;
        Time.captureDeltaTime = Time.fixedDeltaTime;
    }

    [UnityTearDown]
    public IEnumerator ExitScene()
    {
        Time.captureDeltaTime = 0;
        yield return new ExitPlayMode();
    }
}
