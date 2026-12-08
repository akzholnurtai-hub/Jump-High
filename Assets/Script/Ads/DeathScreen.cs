using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

// Ойыншы өлгенде шығатын панель:
//   "Жарнама көріп тірілу" (Rewarded) - толық жүректермен сол жерден жалғастыру, деңгейге бір рет.
//   "Қайта бастау" және "Мәзір".
public class DeathScreen : MonoBehaviour
{
    public GameObject panel;
    public Button reviveButton;
    public TMPro.TMP_Text reviveLabel;

    public static DeathScreen Instance { get; private set; }

    Health health;
    bool reviveUsed;
    bool rewardEarned;
    bool adClosed;

    void Awake()
    {
        Instance = this;
        if (panel != null) panel.SetActive(false);
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // Health.Die шақырады
    public void Show(Health h)
    {
        health = h;
        Time.timeScale = 0f;
        AudioManager.SetPaused(true);
        panel.SetActive(true);
        RefreshRevive();
    }

    void Update()
    {
        // жарнама кейін жүктелсе батырма өзі белсенді болады
        if (panel != null && panel.activeSelf) RefreshRevive();
    }

    void RefreshRevive()
    {
        bool can = !reviveUsed && AdsManager.RewardedReady;
        if (reviveButton != null) reviveButton.interactable = can;
        if (reviveLabel != null)
            reviveLabel.text = reviveUsed ? Loc.T("death.revive_used")
                             : can ? Loc.T("death.revive")
                             : Loc.T("death.ad_loading");
    }

    // "Жарнама көріп тірілу" батырмасы
    public void WatchAdToRevive()
    {
        if (reviveUsed) return;
        rewardEarned = false;
        adClosed = false;
        AdsManager.ShowRewarded(OnReward, OnAdClosed);
    }

    // Rewarded жарнаманың reward callback-і: сыйлыққа құқық тек осы жерде пайда болады
    void OnReward()
    {
        rewardEarned = true;
        reviveUsed = true;
        if (adClosed) Revive();
    }

    // жарнама жабылды. Соңына дейін көрмесе - тірілмейді, панель қала береді
    void OnAdClosed()
    {
        adClosed = true;
        if (rewardEarned) Revive();
    }

    void Revive()
    {
        if (!panel.activeSelf) return;
        panel.SetActive(false);
        Time.timeScale = 1f;
        AudioManager.SetPaused(false);
        if (health != null) health.Revive();
    }

    public void Restart()
    {
        Time.timeScale = 1f;
        AudioManager.SetPaused(false);
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void GoToMenu()
    {
        Time.timeScale = 1f;
        AudioManager.SetPaused(false);
        SaveSystem.Save();
        SceneManager.LoadScene(GameConfig.Get().menuScene);
    }
}
