using UnityEngine;
using UnityEngine.Pool;

// Ойыншының оғы. Shooter оны пулдан алып Fire() шақырады.
// Тигенде немесе уақыты біткенде Despawn(): пул болса - пулға қайтады, болмаса - жойылады.
public class Bullet : MonoBehaviour
{
    IObjectPool<Bullet> pool;
    Rigidbody rb;
    TrailRenderer[] trails;
    float dieAt;
    bool flying;

    // ұшып жүр ме (пулда жатқан оқ ешкімге зақым бермейді)
    public bool Flying => flying;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.useGravity = false;
        trails = GetComponentsInChildren<TrailRenderer>(true);
    }

    public void SetPool(IObjectPool<Bullet> p)
    {
        pool = p;
    }

    public void Fire(Vector3 position, Quaternion rotation, float speed, float lifeTime)
    {
        transform.SetPositionAndRotation(position, rotation);
        rb.position = position;
        rb.rotation = rotation;
        rb.linearVelocity = rotation * Vector3.forward * speed;

        // қайта қолданылған оқтың ескі ізі қалмауы үшін
        foreach (TrailRenderer t in trails) t.Clear();

        dieAt = Time.time + lifeTime;
        flying = true;
    }

    void Update()
    {
        if (flying && Time.time >= dieAt) Despawn();
    }

    // монстрға тигенде EnemyHealth / Boss шақырады
    public void Despawn()
    {
        if (!flying) return;          // бір оқты екі рет қайтармау үшін
        flying = false;
        rb.linearVelocity = Vector3.zero;

        if (pool != null) pool.Release(this);
        else Destroy(gameObject);
    }
}
