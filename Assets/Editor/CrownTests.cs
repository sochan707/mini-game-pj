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
    public IEnumerator PickupStealAndRespawn()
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

        // One physics step per rendered frame makes contact and cooldown timing repeatable.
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

        movement.SetMoveInput(dummy.transform.position - player.transform.position);
        for (float end = Time.time + 1.5f; !rival.HasCrown && Time.time < end;) yield return null;
        Assert.AreSame(rival, crown.Holder);
        Assert.IsFalse(player.HasCrown);
        float score = player.HoldingTime;
        Assert.Greater(score, 0);
        string frozen = timer.text;
        Assert.AreNotEqual("0.0s", frozen);

        // Leave, then make a new contact inside the cooldown and stay pressed against the dummy.
        movement.SetMoveInput(Vector3.zero);
        rb.linearVelocity = Vector3.zero;
        rb.position = dummy.transform.position + Vector3.left * 3f;
        for (float end = Time.time + 0.1f; Time.time < end;) yield return null;
        Assert.Greater(Vector3.Distance(rb.position, dummy.transform.position), 2.1f);
        movement.SetMoveInput(Vector3.right);
        for (float end = Time.time + 0.5f; Time.time < end;) yield return null;
        Assert.Less(Vector3.Distance(rb.position, dummy.transform.position), 2.05f);
        Assert.AreSame(rival, crown.Holder);
        for (float end = Time.time + 0.7f; Time.time < end;) yield return null;
        Assert.AreSame(rival, crown.Holder);
        Assert.AreEqual(score, player.HoldingTime);
        Assert.AreEqual(frozen, timer.text);
        Assert.Greater(rival.HoldingTime, 1f);

        // Only a fresh contact after the cooldown can take it back.
        movement.SetMoveInput(Vector3.left);
        for (float end = Time.time + 0.3f; Time.time < end;) yield return null;
        Assert.Greater(Vector3.Distance(rb.position, dummy.transform.position), 2.1f);
        movement.SetMoveInput(Vector3.right);
        for (float end = Time.time + 1f; !player.HasCrown && Time.time < end;) yield return null;
        Assert.AreSame(player, crown.Holder);
        movement.SetMoveInput(Vector3.zero);
        float rivalScore = rival.HoldingTime;
        for (float end = Time.time + 0.3f; Time.time < end;) yield return null;
        Assert.Greater(player.HoldingTime, score);
        Assert.AreEqual(rivalScore, rival.HoldingTime);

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
