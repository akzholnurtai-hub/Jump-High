using UnityEngine;

// Spitter мен Босстың отты шары. Ойыншыға тисе зақым береді, қабырғаға тисе жойылады.
public class Fireball : Hazard
{
    [System.NonSerialized] public float speed;

    protected override int Damage => Items.fireballDamage;
    protected override float LifeTime => Items.fireballLifetime;

    Rigidbody rb;
    float radius;

    protected override void Start()
    {
        base.Start();
        if (speed <= 0f) speed = Items.fireballSpeed;

        rb = GetComponent<Rigidbody>();
        rb.useGravity = false;
        rb.linearVelocity = transform.forward * speed;

        SphereCollider sc = GetComponent<SphereCollider>();
        radius = sc != null ? sc.radius * transform.lossyScale.x : 0f;
    }

    // шар жылдам болғандықтан жұқа қабырғадан өтіп кетпеуі үшін алдын тексереміз
    void FixedUpdate()
    {
        if (rb == null) return;

        Vector3 v = rb.linearVelocity;
        float dist = v.magnitude * Time.fixedDeltaTime;
        if (dist <= 0f) return;

        RaycastHit[] hits = Physics.RaycastAll(transform.position, v.normalized, dist + radius,
                                               Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        foreach (RaycastHit h in hits)
        {
            if (IsBlocking(h.collider))
            {
                Destroy(gameObject);
                return;
            }
        }
    }

    protected override void OnTriggerEnter(Collider other)
    {
        base.OnTriggerEnter(other);
        if (this != null && IsBlocking(other)) Destroy(gameObject);
    }

    // қабырға ма? (ойыншы, монстр, босс, басқа қауіп және астындағы еден емес)
    bool IsBlocking(Collider c)
    {
        if (c.isTrigger) return false;
        if (c.CompareTag("Player") || c.GetComponentInParent<Health>() != null) return false;
        if (c.GetComponentInParent<Boss>() != null) return false;
        if (c.GetComponentInParent<EnemyBase>() != null) return false;
        if (c.GetComponentInParent<Hazard>() != null) return false;
        return c.bounds.max.y > transform.position.y;
    }
}
