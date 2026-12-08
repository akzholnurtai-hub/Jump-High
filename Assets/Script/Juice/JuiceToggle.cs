using UnityEngine;
using TMPro;

// Пауза мәзіріндегі "Effects: ON / OFF" батырмасы.
public class JuiceToggle : MonoBehaviour
{
    public TMP_Text label;

    void OnEnable()
    {
        Juice.Changed += Refresh;
        Loc.Changed += Refresh;
        Refresh();
    }

    void OnDisable()
    {
        Juice.Changed -= Refresh;
        Loc.Changed -= Refresh;
    }

    public void Toggle() { Juice.Toggle(); }

    void Refresh()
    {
        if (label != null) label.text = Loc.T(Juice.Enabled ? "fx.on" : "fx.off");
    }
}
