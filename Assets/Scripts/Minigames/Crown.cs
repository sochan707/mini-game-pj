using UnityEngine;

[RequireComponent(typeof(SphereCollider), typeof(CoinMovement))]
public class Crown : MonoBehaviour
{
    [SerializeField] float stealCooldown = 1f;

    SphereCollider pickup;
    CoinMovement floatAndSpin;
    Vector3 spawnPosition;
    Quaternion spawnRotation;
    Vector3 spawnScale;

    public CrownHolder Holder { get; private set; }

    void Awake()
    {
        pickup = GetComponent<SphereCollider>();
        floatAndSpin = GetComponent<CoinMovement>();
        spawnPosition = transform.position;
        spawnRotation = transform.rotation;
        spawnScale = transform.localScale;
    }

    void OnTriggerEnter(Collider other)
    {
        CrownHolder player = other.GetComponentInParent<CrownHolder>();
        if (Holder != null || player == null || !player.CanHold)
        {
            return;
        }

        pickup.enabled = false;
        floatAndSpin.enabled = false;
        Holder = player;
    }

    public void Steal(CrownHolder next)
    {
        // The former holder also gets a collision callback for this same touch.
        Holder.StartStealCooldown(stealCooldown);
        Holder = next;
    }

    void LateUpdate()
    {
        if (pickup.enabled)
        {
            return;
        }

        if (Holder == null || !Holder.CanHold)
        {
            Holder = null;
            transform.SetPositionAndRotation(spawnPosition, spawnRotation);
            transform.localScale = spawnScale;
            floatAndSpin.enabled = true;
            pickup.enabled = true;
            return;
        }

        // Follow the animated blob, including its lean, without parenting the pickup to its Rigidbody.
        Transform body = Holder.Body;
        transform.SetPositionAndRotation(body.TransformPoint(Vector3.up), body.rotation);
        transform.localScale = Vector3.one * (0.4f * body.lossyScale.y);
    }
}
