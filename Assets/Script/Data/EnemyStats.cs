using UnityEngine;

// Барлық монстрларға ортақ сандар. Әр түр өз сандарын қосады.
public abstract class EnemyStats : ScriptableObject
{
    [Header("Type")]
    public string displayName;
    public GameObject prefab;

    [Header("Body")]
    public int maxHp;
    [Tooltip("hearts taken from the player per hit")] public int damage;
    [Tooltip("score for a kill")] public int killScore;

    [Header("Sight")]
    [Tooltip("m")] public float viewRange;
    [Tooltip("degrees, whole cone (360 = sees all around)")] public float fov;
    [Tooltip("s between sight checks")] public float sightInterval;

    [Header("Turn")]
    [Tooltip("deg/s while walking")] public float turnSpeed;
    [Tooltip("deg/s while aiming / winding up")] public float aimTurnSpeed;
}
