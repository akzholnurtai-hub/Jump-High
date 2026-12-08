using System;
using System.Collections.Generic;

// save.json ішіне жазылатын мәліметтер
[Serializable]
public class SaveData
{
    public int version;
    public int campaign;
    public List<int> unlocked = new List<int>();          // ашық деңгейлер
    public List<LevelRecord> records = new List<LevelRecord>();
    public int bestScore;
    public int lastLevel;
    public int totalCoins;
    public int deaths;
    public SettingsData settings = new SettingsData();
}

// бір деңгейдің рекорды
[Serializable]
public class LevelRecord
{
    public int level;
    public int bestScore;
    public float bestTime;
    public int clears;
}

// ойыншының баптаулары
[Serializable]
public class SettingsData
{
    public float musicVolume;
    public float sfxVolume;
    public int audioVersion;
    public bool musicOn;
    public bool fullscreen;
    public string playerName;
    public int playerColor;
    public string language;     // "kk", "ru" немесе "en" (бос болса - телефонның тілі)

    public SettingsData Copy()
    {
        return (SettingsData)MemberwiseClone();
    }
}
