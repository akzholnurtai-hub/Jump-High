using UnityEngine;

// Екі нүкте арасында жүретін платформа немесе блок.
public class Patrol : MonoBehaviour
{
    const float ArriveDistance = 0.1f;

    public Transform pointA;
    public Transform pointB;
    public float speed;

    Transform target;

    void Start()
    {
        target = pointB;
    }

    void Update()
    {
        LevelData level = LevelRunner.CurrentLevel;
        float scale = level != null ? level.moverSpeedScale : 1f;

        transform.position = Vector3.MoveTowards(transform.position, target.position, speed * scale * Time.deltaTime);

        if (Vector3.Distance(transform.position, target.position) < ArriveDistance)
        {
            if (target == pointA) target = pointB;
            else target = pointA;
        }
    }
}
