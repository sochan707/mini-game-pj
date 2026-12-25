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

    [UnityTearDown]
    public IEnumerator ExitScene()
    {
        Time.captureDeltaTime = 0;
        yield return new ExitPlayMode();
    }
}
