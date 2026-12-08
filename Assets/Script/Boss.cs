using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

// Босс: алдымен желпуіш тәрізді отты шарлар, сосын ойыншының үстіне тас түседі.
// HP жартысынан азайса (2-фаза) жиірек шабуылдайды. Сандар BossStats ассетінде.
public class Boss : MonoBehaviour
{
    public Slider hpBar;
    public Transform player;
    public Transform firePoint;
    public GameObject fireballPrefab;
    public GameObject warningPrefab;
    public GameObject rockPrefab;
    public float groundY;
    public Animator anim;

    static BossStats S => GameConfig.Get().boss;

    int hp;
    bool dead;

    void Start()
    {
        hp = S.maxHp;
        hpBar.maxValue = S.maxHp;
        hpBar.value = hp;

        if (anim != null) anim.SetBool("Grounded", true);

        StartCoroutine(AttackLoop());
    }

    void Update()
    {
        if (dead) return;

        // ойыншыға қарап тұрады
        Vector3 look = player.position - transform.position;
        look.y = 0;
        if (look.sqrMagnitude > 0.01f)
            transform.rotation = Quaternion.LookRotation(look);
    }

    bool SecondPhase()
    {
        return hp <= S.maxHp * S.phase2At;
    }

    float Pause()
    {
        return SecondPhase() ? S.pause * S.phase2PauseScale : S.pause;
    }

    IEnumerator AttackLoop()
    {
        yield return new WaitForSeconds(S.startDelay);

        while (!dead)
        {
            yield return StartCoroutine(FanAttack());
            yield return new WaitForSeconds(Pause());

            yield return StartCoroutine(RainAttack());
            yield return new WaitForSeconds(Pause());
        }
    }

    IEnumerator FanAttack()
    {
        // алдымен ескерту дыбысы
        AudioManager.PlayAt(Sfx.BossWindUp, transform.position);
        yield return new WaitForSeconds(S.fanWarnTime);

        int count = SecondPhase() ? S.fanCountPhase2 : S.fanCount;
        float step = S.fanAngleStep;
        float start = -step * (count - 1) / 2f;

        for (int i = 0; i < count; i++)
        {
            Quaternion rot = transform.rotation * Quaternion.Euler(0, start + step * i, 0);
            GameObject go = Instantiate(fireballPrefab, firePoint.position, rot);
            Fireball fb = go.GetComponent<Fireball>();
            if (fb != null) fb.speed = S.fireballSpeed;
        }
        yield return new WaitForSeconds(S.fanRecover);
    }

    IEnumerator RainAttack()
    {
        Vector3 pos = new Vector3(player.position.x, groundY, player.position.z);

        // қызыл белгі көрсетіп, сосын тас тастаймыз
        GameObject mark = Instantiate(warningPrefab, pos, Quaternion.identity);
        AudioManager.PlayAt(Sfx.EnemyWindUp, pos);
        yield return new WaitForSeconds(S.rainWarnTime);
        Destroy(mark);

        Instantiate(rockPrefab, pos + Vector3.up * S.rockDropHeight, Quaternion.identity);
    }

    void OnTriggerEnter(Collider other)
    {
        Bullet bullet = other.GetComponent<Bullet>();
        if (dead || bullet == null || !bullet.Flying) return;

        bullet.Despawn();             // оқ пулға қайтады
        hp--;
        hpBar.value = hp;

        if (hp > 0)
        {
            AudioManager.PlayAt(Sfx.EnemyHit, transform.position);
            return;
        }

        dead = true;
        AudioManager.PlayAt(Sfx.EnemyDeath, transform.position);
        StopAllCoroutines();
        StartCoroutine(FallThenWin());
    }

    // босс шалқасынан құлайды, сосын деңгей бітеді
    IEnumerator FallThenWin()
    {
        if (anim != null) anim.enabled = false;
        foreach (Hazard h in GetComponents<Hazard>()) h.enabled = false;

        Quaternion start = transform.rotation;
        Quaternion end = Quaternion.AngleAxis(-90f, transform.right) * start;
        float fallTime = 0.8f;
        for (float t = 0f; t < fallTime; t += Time.deltaTime)
        {
            float k = t / fallTime;
            transform.rotation = Quaternion.Slerp(start, end, k * k);
            yield return null;
        }
        transform.rotation = end;
        yield return new WaitForSeconds(0.8f);

        if (LevelRunner.Current != null)
        {
            LevelRunner.Current.AddScore(S.killScore);
            LevelRunner.Current.Complete();
        }
        else
        {
            SceneManager.LoadScene(GameConfig.Get().winScene);
        }
    }
}
