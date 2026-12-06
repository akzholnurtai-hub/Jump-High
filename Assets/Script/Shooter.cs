using System.Collections;
using UnityEngine;

// Ойыншының қаруы. Үш түрі бар: Single (бір оқ), Spread (желпуіш), Burst (қатарынан).
public class Shooter : MonoBehaviour
{
    public enum Pattern { Single, Spread, Burst }

    public GameObject bulletPrefab;

    static PlayerStats P => GameConfig.Get().player;

    float nextShot;

    public void Shoot(Vector3 dir)
    {
        // ату арасындағы үзіліс
        if (Time.time < nextShot) return;
        nextShot = Time.time + P.fireCooldown;

        if (P.firePattern == Pattern.Single)
        {
            Spawn(dir);
            AudioManager.Play(Sfx.Shoot);
        }
        else if (P.firePattern == Pattern.Spread)
        {
            float start = -P.spreadAngle * (P.spreadCount - 1) / 2f;
            for (int i = 0; i < P.spreadCount; i++)
                Spawn(Quaternion.Euler(0f, start + P.spreadAngle * i, 0f) * dir);
            AudioManager.Play(Sfx.Shoot);
        }
        else
        {
            StartCoroutine(Burst());
        }
    }

    IEnumerator Burst()
    {
        for (int i = 0; i < P.burstCount; i++)
        {
            Spawn(transform.forward);
            AudioManager.Play(Sfx.Shoot);
            yield return new WaitForSeconds(P.burstDelay);
        }
    }

    void Spawn(Vector3 dir)
    {
        // оқ ойыншының ішінде пайда болмауы үшін сәл алдына шығарамыз
        Vector3 pos = transform.position + dir * 0.8f;
        Quaternion rot = Quaternion.LookRotation(dir);

        GameObject go = Instantiate(bulletPrefab, pos, rot);
        Juice.Play(FxEvent.Muzzle, pos + Vector3.up * 0.1f, rot);

        Bullet b = go.GetComponent<Bullet>();
        if (b != null)
        {
            b.speed = P.bulletSpeed;
            b.lifeTime = P.bulletLifetime;
        }
    }
}
