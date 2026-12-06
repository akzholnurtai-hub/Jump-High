using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

// Басты мәзір мен Win сахнасының батырмалары.
public class MenuButtons : MonoBehaviour
{
    public GameObject mainMenuPanel;
    public GameObject settingsPanel;
    public GameObject helpPanel;

    [Header("Level select")]
    public GameObject levelSelectPanel;
    public GameObject confirmPanel;
    public Slider volumeSlider;

    void Start()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;

        ShowOnly(mainMenuPanel);
        if (confirmPanel != null) confirmPanel.SetActive(false);

        if (volumeSlider != null) volumeSlider.SetValueWithoutNotify(SaveSystem.Settings.musicVolume);
    }

    // тек бір панельді көрсетеміз
    void ShowOnly(GameObject panel)
    {
        GameObject[] panels = { mainMenuPanel, settingsPanel, helpPanel, levelSelectPanel };
        foreach (GameObject p in panels)
            if (p != null) p.SetActive(p == panel);
    }

    public void SetVolume(float value)
    {
        SaveSystem.Settings.musicVolume = value;
        SaveSystem.SettingsChanged();
    }

    public void Play()
    {
        if (levelSelectPanel != null)
        {
            ShowOnly(levelSelectPanel);
            return;
        }

        // деңгей таңдау жоқ болса - соңғы ойнаған деңгейден жалғастырамыз
        GameConfig cfg = GameConfig.Get();
        LevelData last = cfg.FindByNumber(SaveSystem.Data.lastLevel);
        if (last != null && SaveSystem.IsUnlocked(last.levelNumber)) LevelRunner.Load(last);
        else LevelRunner.Load(cfg.FirstLevel);
    }

    public void CloseLevelSelect() { ShowOnly(mainMenuPanel); }
    public void Settings() { ShowOnly(settingsPanel); }
    public void Back() { ShowOnly(mainMenuPanel); }
    public void OpenHelp() { ShowOnly(helpPanel); }
    public void CloseHelp() { ShowOnly(mainMenuPanel); }

    // прогресті өшіру (алдымен сұрайды)
    public void AskReset()
    {
        if (confirmPanel != null) confirmPanel.SetActive(true);
    }

    public void ConfirmReset()
    {
        SaveSystem.ResetProgress();
        if (confirmPanel != null) confirmPanel.SetActive(false);
    }

    public void CancelReset()
    {
        if (confirmPanel != null) confirmPanel.SetActive(false);
    }

    public void Quit()
    {
        SaveSystem.Save();
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    public void GoToMenu()
    {
        SceneManager.LoadScene(GameConfig.Get().menuScene);
    }
}
