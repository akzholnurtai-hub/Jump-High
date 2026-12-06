using UnityEngine;

// Spitter оғына қосылады: қабырғаға тисе оқ жойылады.
public class ShotStopper : MonoBehaviour
{
    public LayerMask walls;

    void OnTriggerEnter(Collider other)
    {
        if ((walls.value & (1 << other.gameObject.layer)) != 0)
            Destroy(gameObject);
    }
}
