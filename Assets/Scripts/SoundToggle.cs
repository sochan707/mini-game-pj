using UnityEngine;
using UnityEngine.UI;

public class SoundToggle : MonoBehaviour
{
    [SerializeField] private Image icon;
    [SerializeField] private Sprite soundOn;
    [SerializeField] private Sprite soundOff;

    private void OnEnable()
    {
        UpdateIcon();
    }

    public void ToggleSound()
    {
        AudioListener.volume = AudioListener.volume == 0f ? 1f : 0f;
        UpdateIcon();
    }

    private void UpdateIcon()
    {
        icon.sprite = AudioListener.volume == 0f ? soundOff : soundOn;
    }
}