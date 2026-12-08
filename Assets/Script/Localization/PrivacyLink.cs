using UnityEngine;

// Баптаулардағы "Құпиялылық саясаты" батырмасы: браузерде саясат бетін ашады.
public class PrivacyLink : MonoBehaviour
{
    public const string Url = "https://akzholnurtai-hub.github.io/Jump-High/privacy-policy.html";

    public void Open()
    {
        Application.OpenURL(Url);
    }
}
