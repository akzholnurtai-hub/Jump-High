using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// Patroller (Ghoul): Patrol -> Chase -> Attack
// Нүктелер бойымен жүреді, ойыншыны көрсе қуады, жақындаса соғады.
[RequireComponent(typeof(NavMeshAgent))]
public class PatrollerAI : EnemyBase
{
    enum State { Patrol, Chase, Attack }

    const float RepathTime = 0.2f;
    const float WaypointReach = 0.4f;

    [Header("Patroller")]
    [SerializeField] Transform[] points;

    PatrollerStats S => (PatrollerStats)stats;
    readonly List<Vector3> route = new List<Vector3>();

    State state;
    float timer;
    int point;
    bool struck;
    float repath;
    Vector3 lastSeen;
    NavMeshAgent agent;

    protected override void Awake()
    {
        base.Awake();
        if (stats == null) return;

        agent = GetComponent<NavMeshAgent>();
        agent.speed = S.patrolSpeed;
        agent.angularSpeed = S.turnSpeed;
        agent.stoppingDistance = WaypointReach / 4f;

        if (points != null)
            foreach (Transform p in points)
                if (p != null) route.Add(p.position);

        SetState(State.Patrol);
    }

    // нүктелер LevelData-дан келеді
    public override void Init(EnemyStats data, List<Vector3> waypoints)
    {
        base.Init(data, waypoints);
        if (stats == null) return;

        if (agent == null) agent = GetComponent<NavMeshAgent>();
        if (waypoints != null && waypoints.Count > 0)
        {
            route.Clear();
            route.AddRange(waypoints);
        }
        agent.angularSpeed = S.turnSpeed;
        SetState(State.Patrol);
    }

    void Update()
    {
        timer += Time.deltaTime;
        UpdateSight();

        switch (state)
        {
            case State.Patrol:
                Patrol();
                if (seesPlayer) SetState(State.Chase);
                break;

            case State.Chase:
                if (seesPlayer)
                {
                    timer = 0f;
                    lastSeen = player.position;
                }
                GoTo(lastSeen, S.chaseSpeed);

                if (seesPlayer && DistanceToPlayer() < S.attackRange) SetState(State.Attack);
                else if (timer > S.loseTime) SetState(State.Patrol);
                break;

            case State.Attack:
                // windUp уақыты ойыншыға бұрылады (қызыл түс - ескерту), сосын соғады
                if (timer < S.windUp)
                {
                    TurnTowards(player.position, S.aimTurnSpeed);
                }
                else if (!struck)
                {
                    struck = true;
                    ResetTint();
                    if (DistanceToPlayer() <= S.hitRange) HitPlayer();
                }

                if (timer >= S.windUp + S.recovery) SetState(State.Chase);
                break;
        }
    }

    void SetState(State next)
    {
        state = next;
        timer = 0f;
        struck = false;
        repath = 0f;
        ShowState(next.ToString());
        SetWarning(next == State.Attack);

        if (next == State.Attack)
        {
            Stop();
            PlayWarn();
        }
        if (next == State.Chase && player != null) lastSeen = player.position;
        if (next == State.Patrol) point = NearestPoint();
    }

    void Patrol()
    {
        if (route.Count == 0) return;

        Vector3 target = route[point];
        GoTo(target, S.patrolSpeed);

        if (DistanceTo(target) < WaypointReach)
        {
            point = (point + 1) % route.Count;
            repath = 0f;
        }
    }

    // NavMesh болса соны қолданамыз, болмаса тура жүреміз
    void GoTo(Vector3 target, float speed)
    {
        if (agent.enabled && agent.isOnNavMesh)
        {
            agent.isStopped = false;
            agent.speed = speed;

            repath -= Time.deltaTime;
            if (repath > 0f) return;
            repath = RepathTime;
            agent.SetDestination(target);
        }
        else
        {
            TurnTowards(target, S.turnSpeed);
            MoveFlat(target - transform.position, speed * Time.deltaTime);
        }
    }

    void Stop()
    {
        if (agent.enabled && agent.isOnNavMesh)
        {
            agent.isStopped = true;
            agent.ResetPath();
        }
    }

    int NearestPoint()
    {
        int best = 0;
        float bestDist = Mathf.Infinity;
        for (int k = 0; k < route.Count; k++)
        {
            float d = DistanceTo(route[k]);
            if (d < bestDist)
            {
                bestDist = d;
                best = k;
            }
        }
        return best;
    }

    protected override void OnDrawGizmosSelected()
    {
        base.OnDrawGizmosSelected();
        Gizmos.color = Color.white;
        for (int k = 0; k < route.Count; k++)
            Gizmos.DrawLine(route[k], route[(k + 1) % route.Count]);
    }
}
