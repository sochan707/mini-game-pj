using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

// Puts HardCrownRushBot on the three bots in play mode, the scene is not changed.
public class HardCrownBotTests
{
    [UnityTest]
    public IEnumerator BotsTakeDifferentJobs()
    {
        yield return new EnterPlayMode();
        EditorSceneManager.LoadSceneInPlayMode(
            "Assets/Scenes/Crownrush.unity", new LoadSceneParameters(LoadSceneMode.Single));
        yield return null;
        Time.timeScale = 1f;
        Time.captureDeltaTime = Time.fixedDeltaTime;

        HardCrownRushBot[] bots = SwapBots();
        var player = GameObject.Find("Player");
        player.GetComponent<PlayerKeyboardInput>().enabled = false;
        var movement = player.GetComponent<PlayerMovement>();
        var rb = player.GetComponent<Rigidbody>();
        var crown = Object.FindFirstObjectByType<Crown>();
        var crownPoint = (Transform)new SerializedObject(bots[0]).FindProperty("crownPoint").objectReferenceValue;
        yield return null;
        yield return null;

        // free crown: one bot goes for it, the other two stand back from it
        for (int i = 0; i < bots.Length; i++)
        {
            float away = FlatDistance(Goal(bots[i]), crownPoint.position);
            if (Rank(bots[i]) == 0)
            {
                Assert.Less(away, 0.5f, "grabber");
            }
            else
            {
                Assert.AreEqual(4f, away, 0.5f, "ambusher");
            }
        }
        AssertAllRanksTaken(bots);

        // the player takes the crown and runs
        rb.position = new Vector3(crownPoint.position.x, rb.position.y, crownPoint.position.z);
        player.transform.position = rb.position;
        for (float end = Time.time + 0.5f; !player.GetComponent<CrownHolder>().HasCrown && Time.time < end;) yield return null;
        Assert.AreSame(player.GetComponent<CrownHolder>(), crown.Holder);
        // far enough that no bot is in dive range yet
        for (int i = 0; i < bots.Length; i++)
        {
            Place(bots[i].gameObject, player.transform.position + new Vector3(-12f - i * 3f, 0f, 0f));
        }
        movement.SetMoveInput(Vector3.forward);
        for (float end = Time.time + 0.3f; Time.time < end;) yield return null;

        AssertAllRanksTaken(bots);
        for (int i = 0; i < bots.Length; i++)
        {
            Vector3 fromPlayer = Goal(bots[i]) - player.transform.position;
            if (Rank(bots[i]) == 2)
            {
                Assert.AreEqual(4f, FlatDistance(Goal(bots[i]), player.transform.position), 1f, "waiter");
            }
            else
            {
                // chaser and blocker aim where the player is going, not where he is
                Assert.Greater(fromPlayer.z, 3f, "lead, rank " + Rank(bots[i]));
            }
        }
    }

    [UnityTest]
    public IEnumerator BotJumpsWhenDivedAt()
    {
        yield return new EnterPlayMode();
        EditorSceneManager.LoadSceneInPlayMode(
            "Assets/Scenes/Crownrush.unity", new LoadSceneParameters(LoadSceneMode.Single));
        yield return null;
        Time.timeScale = 1f;
        Time.captureDeltaTime = Time.fixedDeltaTime;

        HardCrownRushBot[] bots = SwapBots();
        for (int i = 1; i < bots.Length; i++)
        {
            bots[i].gameObject.SetActive(false);
        }
        var player = GameObject.Find("Player");
        player.GetComponent<PlayerKeyboardInput>().enabled = false;
        var movement = player.GetComponent<PlayerMovement>();
        // the bot stands still, so the dive is sure to be aimed at it
        var still = new SerializedObject(bots[0].GetComponent<PlayerMovement>());
        still.FindProperty("speed").floatValue = 0f;
        still.ApplyModifiedPropertiesWithoutUndo();
        // and never dives itself
        var noDive = new SerializedObject(bots[0]);
        noDive.FindProperty("diveMin").floatValue = 100f;
        noDive.ApplyModifiedPropertiesWithoutUndo();
        for (float end = Time.time + 0.6f; Time.time < end;) yield return null;

        var botBody = bots[0].GetComponent<Rigidbody>();
        Place(player, botBody.position + Vector3.left * 4.5f);
        for (float end = Time.time + 0.1f; Time.time < end;) yield return null;
        Assert.Less(botBody.linearVelocity.y, 1f);
        movement.PressDive();
        float highest = 0f;
        for (float end = Time.time + 0.4f; Time.time < end;)
        {
            yield return null;
            highest = Mathf.Max(highest, botBody.linearVelocity.y);
        }
        Assert.Greater(highest, 3f, "the bot did not jump");
    }

    // same references as the old bot, everything else stays at the Hard defaults
    public static HardCrownRushBot[] SwapBots()
    {
        var old = Object.FindObjectsByType<EasyCrownRushBot>(FindObjectsSortMode.InstanceID);
        var hard = new HardCrownRushBot[old.Length];
        for (int i = 0; i < old.Length; i++)
        {
            var from = new SerializedObject(old[i]);
            hard[i] = old[i].gameObject.AddComponent<HardCrownRushBot>();
            var to = new SerializedObject(hard[i]);
            to.CopyFromSerializedProperty(from.FindProperty("crown"));
            to.CopyFromSerializedProperty(from.FindProperty("crownPoint"));
            to.CopyFromSerializedProperty(from.FindProperty("blobs"));
            to.FindProperty("minStartDelay").floatValue = 0f;
            to.FindProperty("maxStartDelay").floatValue = 0f;
            to.ApplyModifiedPropertiesWithoutUndo();
            Object.DestroyImmediate(old[i]);
        }
        return hard;
    }

    static void AssertAllRanksTaken(HardCrownRushBot[] bots)
    {
        Assert.AreEqual(3, bots.Length);
        int[] taken = new int[3];
        for (int i = 0; i < bots.Length; i++)
        {
            taken[Rank(bots[i])]++;
        }
        Assert.AreEqual(new int[] { 1, 1, 1 }, taken);
    }

    static int Rank(HardCrownRushBot bot)
    {
        return (int)Read(bot, "rank");
    }

    static Vector3 Goal(HardCrownRushBot bot)
    {
        return (Vector3)Read(bot, "goal");
    }

    static object Read(HardCrownRushBot bot, string name)
    {
        FieldInfo field = typeof(HardCrownRushBot).GetField(name, BindingFlags.NonPublic | BindingFlags.Instance);
        Assert.IsNotNull(field, "no field " + name);
        return field.GetValue(bot);
    }

    static float FlatDistance(Vector3 a, Vector3 b)
    {
        a.y = 0f;
        b.y = 0f;
        return Vector3.Distance(a, b);
    }

    static void Place(GameObject blob, Vector3 position)
    {
        var body = blob.GetComponent<Rigidbody>();
        body.position = position;
        body.rotation = Quaternion.LookRotation(Vector3.right);
        body.linearVelocity = Vector3.zero;
        blob.transform.SetPositionAndRotation(position, body.rotation);
    }

    [UnityTearDown]
    public IEnumerator ExitScene()
    {
        Time.captureDeltaTime = 0;
        yield return new ExitPlayMode();
    }
}
