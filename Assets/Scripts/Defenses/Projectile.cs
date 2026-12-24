using System.Collections.Generic;
using UnityEngine;

// Projectile: Arrow, bolt or boulder that flies to its target and deals damage.
public class Projectile : MonoBehaviour
{
    [Header("Flight")]
    public float speed = 26f;

    // 0 flies in a straight line.
    public float arcHeight = 0f;

    // True re-aims at the enemy every frame.
    public bool homing = false;

    [Header("Damage")]
    // These three are overwritten by the tower that fires the shot.
    public float damage = 9f;
    public float splashRadius = 0f;
    public bool piercesArmour = false;

    [Header("Looks")]
    // Optional.
    public GameObject impactPrefab;

    // Gives up and removes itself after this long, so a shot can never hang around forever.
    public float maxLifetime = 5f;

    private Enemy target;
    private Vector3 startPosition;
    private Vector3 targetPosition;
    private float travelled = 0f;
    private float totalDistance = 0f;
    private float age = 0f;
    private bool isFlying = false;

    // Optional.
    public AudioClip impactSound;
    public float impactVolume = 0.6f;

    // Reused for splash so an explosion does not allocate a new list every time.
    private static List<Enemy> splashHits = new List<Enemy>();

    // Called by the tower right after Instantiate.
    public void Launch(Enemy enemy, Vector3 from)
    {
        target = enemy;
        startPosition = from;

        // Remember where the enemy is now.
        targetPosition = enemy != null ? enemy.AimPoint() : from + Vector3.forward;

        totalDistance = Vector3.Distance(startPosition, targetPosition);
        travelled = 0f;
        isFlying = true;

        transform.position = startPosition;
    }

    void Update()
    {
        if (!isFlying)
        {
            return;
        }

        age = age + Time.deltaTime;
        if (age >= maxLifetime)
        {
            Destroy(gameObject);
            return;
        }

        // A homing shot keeps asking where the enemy is.
        if (homing && target != null)
        {
            targetPosition = target.AimPoint();
            totalDistance = Vector3.Distance(startPosition, targetPosition);
        }

        travelled = travelled + speed * Time.deltaTime;

        if (totalDistance < 0.0001f || travelled >= totalDistance)
        {
            Arrive();
            return;
        }

        float t = travelled / totalDistance;

        Vector3 flat = Vector3.Lerp(startPosition, targetPosition, t);

        // 4 * t * (1 - t) is 0 at both ends and 1 in the middle.
        if (arcHeight > 0.01f)
        {
            flat.y = flat.y + arcHeight * 4f * t * (1f - t);
        }

        // Point the model the way it is travelling before moving it.
        Vector3 step = flat - transform.position;
        if (step.sqrMagnitude > 0.000001f)
        {
            transform.rotation = Quaternion.LookRotation(step);
        }

        transform.position = flat;
    }

    void Arrive()
    {
        isFlying = false;

        Vector3 landing = targetPosition;

        if (splashRadius > 0.01f)
        {
            // Hurt everything standing near the landing point, including the enemy aimed at.
            EnemyRegistry.GetInRadius(landing, splashRadius, splashHits);

            for (int i = 0; i < splashHits.Count; i++)
            {
                if (splashHits[i] != null)
                {
                    splashHits[i].TakeDamage(damage, piercesArmour);
                }
            }
        }
        else if (target != null)
        {
            // A single-target shot does nothing if its enemy died on the way.
            target.TakeDamage(damage, piercesArmour);
        }

        if (impactPrefab != null)
        {
            Instantiate(impactPrefab, landing, Quaternion.identity);
        }

        // Only the heavy shots carry an impact sound.
        GameAudio.Play(impactSound, impactVolume);

        Destroy(gameObject);
    }
}
