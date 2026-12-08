using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Баптаулардағы дыбыс слайдері (Music немесе SFX). Жанында децибелді көрсетеді.
[RequireComponent(typeof(Slider))]
public class VolumeSlider : MonoBehaviour
{
    public enum Channel { Music, SFX }

    public Channel channel;
    public TMP_Text label;

    Slider slider;
    float lastPreview;

    void Awake()
    {
        slider = GetComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.wholeNumbers = false;
    }

    void Start()
    {
        Show();
        slider.onValueChanged.AddListener(Changed);
        SaveSystem.Changed += Show;
        Loc.Changed += Show;
    }

    void OnDestroy()
    {
        SaveSystem.Changed -= Show;
        Loc.Changed -= Show;
    }

    float Saved()
    {
        if (channel == Channel.Music) return SaveSystem.Settings.musicVolume;
        return SaveSystem.Settings.sfxVolume;
    }

    void Show()
    {
        slider.SetValueWithoutNotify(Saved());
        ShowLabel(Saved());
    }

    void Changed(float value)
    {
        if (channel == Channel.Music) SaveSystem.Settings.musicVolume = value;
        else SaveSystem.Settings.sfxVolume = value;

        SaveSystem.SettingsChanged();
        ShowLabel(value);

        // SFX слайдерін жылжытқанда дыбысты тыңдап көру
        if (channel == Channel.SFX && Time.unscaledTime - lastPreview > 0.2f)
        {
            lastPreview = Time.unscaledTime;
            AudioManager.PlayUI(Sfx.Pickup);
        }
    }

    void ShowLabel(float value)
    {
        if (label == null) return;

        string title = Loc.T(channel == Channel.Music ? "sound.music" : "sound.sfx");
        float db = AudioManager.ToDb(value);
        if (db <= AudioManager.MinDb) label.text = title + "   " + Loc.T("sound.off");
        else label.text = title + "   " + db.ToString("0") + " dB";
    }
}
