using UnityEngine;
using TMPro;

// Пауза мәзіріндегі "Effects: ON / OFF" батырмасы.
public class JuiceToggle : MonoBehaviour
{
    public TMP_Text label;

    void OnEnable()
    {
        Juice.Changed += Refresh;
        Refresh();
    }

    void OnDisable() { Juice.Changed -= Refresh; }

    public void Toggle() { Juice.Toggle(); }

    void Refresh()
    {
        if (label != null) label.text = Juice.Enabled ? "Effects: ON" : "Effects: OFF";
    }
}
