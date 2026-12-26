using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenuController : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void StartGame()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("Lobby");
    }

    public void StartTsunami()
    {
        SceneManager.LoadScene("Tsunami");
    }

    public void QuitGame()
    {
        Debug.Log("Game quited");
        Application.Quit();
    }
}
