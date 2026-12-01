using UnityEngine;
using TMPro;

// "Effects: ON / OFF" button in the pause menu, for the before/after video on the phone.
// (On PC the J key does the same.)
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
