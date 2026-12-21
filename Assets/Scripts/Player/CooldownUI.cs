using UnityEngine;
using UnityEngine.UI;

// Fills three round icons as the player's jump, push and dive recharge.
public class CooldownUI : MonoBehaviour
{
    [SerializeField] PlayerMovement player;
    [SerializeField] Image jumpFill;
    [SerializeField] Image pushFill;
    [SerializeField] Image diveFill;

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

        jumpFill.fillAmount = player.GetJumpReady();
        pushFill.fillAmount = playerPush.GetPushReady();
        diveFill.fillAmount = player.GetDiveReady();
    }
}
