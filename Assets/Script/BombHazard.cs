using UnityEngine;

// Бомба: құлайды, біраз күтеді, сосын жарылады.
public class BombHazard : Hazard
{
    public GameObject explosionPrefab;
    public AudioClip explodeClip;

    bool armed;

    protected override int Damage => Items.bombDamage;
    protected override float LifeTime => Items.pickupLifetime;

    protected override void OnCollisionEnter(Collision c)
    {
        // ойыншының үстіне түссе - бірден зақым
        if (c.gameObject.CompareTag("Player"))
        {
            base.OnCollisionEnter(c);
            PlayFx();
            return;
        }

        // жерге түссе - таймер қосылады
        if (!armed)
        {
            armed = true;
            Invoke(nameof(Explode), Items.bombFuse);
        }
    }

    void Explode()
    {
        if (Items.bombBlastRadius > 0f)
        {
            foreach (Collider col in Physics.OverlapSphere(transform.position, Items.bombBlastRadius))
            {
                if (!col.CompareTag("Player")) continue;
                Health h = col.GetComponentInParent<Health>();
                if (h != null)
                {
                    h.TakeDamage(Items.bombBlastDamage);
                    break;
                }
            }
        }
        PlayFx();
        Destroy(gameObject);
    }

    void PlayFx()
    {
        if (explosionPrefab != null)
        {
            GameObject fx = Instantiate(explosionPrefab, transform.position, Quaternion.identity);
            Destroy(fx, 3f);
        }
        if (explodeClip != null) AudioManager.PlayClipAt(explodeClip, transform.position);
    }
}
