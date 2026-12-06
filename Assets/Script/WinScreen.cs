using UnityEngine;
using UnityEngine.SceneManagement;

// Жеңіс экранындағы мәзірге қайту батырмасы.
public class WinScreen : MonoBehaviour
{
    public void GoToMenu()
    {
        SceneManager.LoadScene(GameConfig.Get().menuScene);
    }
}
