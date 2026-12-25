using System.Collections;
using NUnit.Framework;
using TMPro;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class CrownTests
{
    [UnityTest]
    public IEnumerator PickupDropAndRespawn()
    {
        yield return new EnterPlayMode();
        EditorSceneManager.LoadSceneInPlayMode(
            "Assets/Scenes/Crownrush.unity", new LoadSceneParameters(LoadSceneMode.Single));
        yield return null;

        // the bots would take the crown first, so they sit this test out
        var bots = Object.FindObjectsByType<CrownRushBot>(FindObjectsSortMode.None);
        for (int i = 0; i < bots.Length; i++)
        {
            bots[i].gameObject.SetActive(false);
        }

        // One physics step per rendered frame makes contact and knock timing repeatable.
        Time.timeScale = 1f;
        Time.captureDeltaTime = Time.fixedDeltaTime;
        var player = GameObject.Find("Player").GetComponent<CrownHolder>();
        var dummy = System.Array.Find(SceneManager.GetActiveScene().GetRootGameObjects(),
            go => go.name == "Crown Test Dummy");
        Assert.IsNotNull(dummy);
        Assert.IsFalse(dummy.activeSelf);
        dummy.SetActive(true);
        Assert.IsFalse(dummy.GetComponent<PlayerKeyboardInput>().enabled);
        var rival = dummy.GetComponent<CrownHolder>();
        player.GetComponent<PlayerKeyboardInput>().enabled = false;
        var movement = player.GetComponent<PlayerMovement>();
        var rb = player.GetComponent<Rigidbody>();
        var crown = Object.FindFirstObjectByType<Crown>();
        var center = crown.transform.position;
        var island = GameObject.Find("Island").transform.position;
        Assert.AreEqual(island.x, center.x, 0.001f);
        Assert.AreEqual(island.z, center.z, 0.001f);
        var visual = crown.transform.GetChild(0);
        var start = visual.position;
        var rotation = visual.rotation;
        var timer = player.GetComponentInChildren<TextMeshPro>();

        for (float end = Time.time + 0.6f; Time.time < end;) yield return null;
        Assert.IsNull(crown.Holder);
        Assert.AreNotEqual(start.y, visual.position.y);
        Assert.AreNotEqual(rotation, visual.rotation);
        Assert.AreEqual(0, player.HoldingTime);
        Assert.AreEqual("0.0s", timer.text);

        movement.SetMoveInput(center - player.transform.position);
        for (float end = Time.time + 1f; !player.HasCrown && Time.time < end;) yield return null;
        Assert.AreSame(player, crown.Holder);
        Assert.IsFalse(crown.GetComponent<SphereCollider>().enabled);
        Assert.AreEqual(player.Body.TransformPoint(Vector3.up), crown.transform.position);

        // bumping the wearer no longer takes the crown
        movement.SetMoveInput(dummy.transform.position - player.transform.position);
        for (float end = Time.time + 1.5f; Time.time < end;) yield return null;
        Assert.AreSame(player, crown.Holder);
        Assert.AreEqual(0, rival.HoldingTime);
        movement.SetMoveInput(Vector3.zero);
        dummy.SetActive(false);

        // a knock drops it on the sand near the wearer
        var serialized = new UnityEditor.SerializedObject(movement);
        serialized.FindProperty("ignoreHitsWhileDown").boolValue = true;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        float knockedAt = Time.time;
        movement.Knockback(Vector3.left, 9f, 0.6f);
        yield return null;
        yield return null;
        Assert.IsNull(crown.Holder);
        Assert.IsTrue(crown.GetComponent<SphereCollider>().enabled);
        Assert.Greater(Vector3.Distance(center, crown.transform.position), 0.5f);
        float score = player.HoldingTime;
        Assert.Greater(score, 0);

        // a knocked blob cannot take it, even lying right on it
        rb.position = new Vector3(crown.transform.position.x, rb.position.y, crown.transform.position.z);
        rb.linearVelocity = Vector3.zero;
        for (float end = Time.time + 0.2f; Time.time < end;) yield return null;
        Assert.IsNull(crown.Holder);
        Assert.AreEqual(score, player.HoldingTime);

        // a second hit while down is ignored, so it gets up on time and takes it without moving
        for (float end = knockedAt + 0.5f; Time.time < end;) yield return null;
        movement.Knockback(Vector3.left, 9f, 0.6f);
        for (float end = knockedAt + 1.3f; Time.time < end;) yield return null;
        Assert.IsFalse(movement.IsKnockedDown());
        Assert.AreSame(player, crown.Holder);
        for (float end = Time.time + 0.3f; Time.time < end;) yield return null;
        Assert.Greater(player.HoldingTime, score);

        // just back on its feet it is still safe, a second later it is not
        movement.Knockback(Vector3.left, 9f, 0.6f);
        yield return null;
        Assert.IsFalse(movement.IsKnockedDown());
        Assert.AreSame(player, crown.Holder);
        for (float end = knockedAt + 2.3f; Time.time < end;) yield return null;
        movement.Knockback(Vector3.left, 9f, 0.6f);
        yield return null;
        yield return null;
        Assert.IsTrue(movement.IsKnockedDown());
        Assert.IsNull(crown.Holder);
        for (float end = Time.time + 1.2f; Time.time < end;) yield return null;
        rb.position = new Vector3(crown.transform.position.x, rb.position.y, crown.transform.position.z);
        rb.linearVelocity = Vector3.zero;
        for (float end = Time.time + 0.3f; Time.time < end;) yield return null;
        Assert.AreSame(player, crown.Holder);

        // Drop the current holder below the water line, then wait for the real respawn.
        rb.position = new Vector3(50, -3, 0);
        for (float end = Time.time + 0.3f; !movement.IsDead() && Time.time < end;) yield return null;
        Assert.IsTrue(movement.IsDead());
        Assert.IsNull(crown.Holder);
        Assert.AreEqual(center, crown.transform.position);
        Assert.IsTrue(crown.GetComponent<SphereCollider>().enabled);
        float beforeRespawn = player.HoldingTime;
        float drownedAt = Time.time;
        while (Time.time < drownedAt + 2.85f) yield return null;
        Assert.IsTrue(movement.IsDead());
        while (Time.time < drownedAt + 3.15f) yield return null;
        Assert.IsFalse(movement.IsDead());
        Assert.AreEqual(beforeRespawn, player.HoldingTime);
        Assert.Less(Vector3.Distance(rb.position, new Vector3(7, 5.21f, 3.65f)), 1f);
        Assert.IsTrue(timer.enabled);
    }

    [UnityTest]
    public IEnumerator OnlyTheCrownGivesSpeedBoost()
    {
        yield return new EnterPlayMode();
        EditorSceneManager.LoadSceneInPlayMode(
            "Assets/Scenes/Crownrush.unity", new LoadSceneParameters(LoadSceneMode.Single));
        yield return null;

        var bots = Object.FindObjectsByType<CrownRushBot>(FindObjectsSortMode.None);
        for (int i = 0; i < bots.Length; i++)
        {
            bots[i].gameObject.SetActive(false);
        }

        Time.timeScale = 1f;
        Time.captureDeltaTime = Time.fixedDeltaTime;
        var player = GameObject.Find("Player");
        var dummy = System.Array.Find(SceneManager.GetActiveScene().GetRootGameObjects(),
            go => go.name == "Crown Test Dummy");
        dummy.SetActive(true);
        player.GetComponent<PlayerKeyboardInput>().enabled = false;
        var movement = player.GetComponent<PlayerMovement>();
        var push = player.GetComponent<PlayerPush>();
        var rb = player.GetComponent<Rigidbody>();
        var victim = dummy.GetComponent<PlayerMovement>();
        var victimBody = dummy.GetComponent<Rigidbody>();
        var serialized = new UnityEditor.SerializedObject(victim);
        serialized.FindProperty("ignoreHitsWhileDown").boolValue = true;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        var crown = Object.FindFirstObjectByType<Crown>();
        var center = crown.transform.position;
        for (float end = Time.time + 0.6f; Time.time < end;) yield return null;
        Vector3 away = rb.position - center;
        away.y = 0f;
        away.Normalize();

        // normal speed before anything happens
        movement.SetMoveInput(away);
        for (float end = Time.time + 0.5f; Time.time < end;) yield return null;
        Assert.AreEqual(6f, FlatSpeed(rb), 0.2f);

        // picking up the crown makes us faster
        movement.SetMoveInput(center - rb.position);
        for (float end = Time.time + 2f; crown.Holder == null && Time.time < end;) yield return null;
        Assert.IsNotNull(crown.Holder);
        movement.SetMoveInput(Vector3.zero);
        for (float end = Time.time + 0.3f; Time.time < end;) yield return null;
        movement.SetMoveInput(away);
        for (float end = Time.time + 0.4f; Time.time < end;) yield return null;
        Assert.AreEqual(7.8f, FlatSpeed(rb), 0.2f);
        movement.SetMoveInput(Vector3.zero);

        // and it wears off
        for (float end = Time.time + 2f; Time.time < end;) yield return null;
        movement.SetMoveInput(away);
        for (float end = Time.time + 0.4f; Time.time < end;) yield return null;
        Assert.AreEqual(6f, FlatSpeed(rb), 0.2f);
        movement.SetMoveInput(Vector3.zero);

        Vector3 spot = victimBody.position;
        // knocking a blob over with a push gives nothing
        Place(rb, spot + Vector3.left * 2.2f);
        for (float end = Time.time + 0.1f; Time.time < end;) yield return null;
        push.TryPush();
        Assert.IsTrue(victim.IsKnockedDown());
        movement.SetMoveInput(Vector3.left);
        for (float end = Time.time + 0.5f; Time.time < end;) yield return null;
        Assert.AreEqual(6f, FlatSpeed(rb), 0.2f);
        movement.SetMoveInput(Vector3.zero);

        // neither does a dive
        for (float end = Time.time + 3f; Time.time < end;) yield return null;
        Place(victimBody, spot);
        Place(rb, spot + Vector3.left * 3f);
        for (float end = Time.time + 0.1f; Time.time < end;) yield return null;
        movement.PressDive();
        for (float end = Time.time + 0.6f; !victim.IsKnockedDown() && Time.time < end;) yield return null;
        Assert.IsTrue(victim.IsKnockedDown());
        for (float end = Time.time + 1.6f; !movement.CanControl() && Time.time < end;) yield return null;
        movement.SetMoveInput(Vector3.left);
        for (float end = Time.time + 0.35f; Time.time < end;) yield return null;
        Assert.AreEqual(6f, FlatSpeed(rb), 0.2f);
    }

    static float FlatSpeed(Rigidbody body)
    {
        Vector3 velocity = body.linearVelocity;
        velocity.y = 0f;
        return velocity.magnitude;
    }

    // moves a blob and turns it to face right, standing still
    static void Place(Rigidbody body, Vector3 position)
    {
        body.position = position;
        body.rotation = Quaternion.LookRotation(Vector3.right);
        body.linearVelocity = Vector3.zero;
    }

    [UnityTearDown]
    public IEnumerator ExitScene()
    {
        Time.captureDeltaTime = 0;
        yield return new ExitPlayMode();
    }
}
