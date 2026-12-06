using System;
using UnityEngine;
using UnityEngine.Audio;

// Ойындағы барлық дыбыс түрлері
public enum Sfx { Jump, Hurt, Pickup, Heal, Shoot, EnemyWindUp, BossWindUp, EnemyHit, EnemyDeath, UIClick, Win, Lose }

// Барлық дыбыс файлдары мен баптаулары. Resources/SoundLibrary.asset
[CreateAssetMenu(fileName = "SoundLibrary", menuName = "Jump High/Sound Library")]
public class SoundLibrary : ScriptableObject
{
    public AudioMixer mixer;

    [Header("Music")]
    public AudioClip menuMusic;
    public AudioClip levelMusic;
    public float crossfadeTime = 1f;
    public float pauseFadeTime = 0.3f;

    [Header("3D sounds")]
    [Range(0f, 1f)] public float spatialBlend = 0.7f;
    public float minDistance = 6f;
    public float maxDistance = 40f;

    [Header("Sound events")]
    public SoundEvent jump = new SoundEvent();
    public SoundEvent hurt = new SoundEvent();
    public SoundEvent pickup = new SoundEvent();
    public SoundEvent heal = new SoundEvent();
    public SoundEvent shoot = new SoundEvent();
    public SoundEvent enemyWindUp = new SoundEvent();
    public SoundEvent bossWindUp = new SoundEvent();
    public SoundEvent enemyHit = new SoundEvent();
    public SoundEvent enemyDeath = new SoundEvent();
    public SoundEvent uiClick = new SoundEvent();
    public SoundEvent win = new SoundEvent();
    public SoundEvent lose = new SoundEvent();

    public SoundEvent Get(Sfx s)
    {
        switch (s)
        {
            case Sfx.Jump: return jump;
            case Sfx.Hurt: return hurt;
            case Sfx.Pickup: return pickup;
            case Sfx.Heal: return heal;
            case Sfx.Shoot: return shoot;
            case Sfx.EnemyWindUp: return enemyWindUp;
            case Sfx.BossWindUp: return bossWindUp;
            case Sfx.EnemyHit: return enemyHit;
            case Sfx.EnemyDeath: return enemyDeath;
            case Sfx.UIClick: return uiClick;
            case Sfx.Win: return win;
            case Sfx.Lose: return lose;
        }
        return null;
    }
}

// Бір дыбыс: бірнеше нұсқа + кездейсоқ биіктік (бірдей естілмеуі үшін)
[Serializable]
public class SoundEvent
{
    public AudioClip[] clips = new AudioClip[0];
    [Range(0f, 1f)] public float volume = 1f;
    public float minPitch = 0.92f;
    public float maxPitch = 1.08f;

    [NonSerialized] int last = -1;

    // кездейсоқ клип, бірақ қатарынан екі рет бірдей емес
    public AudioClip Pick()
    {
        if (clips == null || clips.Length == 0) return null;
        if (clips.Length == 1) return clips[0];

        int i = UnityEngine.Random.Range(0, clips.Length);
        if (i == last) i = (i + 1) % clips.Length;
        last = i;
        return clips[i];
    }

    public float RandomPitch()
    {
        return UnityEngine.Random.Range(minPitch, maxPitch);
    }
}
