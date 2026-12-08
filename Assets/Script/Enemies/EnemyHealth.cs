using System.Collections;
using UnityEngine;
using UnityEngine.AI;

// Монстрдың HP-і. Ойыншының оғы тигенде азаяды, 0 болса монстр құлап жоғалады.
public class EnemyHealth : MonoBehaviour
{
    const float BodyHeight = 1f;

    EnemyStats stats;
    int hp;
    Vector3 baseScale;
    HitFlash flash;

    void Awake()
    {
        baseScale = transform.localScale;
        flash = GetComponent<HitFlash>();
        if (flash == null) flash = gameObject.AddComponent<HitFlash>();
    }

    // Start-та аламыз, себебі LevelRunner stats-ты Awake пен Start арасында береді
    void Start()
    {
        EnemyBase enemy = GetComponent<EnemyBase>();
        if (enemy != null) stats = enemy.Stats;
        hp = stats != null ? stats.maxHp : 1;
    }

    void OnTriggerEnter(Collider other)
    {
        Bullet bullet = other.GetComponent<Bullet>();
        if (bullet == null || !bullet.Flying) return;

        Vector3 hitPoint = other.ClosestPoint(transform.position + Vector3.up * BodyHeight);
        bullet.Despawn();             // оқ пулға қайтады
        TakeHit(hitPoint, other.transform.forward);
    }

    public void TakeHit()
    {
        TakeHit(transform.position + Vector3.up * BodyHeight, -transform.forward);
    }

    public void TakeHit(Vector3 hitPoint, Vector3 bulletDir)
    {
        if (hp <= 0) return;

        hp--;
        flash.Flash();

        if (hp <= 0)
        {
            Juice.Play(FxEvent.EnemyDeath, transform.position + Vector3.up * BodyHeight);
            AudioManager.PlayAt(Sfx.EnemyDeath, transform.position);

            LevelRunner runner = LevelRunner.Current;
            if (runner != null)
            {
                if (stats != null) runner.AddScore(stats.killScore);
                runner.MonsterKilled();
            }

            StopAllCoroutines();
            StartCoroutine(FallAndDie());
            return;
        }

        // ұшқындар атқан жаққа қарай ұшады
        Quaternion back = Quaternion.identity;
        if (bulletDir.sqrMagnitude > 0.001f) back = Quaternion.LookRotation(-bulletDir);
        Juice.Play(FxEvent.EnemyHit, hitPoint, back);
        AudioManager.PlayAt(Sfx.EnemyHit, transform.position);

        StopAllCoroutines();
        StartCoroutine(Squash());
    }

    // артқа құлайды, жатады, еденге батып жоғалады
    IEnumerator FallAndDie()
    {
        EnemyBase ai = GetComponent<EnemyBase>();
        if (ai != null) ai.Die();
        foreach (EnemyAnimator a in GetComponentsInChildren<EnemyAnimator>()) a.enabled = false;
        foreach (Collider c in GetComponentsInChildren<Collider>()) c.enabled = false;
        foreach (LineRenderer l in GetComponentsInChildren<LineRenderer>()) l.enabled = false;
        if (TryGetComponent(out NavMeshAgent agent)) agent.enabled = false;
        if (TryGetComponent(out Rigidbody rb)) rb.isKinematic = true;
        transform.localScale = baseScale;

        Quaternion start = transform.rotation;
        Quaternion end = Quaternion.AngleAxis(-90f, transform.right) * start;
        float fallTime = 0.45f;
        for (float t = 0f; t < fallTime; t += Time.deltaTime)
        {
            float k = t / fallTime;
            transform.rotation = Quaternion.Slerp(start, end, k * k);
            yield return null;
        }
        transform.rotation = end;

        yield return new WaitForSeconds(1.2f);

        Vector3 from = transform.position;
        float sinkTime = 1f;
        for (float t = 0f; t < sinkTime; t += Time.deltaTime)
        {
            transform.position = from + Vector3.down * 1.2f * (t / sinkTime);
            yield return null;
        }
        Destroy(gameObject);
    }

    // оқ тигенде сәл жалпаяды
    IEnumerator Squash()
    {
        transform.localScale = Vector3.Scale(baseScale, new Vector3(1.2f, 0.8f, 1.2f));
        yield return new WaitForSeconds(0.1f);
        transform.localScale = baseScale;
    }
}
