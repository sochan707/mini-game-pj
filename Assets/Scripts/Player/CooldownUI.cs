using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Bottom right bar: one label per player move with the seconds left, like "Jump - Space | 0.0".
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

    void Awake()
    {
        playerPush = player.GetComponent<PlayerPush>();
    }

    void Update()
    {
        // nothing to show once the player is out
        if (player.IsOut())
        {
            gameObject.SetActive(false);
            return;
        }

        ShowMove(jumpText, jumpBack, "Jump - Space", player.GetJumpCooldownLeft());
        ShowMove(diveText, diveBack, "Dive - Ctrl", player.GetDiveCooldownLeft());
        ShowMove(pushText, pushBack, "Push - E", playerPush.GetPushCooldownLeft());
    }

    void ShowMove(TMP_Text text, Image back, string label, float secondsLeft)
    {
        text.text = label + " | " + secondsLeft.ToString("0.0");
        if (secondsLeft > 0f)
        {
            back.color = coolingColor;
        }
        else
        {
            back.color = readyColor;
        }
    }
}
