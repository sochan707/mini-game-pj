using System.Collections;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

// One Easy bot in the real scene: slow to walk, never dives, waits before it pushes.
public class EasyCrownBotTests
{
    [UnityTest]
    public IEnumerator BotWalksSlowlyToTheFreeCrown()
    {
        yield return new EnterPlayMode();
        EditorSceneManager.LoadSceneInPlayMode(
            "Assets/Scenes/Crownrush.unity", new LoadSceneParameters(LoadSceneMode.Single));
        yield return null;
        PlayerMovement bot = OneBot();
        var body = bot.GetComponent<Rigidbody>();
        var crown = Object.FindFirstObjectByType<Crown>();

        float fastest = 0f;
        for (float end = Time.time + 10f; crown.Holder == null && Time.time < end;)
        {
            yield return null;
            Vector3 speed = body.linearVelocity;
            speed.y = 0f;
            fastest = Mathf.Max(fastest, speed.magnitude);
            Assert.IsFalse(bot.IsDiving(), "dived at the crown");
        }

        Assert.AreSame(bot.GetComponent<CrownHolder>(), crown.Holder, "the bot never got the crown");
        Assert.Greater(fastest, 3f);
        Assert.Less(fastest, 5f, "too fast");

        // with the crown on it is slower still, so it can be caught. The 2 s boost runs out first
        for (float wait = Time.time + 2.5f; Time.time < wait;) yield return null;
        fastest = 0f;
        float onSand = 0f;
        for (float end = Time.time + 3f; Time.time < end;)
        {
            yield return null;
            // a jump over a low thing keeps full speed, so only steady walking counts
            onSand = bot.IsGrounded() ? onSand + Time.deltaTime : 0f;
            if (onSand > 0.3f)
            {
                Vector3 speed = body.linearVelocity;
                speed.y = 0f;
                fastest = Mathf.Max(fastest, speed.magnitude);
            }
        }
        Assert.Greater(fastest, 2f, "did not run away");
        Assert.Less(fastest, 4f, "too fast with the crown");
    }

    [UnityTest]
    public IEnumerator BotChasesTheWearerAndWaitsBeforePushing()
    {
        yield return new EnterPlayMode();
        EditorSceneManager.LoadSceneInPlayMode(
            "Assets/Scenes/Crownrush.unity", new LoadSceneParameters(LoadSceneMode.Single));
        yield return null;
        PlayerMovement bot = OneBot();
        var player = GameObject.Find("Player");
        var movement = player.GetComponent<PlayerMovement>();
        var rb = player.GetComponent<Rigidbody>();
        var crown = Object.FindFirstObjectByType<Crown>();

        // the player takes the crown while the bot is still waiting to start
        Place(rb, new Vector3(crown.transform.position.x, rb.position.y, crown.transform.position.z));
        for (float end = Time.time + 0.5f; crown.Holder == null && Time.time < end;) yield return null;
        Assert.AreSame(player.GetComponent<CrownHolder>(), crown.Holder);
        var botBody = bot.GetComponent<Rigidbody>();
        Place(botBody, rb.position + Vector3.left * 5f);

        float closeAt = -1f;
        for (float end = Time.time + 8f; !movement.IsKnockedDown() && Time.time < end;)
        {
            yield return null;
            Assert.IsFalse(bot.IsDiving(), "dived at the wearer");
            if (closeAt < 0f && Vector3.Distance(botBody.position, rb.position) < 2.2f)
            {
                closeAt = Time.time;
            }
        }

        Assert.IsTrue(movement.IsKnockedDown(), "the bot never pushed");
        Assert.GreaterOrEqual(closeAt, 0f, "never saw the bot get close");
        Assert.Greater(Time.time - closeAt, 0.4f, "pushed at once");
    }

    // switches off two bots and the keyboard, returns the bot that is left
    static PlayerMovement OneBot()
    {
        Time.timeScale = 1f;
        Time.captureDeltaTime = Time.fixedDeltaTime;
        GameObject.Find("Player").GetComponent<PlayerKeyboardInput>().enabled = false;
        var bots = Object.FindObjectsByType<BotMover>(FindObjectsSortMode.InstanceID);
        for (int i = 1; i < bots.Length; i++)
        {
            bots[i].gameObject.SetActive(false);
        }
        return bots[0].GetComponent<PlayerMovement>();
    }

    // moves a blob and turns it to face right, standing still
    static void Place(Rigidbody body, Vector3 position)
    {
        body.position = position;
        body.rotation = Quaternion.LookRotation(Vector3.right);
        body.linearVelocity = Vector3.zero;
        body.transform.SetPositionAndRotation(position, body.rotation);
    }

    [UnityTearDown]
    public IEnumerator ExitScene()
    {
        Time.captureDeltaTime = 0;
        yield return new ExitPlayMode();
    }
}
