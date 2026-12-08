using UnityEngine;
using UnityEngine.UI;

// Баптаулардағы үш батырма: Қазақша / Русский / English.
// Таңдалған тілдің батырмасы ерекшеленіп тұрады.
public class LanguageButtons : MonoBehaviour
{
    public Button kazakh;
    public Button russian;
    public Button english;
    public Color selected = new Color(1f, 0.55f, 0.1f);
    public Color normal = Color.white;

    void OnEnable()
    {
        Loc.Changed += Refresh;
        Refresh();
    }

    void OnDisable()
    {
        Loc.Changed -= Refresh;
    }

    public void SetKazakh() { Loc.Set(Loc.Lang.kk); }
    public void SetRussian() { Loc.Set(Loc.Lang.ru); }
    public void SetEnglish() { Loc.Set(Loc.Lang.en); }

    void Refresh()
    {
        Paint(kazakh, Loc.Current == Loc.Lang.kk);
        Paint(russian, Loc.Current == Loc.Lang.ru);
        Paint(english, Loc.Current == Loc.Lang.en);
    }

    void Paint(Button b, bool on)
    {
        if (b == null) return;
        Image img = b.GetComponent<Image>();
        if (img != null) img.color = on ? selected : normal;
    }
}
