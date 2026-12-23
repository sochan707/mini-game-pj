using UnityEngine;
using UnityEngine.SceneManagement;

public class PauseMenuExit : MonoBehaviour
{

        public void ReturnToMainMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadSceneAsync("Mainmenu V2", LoadSceneMode.Single);
    } 
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
