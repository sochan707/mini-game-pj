using System.Collections;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class CrownrushShoreTests
{
    [UnityTest]
    public IEnumerator WalkOffSandWithCrown()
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
        Time.timeScale = 1f;
        Time.captureDeltaTime = Time.fixedDeltaTime;

        var player = GameObject.Find("Player");
        player.GetComponent<PlayerKeyboardInput>().enabled = false;
        var movement = player.GetComponent<PlayerMovement>();
        var rb = player.GetComponent<Rigidbody>();
        var crown = Object.FindFirstObjectByType<Crown>();
        var center = crown.transform.position;
        var spawn = rb.position;
        movement.SetMoveInput(center - rb.position);
        for (float end = Time.time + 2f; !crown.Holder && Time.time < end;) yield return null;
        Assert.AreSame(player.GetComponent<CrownHolder>(), crown.Holder);

        // Walk north across a mixed tile. Its sand ends around z = 20 and water ends at 25.
        movement.SetMoveInput(Vector3.forward);
        for (float end = Time.time + 5f; rb.position.z < 19f && Time.time < end;) yield return null;
        Assert.GreaterOrEqual(rb.position.z, 19f);
        Assert.IsTrue(movement.IsGrounded());
        Assert.IsFalse(movement.IsDead());

        // Stop steering over water so a solid water mesh cannot pass this test.
        for (float end = Time.time + 1f; rb.position.z < 21f && !movement.IsDead() && Time.time < end;) yield return null;
        movement.SetMoveInput(Vector3.zero);
        for (float end = Time.time + 1.5f; !movement.IsDead() && Time.time < end;)
        {
            Assert.IsNotNull(crown.Holder);
            yield return null;
        }
        Debug.Log("Drowning position " + rb.position);
        Assert.IsTrue(movement.IsDead(), "Player stood on the water at " + rb.position);
        Assert.Less(rb.position.z, 25f);
        // The capsule center crosses the water at y = 2, with one step of fall velocity.
        Assert.AreEqual(2f, rb.position.y, 0.35f);
        Assert.IsNull(crown.Holder);
        Assert.AreEqual(center, crown.transform.position);
        for (float end = Time.time + 3.2f; movement.IsDead() && Time.time < end;) yield return null;
        Assert.IsFalse(movement.IsDead());
        Assert.Less(Vector3.Distance(spawn, rb.position), 0.2f);
    }

    [UnityTearDown]
    public IEnumerator ExitScene()
    {
        Time.captureDeltaTime = 0;
        yield return new ExitPlayMode();
    }
}
