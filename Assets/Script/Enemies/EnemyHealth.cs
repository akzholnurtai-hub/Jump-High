using System.Collections;
using UnityEngine;

// Player bullets (Bullet.cs, trigger collider) damage the enemy.
// Max HP and the kill score come from the enemy's EnemyStats asset.
public class EnemyHealth : MonoBehaviour
{
    // short "I got hit" squash, visual only
    const float SquashTime = 0.1f;                    // s
    static readonly Vector3 SquashScale = new Vector3(1.2f, 0.8f, 1.2f);

    const float BodyHeight = 1f;                      // m, where the death burst starts (shape, not balance)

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

    // Start, not Awake: LevelRunner gives the enemy its stats between the two.
    void Start()
    {
        EnemyBase enemy = GetComponent<EnemyBase>();
        stats = enemy != null ? enemy.Stats : null;
        hp = stats != null ? stats.maxHp : 1;
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.GetComponent<Bullet>() == null) return;
        Vector3 hitPoint = other.ClosestPoint(transform.position + Vector3.up * BodyHeight);
        Destroy(other.gameObject);
        TakeHit(hitPoint, other.transform.forward);
    }

    public void TakeHit() { TakeHit(transform.position + Vector3.up * BodyHeight, -transform.forward); }

    public void TakeHit(Vector3 hitPoint, Vector3 bulletDir)
    {
        if (hp <= 0) return;                          // already dying (two Spread bullets in one frame)
        hp--;
        flash.Flash();                                // HitFlashLit shader: white pop
        if (hp <= 0)
        {
            Juice.Play(FxEvent.EnemyDeath, transform.position + Vector3.up * BodyHeight);   // big burst, strong shake, longer stop
            AudioManager.PlayAt(Sfx.EnemyDeath, transform.position);
            if (stats != null && LevelRunner.Current != null) LevelRunner.Current.AddScore(stats.killScore);
            if (LevelRunner.Current != null) LevelRunner.Current.MonsterKilled();
            StopAllCoroutines();
            StartCoroutine(FallAndDie());
            return;
        }
        // sparks fly back towards the shooter
        Quaternion back = bulletDir.sqrMagnitude > 0.001f ? Quaternion.LookRotation(-bulletDir) : Quaternion.identity;
        Juice.Play(FxEvent.EnemyHit, hitPoint, back);
        AudioManager.PlayAt(Sfx.EnemyHit, transform.position);
        StopAllCoroutines();
        StartCoroutine(Squash());
    }

    // Shot dead: stop thinking, fall over backwards (faster and faster, like gravity),
    // lie a moment, sink into the floor, then disappear. Visual only, so the numbers stay here.
    IEnumerator FallAndDie()
    {
        const float FallTime = 0.45f, LieTime = 1.2f, SinkTime = 1f, SinkDepth = 1.2f;

        EnemyBase ai = GetComponent<EnemyBase>();
        if (ai != null) ai.Die();
        foreach (EnemyAnimator a in GetComponentsInChildren<EnemyAnimator>()) a.enabled = false;
        foreach (Collider c in GetComponentsInChildren<Collider>()) c.enabled = false;
        foreach (LineRenderer l in GetComponentsInChildren<LineRenderer>()) l.enabled = false;
        if (TryGetComponent(out UnityEngine.AI.NavMeshAgent agent)) agent.enabled = false;
        if (TryGetComponent(out Rigidbody rb)) rb.isKinematic = true;
        transform.localScale = baseScale;

        Quaternion start = transform.rotation;
        Quaternion end = Quaternion.AngleAxis(-90f, transform.right) * start;   // top goes backwards
        for (float t = 0f; t < FallTime; t += Time.deltaTime)
        {
            float k = t / FallTime;
            transform.rotation = Quaternion.Slerp(start, end, k * k);
            yield return null;
        }
        transform.rotation = end;
        yield return new WaitForSeconds(LieTime);

        Vector3 from = transform.position;
        for (float t = 0f; t < SinkTime; t += Time.deltaTime)
        {
            transform.position = from + Vector3.down * SinkDepth * (t / SinkTime);
            yield return null;
        }
        Destroy(gameObject);
    }

    IEnumerator Squash()
    {
        transform.localScale = Vector3.Scale(baseScale, SquashScale);
        yield return new WaitForSeconds(SquashTime);
        transform.localScale = baseScale;
    }
}
