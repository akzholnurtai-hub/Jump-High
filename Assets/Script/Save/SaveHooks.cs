using UnityEngine;

// Сахналар арасында тірі тұрады және керек кезде файлды сақтайды.
// Телефонда ойын фонға кеткенде (OnApplicationPause) міндетті түрде сақтаймыз.
public class SaveHooks : MonoBehaviour
{
    void Update()
    {
        // баптау өзгергеннен 0.5 с кейін жазамыз
        if (SaveSystem.IsDirty && Time.unscaledTime - SaveSystem.LastChangeTime >= 0.5f)
            SaveSystem.Save();
    }

    void OnApplicationPause(bool paused)
    {
        if (paused) SaveSystem.Save();
    }

    void OnApplicationQuit()
    {
        SaveSystem.Save();
    }
}
