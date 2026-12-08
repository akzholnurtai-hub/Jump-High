using System.Collections;
using UnityEngine;
using UnityEngine.Pool;

// Ойыншының қаруы. Үш түрі бар: Single (бір оқ), Spread (желпуіш), Burst (қатарынан).
// Оқтар ObjectPool-дан алынады: әр атқанда Instantiate/Destroy жоқ, сондықтан GC Alloc жоқ.
public class Shooter : MonoBehaviour
{
    public enum Pattern { Single, Spread, Burst }

    public GameObject bulletPrefab;

    static PlayerStats P => GameConfig.Get().player;

    float nextShot;
    ObjectPool<Bullet> pool;
    Transform poolRoot;

    void Start()
    {
        if (!P.useBulletPool || bulletPrefab == null) return;

        poolRoot = new GameObject("[Bullet Pool]").transform;
        pool = new ObjectPool<Bullet>(
            createFunc: CreateBullet,
            actionOnGet: b => b.gameObject.SetActive(true),
            actionOnRelease: b => b.gameObject.SetActive(false),
            actionOnDestroy: b => { if (b != null) Destroy(b.gameObject); },
            collectionCheck: false,
            defaultCapacity: P.poolPrewarm,
            maxSize: 100);

        // деңгей басында оқтарды алдын ала жасаймыз - ойын кезінде тоқтап қалмас үшін
        Bullet[] warm = new Bullet[P.poolPrewarm];
        for (int i = 0; i < warm.Length; i++) warm[i] = pool.Get();
        foreach (Bullet b in warm) pool.Release(b);
    }

    void OnDestroy()
    {
        pool?.Clear();
        if (poolRoot != null) Destroy(poolRoot.gameObject);
    }

    Bullet CreateBullet()
    {
        GameObject go = Instantiate(bulletPrefab, poolRoot);
        go.SetActive(false);
        Bullet b = go.GetComponent<Bullet>();
        b.SetPool(pool);
        return b;
    }

    public void Shoot(Vector3 dir)
    {
        // ату арасындағы үзіліс
        if (Time.time < nextShot) return;
        nextShot = Time.time + P.fireCooldown;

        if (P.firePattern == Pattern.Single)
        {
            Spawn(dir);
            AudioManager.Play(Sfx.Shoot);
        }
        else if (P.firePattern == Pattern.Spread)
        {
            float start = -P.spreadAngle * (P.spreadCount - 1) / 2f;
            for (int i = 0; i < P.spreadCount; i++)
                Spawn(Quaternion.Euler(0f, start + P.spreadAngle * i, 0f) * dir);
            AudioManager.Play(Sfx.Shoot);
        }
        else
        {
            StartCoroutine(Burst());
        }
    }

    IEnumerator Burst()
    {
        for (int i = 0; i < P.burstCount; i++)
        {
            Spawn(transform.forward);
            AudioManager.Play(Sfx.Shoot);
            yield return new WaitForSeconds(P.burstDelay);
        }
    }

    void Spawn(Vector3 dir)
    {
        // оқ ойыншының ішінде пайда болмауы үшін сәл алдына шығарамыз
        Vector3 pos = transform.position + dir * 0.8f;
        Quaternion rot = Quaternion.LookRotation(dir);
        Juice.Play(FxEvent.Muzzle, pos + Vector3.up * 0.1f, rot);

        // пул бар болса - пулдан, жоқ болса (салыстыру үшін) - ескіше Instantiate
        Bullet b = pool != null ? pool.Get() : Instantiate(bulletPrefab).GetComponent<Bullet>();
        if (b != null) b.Fire(pos, rot, P.bulletSpeed, P.bulletLifetime);
    }
}
