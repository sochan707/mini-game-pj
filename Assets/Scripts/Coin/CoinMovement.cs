using UnityEngine;

// Bob and spin the visual only, keeping the pickup trigger still.
public class CoinMovement : MonoBehaviour
{
    [SerializeField] private Transform visual;
    [SerializeField] private float bobHeight = 0.15f;
    [SerializeField] private float bobSpeed = 2f;
    [SerializeField] private float spinSpeed = 90f;

    private Vector3 startingLocalPosition;
    private Quaternion startingLocalRotation;

    void Awake()
    {
        startingLocalPosition = visual.localPosition;
        startingLocalRotation = visual.localRotation;
    }

    void Update()
    {
        float offset = Mathf.Sin(Time.time * bobSpeed) * bobHeight;
        visual.localPosition = startingLocalPosition + Vector3.up * offset;
        visual.Rotate(Vector3.up, spinSpeed * Time.deltaTime);
    }

    void OnDisable()
    {
        if (visual != null)
        {
            visual.SetLocalPositionAndRotation(startingLocalPosition, startingLocalRotation);
        }
    }
}
