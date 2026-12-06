using UnityEngine;

// Улы шалшық: ішінде тұрғанда зақым береді.
[RequireComponent(typeof(Collider))]
public class ToxicZone : MonoBehaviour
{
    void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    void OnTriggerStay(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        Health h = other.GetComponentInParent<Health>();
        if (h != null) h.TakeDamage(GameConfig.Get().items.trapDamage);
    }
}
