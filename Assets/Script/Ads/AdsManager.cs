using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using GoogleMobileAds.Api;

// AdMob жарнамасы. Тек Google-дың ТЕСТ ID-лері (нағыз ID тест кезінде қолданылмайды).
// Ережелер:
//   Banner       - тек мәзірлерде (MainMenu, Win), деңгейде жасырын.
//   Interstitial - тек деңгейлер арасында, екі көрсетудің арасы кемінде 3 минут.
//   Rewarded     - сыйлық тек OnUserEarnedReward (Show callback) ішінде беріледі.
public static class AdsManager
{
    // Google-дың ресми тест ID-лері: https://developers.google.com/admob/android/test-ads
    public const string BannerId = "ca-app-pub-3940256099942544/6300978111";
    public const string InterstitialId = "ca-app-pub-3940256099942544/1033173712";
    public const string RewardedId = "ca-app-pub-3940256099942544/5224354917";

    public const float InterstitialGap = 180f;   // секунд (3 минут)

    static bool started;
    static BannerView banner;
    static bool bannerWanted;
    static InterstitialAd interstitial;
    static RewardedAd rewarded;
    static float lastInterstitial = -InterstitialGap;

    // жарнама экранда тұрғанда true (PauseMenu пауза панелін ашпауы үшін)
    public static bool ShowingAd { get; private set; }

    public static bool RewardedReady => rewarded != null && rewarded.CanShowAd();

    // редакторда Play қайта басылғанда тазалау
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        started = false;
        banner = null;
        interstitial = null;
        rewarded = null;
        ShowingAd = false;
        lastInterstitial = -InterstitialGap;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (started) return;
        started = true;

        // AdMob жауаптары Unity-дің негізгі ағынында келсін (UI-ды қауіпсіз өзгерту үшін)
        MobileAds.RaiseAdEventsOnUnityMainThread = true;
        MobileAds.Initialize(status =>
        {
            Debug.Log("[Ads] AdMob ready");
            LoadInterstitial();
            LoadRewarded();
            UpdateBanner(SceneManager.GetActiveScene().name);
        });

        SceneManager.sceneLoaded += (scene, mode) => UpdateBanner(scene.name);
    }

    // ---------- Banner: тек мәзірлерде ----------

    static void UpdateBanner(string sceneName)
    {
        GameConfig cfg = GameConfig.Get();
        bannerWanted = cfg != null && (sceneName == cfg.menuScene || sceneName == cfg.winScene);

        if (!bannerWanted)
        {
            if (banner != null) banner.Hide();
            return;
        }

        if (banner == null)
        {
            banner = new BannerView(BannerId, AdSize.Banner, AdPosition.Bottom);
            banner.OnBannerAdLoadFailed += e => Debug.Log("[Ads] Banner failed: " + e.GetMessage());
            banner.LoadAd(new AdRequest());
        }
        banner.Show();
    }

    // ---------- Interstitial: деңгейлер арасында ----------

    static void LoadInterstitial()
    {
        if (interstitial != null)
        {
            interstitial.Destroy();
            interstitial = null;
        }

        InterstitialAd.Load(InterstitialId, new AdRequest(), (ad, error) =>
        {
            if (error != null || ad == null)
            {
                Debug.Log("[Ads] Interstitial failed to load: " + error);
                return;
            }
            interstitial = ad;
        });
    }

    // деңгей біткенде LevelRunner шақырады. then - жарнамадан кейін (немесе жарнама болмаса бірден)
    public static void ShowInterstitial(Action then)
    {
        bool timeOk = Time.realtimeSinceStartup - lastInterstitial >= InterstitialGap;
        if (!timeOk || interstitial == null || !interstitial.CanShowAd())
        {
            then?.Invoke();
            return;
        }

        InterstitialAd ad = interstitial;
        bool done = false;
        void Finish()
        {
            if (done) return;
            done = true;
            ShowingAd = false;
            LoadInterstitial();          // келесі жолға жаңасын жүктейміз
            then?.Invoke();
        }

        ad.OnAdFullScreenContentClosed += Finish;
        ad.OnAdFullScreenContentFailed += e => Finish();

        lastInterstitial = Time.realtimeSinceStartup;
        ShowingAd = true;
        ad.Show();
    }

    // ---------- Rewarded: сыйлық тек reward callback-те ----------

    static void LoadRewarded()
    {
        if (rewarded != null)
        {
            rewarded.Destroy();
            rewarded = null;
        }

        RewardedAd.Load(RewardedId, new AdRequest(), (ad, error) =>
        {
            if (error != null || ad == null)
            {
                Debug.Log("[Ads] Rewarded failed to load: " + error);
                return;
            }
            rewarded = ad;
        });
    }

    // onReward - ойыншы жарнаманы соңына дейін көргенде ҒАНА шақырылады.
    // onClosed - жарнама жабылғанда (сыйлық берілсе де, берілмесе де).
    public static bool ShowRewarded(Action onReward, Action onClosed)
    {
        if (!RewardedReady) return false;

        RewardedAd ad = rewarded;
        bool closed = false;
        void Close()
        {
            if (closed) return;
            closed = true;
            ShowingAd = false;
            LoadRewarded();
            onClosed?.Invoke();
        }

        ad.OnAdFullScreenContentClosed += Close;
        ad.OnAdFullScreenContentFailed += e => Close();

        ShowingAd = true;
        ad.Show(reward =>
        {
            // OnUserEarnedReward: осы жерде ғана сыйлық береміз
            Debug.Log("[Ads] Reward earned: " + reward.Amount + " " + reward.Type);
            onReward?.Invoke();
        });
        return true;
    }
}
