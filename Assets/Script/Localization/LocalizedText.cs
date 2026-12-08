using UnityEngine;
using UnityEngine.UI;
using TMPro;

// UI мәтініне қосылады: кілт бойынша мәтінді қояды және тіл ауысқанда жаңартады.
// TextMeshPro мен ескі UI Text екеуімен де жұмыс істейді.
public class LocalizedText : MonoBehaviour
{
    public string key;

    TMP_Text tmp;
    Text legacy;

    void Awake()
    {
        tmp = GetComponent<TMP_Text>();
        legacy = GetComponent<Text>();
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

    public void SetKey(string newKey)
    {
        key = newKey;
        Refresh();
    }

    void Refresh()
    {
        string s = Loc.T(key);
        if (tmp != null) tmp.text = s;
        if (legacy != null) legacy.text = s;
    }
}
