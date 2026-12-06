using UnityEngine;

// Айналатын кедергі. Зақымды осы объектідегі Hazard береді.
[RequireComponent(typeof(Rigidbody))]
public class Spinner : MonoBehaviour
{
    Rigidbody rb;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.isKinematic = true;
    }

    void FixedUpdate()
    {
        float degPerSec = GameConfig.Get().items.spinnerSpeed;
        rb.MoveRotation(rb.rotation * Quaternion.Euler(0f, degPerSec * Time.fixedDeltaTime, 0f));
    }
}
