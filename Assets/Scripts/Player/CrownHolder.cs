using TMPro;
using UnityEngine;

// Added to each participant in Crownrush, independent of how they move.
[RequireComponent(typeof(PlayerMovement))]
public class CrownHolder : MonoBehaviour
{
    [SerializeField] Crown crown;
    [SerializeField] Transform body;
    [SerializeField] Camera timerCamera;

    PlayerMovement movement;
    TextMeshPro timer;
    double canStealAt;

    public float HoldingTime { get; private set; }
    public bool HasCrown => crown.Holder == this;
    public bool CanHold => isActiveAndEnabled && !movement.IsDead() && !movement.IsOut();
    public Transform Body => body;

    void Awake()
    {
        movement = GetComponent<PlayerMovement>();

        timer = new GameObject("Crown Time").AddComponent<TextMeshPro>();
        timer.transform.SetParent(transform, false);
        timer.rectTransform.sizeDelta = new Vector2(5f, 1f);
        timer.alignment = TextAlignmentOptions.Center;
        timer.fontSize = 5.3f;
        timer.fontStyle = FontStyles.Bold;
        timer.fontMaterial.EnableKeyword(ShaderUtilities.Keyword_Outline);
        timer.outlineColor = new Color32(30, 24, 45, 255);
        timer.outlineWidth = 0.25f;
    }

    void FixedUpdate()
    {
        if (HasCrown && CanHold)
        {
            HoldingTime += Time.fixedDeltaTime;
        }
    }

    void LateUpdate()
    {
        timer.enabled = CanHold;
        if (!timer.enabled)
        {
            return;
        }

        Camera view = timerCamera != null && timerCamera.isActiveAndEnabled ? timerCamera : Camera.main;
        if (view != null)
        {
            timer.transform.rotation = view.transform.rotation;
        }
        timer.transform.localPosition = Vector3.up * (HasCrown ? 1.95f : 1.48f);
        timer.color = HasCrown ? new Color32(255, 222, 78, 255) : Color.white;
        timer.SetText("{0:1}s", HoldingTime);
    }

    // A continuous collision never retries a steal when the cooldown expires.
    void OnCollisionEnter(Collision collision)
    {
        if (!CanHold || HasCrown || Time.fixedTimeAsDouble < canStealAt)
        {
            return;
        }

        CrownHolder other = collision.collider.GetComponentInParent<CrownHolder>();
        if (other != null && other == crown.Holder && other.CanHold)
        {
            crown.Steal(this);
        }
    }

    public void StartStealCooldown(float seconds)
    {
        canStealAt = Time.fixedTimeAsDouble + seconds;
    }
}
