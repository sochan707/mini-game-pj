using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Bottom right bar: "[ Jump - Space ]" when the move is ready, "[ 0.0 ]" (seconds left) while it cools down.
public class CooldownUI : MonoBehaviour
{
    [SerializeField] PlayerMovement player;
    [SerializeField] TMP_Text jumpText;
    [SerializeField] TMP_Text diveText;
    [SerializeField] TMP_Text pushText;
    [SerializeField] Image jumpBack;
    [SerializeField] Image diveBack;
    [SerializeField] Image pushBack;
    [SerializeField] Color readyColor = new Color(0.05f, 0.05f, 0.05f, 0.6f);
    [SerializeField] Color coolingColor = new Color(0.6f, 0.1f, 0.1f, 0.8f);

    PlayerPush playerPush;
    CanvasGroup canvasGroup;

    void Awake()
    {
        playerPush = player.GetComponent<PlayerPush>();
        canvasGroup = GetComponent<CanvasGroup>();
    }

    void Update()
    {
        bool isDead = player.IsDead();

        // nothing to show once the player has drowned. IsOut() would wait for the drown animation
        if (canvasGroup != null)
            canvasGroup.alpha = isDead ? 0f : 1f;

        if (isDead)
            return;

        ShowMove(jumpText, jumpBack, "Jump - Space", player.GetJumpCooldownLeft());
        ShowMove(diveText, diveBack, "Dive - Ctrl", player.GetDiveCooldownLeft());
        ShowMove(pushText, pushBack, "Push - E", playerPush.GetPushCooldownLeft());
    }

    void ShowMove(TMP_Text text, Image back, string label, float secondsLeft)
    {
        if (secondsLeft > 0f)
        {
            // cooling down: only the seconds left
            text.text = "[ " + secondsLeft.ToString("0.0") + " ]";
            back.color = coolingColor;
        }
        else
        {
            text.text = "[ " + label + " ]";
            back.color = readyColor;
        }
    }
}
