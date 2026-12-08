using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Пауза мәзірі (Esc немесе батырма).
public class PauseMenu : MonoBehaviour
{
    public GameObject pausePanel;

    bool paused;

    void Awake()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        if (pausePanel != null) pausePanel.SetActive(false);
    }

    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (paused) Resume();
            else Pause();
        }
    }

    void OnApplicationPause(bool appPaused)
    {
        // жарнама ашылғанда да қолданба "паузаға" кетеді - ол кезде пауза мәзірін ашпаймыз
        if (appPaused && !paused && !AdsManager.ShowingAd && Time.timeScale > 0f) Pause();
    }

    public void Pause()
    {
        paused = true;
        Time.timeScale = 0f;
        AudioListener.pause = true;          // ойын дыбыстары тоқтайды
        AudioManager.SetPaused(true);        // музыка тынышталады
        pausePanel.SetActive(true);
    }

    public void Resume()
    {
        paused = false;
        Time.timeScale = 1f;
        AudioListener.pause = false;
        AudioManager.SetPaused(false);
        pausePanel.SetActive(false);
    }

    public void Restart()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void GoToMenu()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        SaveSystem.Save();
        SceneManager.LoadScene(GameConfig.Get().menuScene);
    }
}
