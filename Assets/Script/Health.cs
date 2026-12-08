using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// Ойыншының жүректері (HP), соққыдан кейінгі жыпылықтау және өлу.
public class Health : MonoBehaviour
{
    public int hp;
    public int MaxHp => P.maxHp;

    static PlayerStats P => GameConfig.Get().player;

    bool invincible;
    bool dead;
    Renderer[] renderers;
    HUD hud;
    Vector3 startPos;

    void Start()
    {
        hp = MaxHp;
        startPos = transform.position;
        renderers = GetComponentsInChildren<Renderer>();
        hud = FindAnyObjectByType<HUD>();
        UpdateHearts();
    }

    void Update()
    {
        // картадан құлап кетсе - өлім
        LevelData level = LevelRunner.CurrentLevel;
        if (!dead && level != null && transform.position.y < level.killHeight)
            Die();
    }

    public void TakeDamage(int dmg)
    {
        if (invincible) return;

        hp = Mathf.Max(hp - dmg, 0);
        AudioManager.Play(Sfx.Hurt);
        UpdateHearts();

        if (hp == 0)
        {
            Die();
            return;
        }

        Juice.Play(FxEvent.PlayerHurt, transform.position + Vector3.up);
        StartCoroutine(Invincibility());
    }

    public void Heal(int amount)
    {
        hp = Mathf.Min(hp + amount, MaxHp);
        AudioManager.Play(Sfx.Heal);
        UpdateHearts();
    }

    void UpdateHearts()
    {
        if (hud != null) hud.SetHearts(hp);
    }

    // соққыдан кейін біраз уақыт зақым алмайды және жыпылықтайды
    IEnumerator Invincibility()
    {
        invincible = true;
        float step = P.blinkInterval > 0f ? P.blinkInterval : P.invincibleTime;
        bool visible = true;

        for (float t = 0f; t < P.invincibleTime; t += step)
        {
            visible = !visible;
            SetVisible(visible);
            yield return new WaitForSeconds(step);
        }

        SetVisible(true);
        invincible = false;
    }

    void SetVisible(bool v)
    {
        foreach (Renderer r in renderers)
            if (r != null) r.enabled = v;
    }

    // уақыт біткенде Movement шақырады
    public void Kill()
    {
        Die();
    }

    void Die()
    {
        if (dead) return;
        dead = true;
        SaveSystem.AddDeath();
        AudioManager.Play(Sfx.Lose);

        // өлу панелі болса - сонда (жарнама көріп тірілуге болады), болмаса деңгей қайта басталады
        if (DeathScreen.Instance != null) DeathScreen.Instance.Show(this);
        else SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    // Rewarded жарнамадан кейін DeathScreen шақырады: толық жүректер және біраз уақыт қорғаныс
    public void Revive()
    {
        dead = false;
        hp = MaxHp;
        UpdateHearts();

        // картадан құлаған болса - бастапқы орынға қайтарамыз
        LevelData level = LevelRunner.CurrentLevel;
        if (level != null && transform.position.y < level.killHeight + 1f)
        {
            Rigidbody rb = GetComponent<Rigidbody>();
            if (rb != null) rb.linearVelocity = Vector3.zero;
            transform.position = startPos;
        }

        Movement m = GetComponent<Movement>();
        if (m != null) m.Revive();

        StopAllCoroutines();
        StartCoroutine(Invincibility());
    }
}
