using System.Collections.Generic;
using UnityEngine;
using TMPro;

// Түс таңдау тізімі (Red / Blue / Green) сияқты Dropdown-ның нұсқаларын аударады.
[RequireComponent(typeof(TMP_Dropdown))]
public class LocalizedDropdown : MonoBehaviour
{
    public List<string> keys = new List<string>();

    TMP_Dropdown dropdown;

    void Awake()
    {
        dropdown = GetComponent<TMP_Dropdown>();
    }

    void OnEnable()
    {
        Loc.Changed += Refresh;
        Refresh();
    }

    void OnDisable()
    {
        Loc.Changed -= Refresh;
    }

    void Refresh()
    {
        for (int i = 0; i < keys.Count && i < dropdown.options.Count; i++)
            dropdown.options[i].text = Loc.T(keys[i]);
        dropdown.RefreshShownValue();
    }
}
