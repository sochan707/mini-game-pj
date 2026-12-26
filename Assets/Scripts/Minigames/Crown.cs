using UnityEngine;

[RequireComponent(typeof(SphereCollider), typeof(CoinMovement))]
public class Crown : MonoBehaviour
{
    [SerializeField] float dropDistance = 3f;   // how far a knocked off crown lands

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
        TryPickUp(other);
    }

    // a blob already standing where the crown drops gets no enter call once it is back on its feet
    void OnTriggerStay(Collider other)
    {
        TryPickUp(other);
    }

    void TryPickUp(Collider other)
    {
        CrownHolder player = other.GetComponentInParent<CrownHolder>();
        if (Holder != null || player == null || !player.CanHold || player.IsKnocked())
        {
            return;
        }

        pickup.enabled = false;
        floatAndSpin.enabled = false;
        Holder = player;
        player.GetComponent<PlayerMovement>().Boost();
    }

    void LateUpdate()
    {
        if (pickup.enabled)
        {
            return;
        }

        if (Holder == null || !Holder.CanHold)
        {
            PutDown(spawnPosition);
            return;
        }

        if (Holder.IsKnocked())
        {
            PutDown(FindDropSpot(Holder.transform.position));
            return;
        }

        // Follow the animated blob, including its lean, without parenting the pickup to its Rigidbody.
        Transform body = Holder.Body;
        transform.SetPositionAndRotation(body.TransformPoint(Vector3.up), body.rotation);
        transform.localScale = Vector3.one * (0.4f * body.lossyScale.y);
    }

    // nobody wears it from here on, so anyone can pick it up
    void PutDown(Vector3 position)
    {
        Holder = null;
        transform.SetPositionAndRotation(position, spawnRotation);
        transform.localScale = spawnScale;
        floatAndSpin.enabled = true;
        pickup.enabled = true;
    }

    // a random spot on the sand near the blob that lost it, clear of tall things
    Vector3 FindDropSpot(Vector3 from)
    {
        int solidMask = ~LayerMask.GetMask("Player");

        for (int i = 0; i < 10; i++)
        {
            Vector3 direction = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward;
            Vector3 spot = from + direction * dropDistance;
            spot.y = spawnPosition.y;

            // no ground under the spot means water
            bool ground = Physics.Raycast(spot, Vector3.down, 4f, solidMask, QueryTriggerInteraction.Ignore);
            // an umbrella or a sandcastle reaches the crown's height
            bool blocked = Physics.CheckSphere(spot, 1.2f, solidMask, QueryTriggerInteraction.Ignore);
            if (ground && !blocked)
            {
                return spot;
            }
        }
        return spawnPosition;
    }
}
