using UnityEngine;

// Shoves whoever is standing right in front of us. PlayerKeyboardInput calls TryPush() on E.
// This script only finds the target. The target's own PlayerMovement does the flying.
[RequireComponent(typeof(PlayerMovement))]
public class PlayerPush : MonoBehaviour
{
    [SerializeField] float pushForce = 9f;
    [SerializeField] float pushStun = 0.6f;
    [SerializeField] float range = 0.9f;      // how far in front of us the hit sphere is
    [SerializeField] float radius = 0.6f;     // size of the hit sphere
    [SerializeField] float cooldown = 0.8f;

    PlayerMovement movement;
    PlayerAnimator playerAnimator;
    float nextPushTime;

    void Awake()
    {
        movement = GetComponent<PlayerMovement>();
        playerAnimator = GetComponent<PlayerAnimator>();
    }

    // Public so a bot can call it too.
    public void TryPush()
    {
        if (Time.time < nextPushTime || !movement.CanControl())
        {
            return;
        }
        nextPushTime = Time.time + cooldown;

        if (playerAnimator != null)
        {
            playerAnimator.PlayPush();
        }

        Collider[] hits = Physics.OverlapSphere(GetPushCenter(), radius);
        foreach (Collider hit in hits)
        {
            PlayerMovement target = hit.GetComponentInParent<PlayerMovement>();
            if (target == null || target == movement)
            {
                continue; // not a player, or ourselves
            }
            target.Knockback(target.transform.position - transform.position, pushForce, pushStun);
        }
    }

    // 1 = ready, 0 = just used. Read by CooldownUI.
    public float GetPushReady()
    {
        if (cooldown <= 0f)
        {
            return 1f;
        }
        return 1f - Mathf.Clamp01((nextPushTime - Time.time) / cooldown);
    }

    Vector3 GetPushCenter()
    {
        return transform.position + transform.forward * range;
    }

    // Shows the hit sphere in the Scene view when the player is selected.
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(GetPushCenter(), radius);
    }
}
