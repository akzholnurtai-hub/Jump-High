using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Батырма басылғанда шерту дыбысы шығады.
[DisallowMultipleComponent]
public class ClickSound : MonoBehaviour
{
    void Awake()
    {
        if (TryGetComponent(out Button b)) b.onClick.AddListener(Click);
        else if (TryGetComponent(out Toggle t)) t.onValueChanged.AddListener(_ => Click());
        else if (TryGetComponent(out TMP_Dropdown d)) d.onValueChanged.AddListener(_ => Click());
    }

    void Click() => AudioManager.PlayUI(Sfx.UIClick);
}
