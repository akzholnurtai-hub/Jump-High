using System.Collections.Generic;
using UnityEngine;
using TMPro;

// Барлық монстрларға ортақ бөлік: ойыншыны көру, қабырғаға соқпай жүру,
// ескерту түсі және бастағы күй жазуы.
// Әр монстр өз күйлерін (enum + switch) өзі басқарады.
public abstract class EnemyBase : MonoBehaviour
{
    protected const float EyeHeight = 1f;   // көз биіктігі, м
    const float BodyRadius = 0.4f;
    const float WallGap = 0.1f;

    [Header("Data")]
    [SerializeField] protected EnemyStats stats;

    [Header("Sight")]
    [SerializeField] protected LayerMask obstacleMask;   // тек Walls қабаты

    [Header("Look & debug")]
    [SerializeField] protected Renderer body;
    [SerializeField] protected Transform model;
    [SerializeField] protected Color warnColor = new Color(1f, 0.15f, 0.1f);
    [SerializeField] protected TMP_Text stateLabel;

    protected Transform player;
    protected Health playerHealth;
    protected bool seesPlayer;
    protected Vector3 home;

    public EnemyStats Stats => stats;

    float sightTimer;
    Material[] mats = new Material[0];
    Color[] baseColors = new Color[0];
    Transform cam;

    protected virtual void Awake()
    {
        GameObject p = GameObject.FindWithTag("Player");
        if (p != null)
        {
            player = p.transform;
            playerHealth = p.GetComponentInParent<Health>();
            if (playerHealth == null) playerHealth = p.GetComponentInChildren<Health>();
        }

        // түсін өзгерту үшін барлық материалдарды есте сақтаймыз
        Renderer[] rends;
        if (model != null) rends = model.GetComponentsInChildren<MeshRenderer>();
        else if (body != null) rends = new Renderer[] { body };
        else rends = new Renderer[0];

        mats = new Material[rends.Length];
        baseColors = new Color[rends.Length];
        for (int i = 0; i < rends.Length; i++)
        {
            mats[i] = rends[i].material;
            baseColors[i] = mats[i].color;
        }

        home = transform.position;
        if (Camera.main != null) cam = Camera.main.transform;

        if (stats == null)
        {
            Debug.LogError(name + ": EnemyStats is empty");
            enabled = false;
        }

#if !(UNITY_EDITOR || DEVELOPMENT_BUILD)
        if (stateLabel != null) stateLabel.gameObject.SetActive(false);
#endif
    }

    // LevelRunner монстрды жасаған соң шақырады
    public virtual void Init(EnemyStats data, List<Vector3> route)
    {
        if (data == null) return;
        stats = data;
        enabled = true;
    }

    // ---------- көру ----------

    protected void UpdateSight()
    {
        sightTimer -= Time.deltaTime;
        if (sightTimer > 0f) return;
        sightTimer = stats.sightInterval;
        seesPlayer = CanSeePlayer();
    }

    // 1) қашықтық  2) көру бұрышы  3) арада қабырға жоқ па
    protected bool CanSeePlayer()
    {
        if (player == null) return false;

        Vector3 eye = transform.position + Vector3.up * EyeHeight;
        Vector3 toPlayer = player.position + Vector3.up * EyeHeight - eye;

        if (toPlayer.magnitude > stats.viewRange) return false;

        Vector3 flat = toPlayer;
        flat.y = 0f;
        if (Vector3.Angle(transform.forward, flat) > stats.fov / 2f) return false;

        if (Physics.Raycast(eye, toPlayer.normalized, toPlayer.magnitude, obstacleMask, QueryTriggerInteraction.Ignore))
            return false;

        return true;
    }

    protected float DistanceToPlayer()
    {
        if (player == null) return Mathf.Infinity;
        return DistanceTo(player.position);
    }

    protected float DistanceTo(Vector3 p)
    {
        Vector3 d = p - transform.position;
        d.y = 0f;
        return d.magnitude;
    }

    // ---------- қозғалыс ----------

    protected void TurnTowards(Vector3 target, float degPerSec)
    {
        Vector3 d = target - transform.position;
        d.y = 0f;
        if (d.sqrMagnitude < 0.0001f) return;
        transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d), degPerSec * Time.deltaTime);
    }

    // алдында қабырға болса жүрмейді және false қайтарады
    protected bool MoveFlat(Vector3 dir, float distance)
    {
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.000001f) return false;
        dir.Normalize();

        Vector3 from = transform.position + Vector3.up * EyeHeight;
        if (Physics.SphereCast(from, BodyRadius, dir, out _, distance + WallGap, obstacleMask, QueryTriggerInteraction.Ignore))
            return false;

        transform.position += dir * distance;
        return true;
    }

    protected void HitPlayer()
    {
        if (playerHealth != null) playerHealth.TakeDamage(stats.damage);
    }

    // ---------- түс және жазу ----------

    protected void SetTint(Color c)
    {
        for (int i = 0; i < mats.Length; i++) mats[i].color = Color.Lerp(baseColors[i], c, 0.75f);
    }

    protected void ResetTint()
    {
        for (int i = 0; i < mats.Length; i++) mats[i].color = baseColors[i];
    }

    protected void SetWarning(bool on)
    {
        if (on) SetTint(warnColor);
        else ResetTint();
    }

    // шабуыл алдындағы ескерту дыбысы
    protected void PlayWarn()
    {
        AudioManager.PlayAt(Sfx.EnemyWindUp, transform.position);
    }

    protected void ShowState(string s)
    {
        if (stateLabel != null) stateLabel.text = s;
    }

    // EnemyHealth монстр өлгенде шақырады
    public void Die()
    {
        enabled = false;
        SetTint(Color.black);
        if (stateLabel != null) stateLabel.gameObject.SetActive(false);
    }

    protected virtual void LateUpdate()
    {
        // жазу әрқашан камераға қарайды
        if (stateLabel != null && cam != null)
            stateLabel.transform.rotation = cam.rotation;

        if (player != null)
            Debug.DrawLine(transform.position + Vector3.up * EyeHeight, player.position + Vector3.up * EyeHeight,
                           seesPlayer ? Color.green : Color.red);
    }

    protected virtual void OnDrawGizmosSelected()
    {
        if (stats == null) return;
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, stats.viewRange);

        if (stats.fov >= 360f) return;
        Vector3 eye = transform.position + Vector3.up * EyeHeight;
        Gizmos.color = Color.cyan;
        Gizmos.DrawRay(eye, Quaternion.Euler(0f, -stats.fov / 2f, 0f) * transform.forward * stats.viewRange);
        Gizmos.DrawRay(eye, Quaternion.Euler(0f, stats.fov / 2f, 0f) * transform.forward * stats.viewRange);
    }
}
