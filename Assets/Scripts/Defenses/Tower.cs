using System.Collections;
using UnityEngine;

// Tower: Picks the enemy in range that is furthest along the path, turns to face it and fires projectiles.
public class Tower : MonoBehaviour
{
    [Header("Shown to the player")]
    public string displayName = "Tower";

    // What this tower costs to build.
    public int goldCost = 70;

    [Header("Shooting")]
    public float damage = 9f;

    // How far this tower reaches, measured flat along the ground from the tower's base.
    public float range = 11f;

    // Shots per second.
    public float shotsPerSecond = 1.1f;

    // 0 means the shot only hurts what it hits.
    public float splashRadius = 0f;

    // True ignores enemy armour completely.
    public bool piercesArmour = false;

    [Header("Parts")]
    // The thing that gets thrown.
    public Projectile projectilePrefab;

    // Empty child the shot starts from, so arrows leave the figure's hands and not the floor.
    public Transform firePoint;

    // What turns to face the target:
    public Transform turretTransform;

    // Optional.
    public Animator animator;

    // Only used when there is no animator.
    public float recoilDegrees = 0f;

    // Optional.
    public AudioClip shootSound;

    // Deliberately low by default:
    public float shootVolume = 0.35f;

    // Counts down to the next shot.
    private float cooldown = 0f;
    private bool isRecoiling = false;

    void Update()
    {
        // Winds down whether or not anything is in range.
        if (cooldown > 0f)
        {
            cooldown = cooldown - Time.deltaTime;
        }

        Enemy target = EnemyRegistry.FindFurthestAlongPath(transform.position, range);

        if (target == null)
        {
            return;
        }

        AimAt(target);

        if (cooldown <= 0f)
        {
            Fire(target);

            // Guard against a zero in the Inspector turning into a divide by zero.
            if (shotsPerSecond > 0.01f)
            {
                cooldown = 1f / shotsPerSecond;
            }
            else
            {
                cooldown = 1f;
            }
        }
    }

    // Turns the figure to face the enemy.
    void AimAt(Enemy target)
    {
        if (turretTransform == null)
        {
            return;
        }

        Vector3 heading = target.transform.position - turretTransform.position;
        heading.y = 0f;

        if (heading.sqrMagnitude > 0.0001f)
        {
            turretTransform.rotation = Quaternion.LookRotation(heading);
        }
    }

    void Fire(Enemy target)
    {
        if (projectilePrefab == null)
        {
            Debug.LogWarning(name + " has no Projectile Prefab assigned, so it cannot shoot.");
            return;
        }

        // Fall back to the tower's own position if nobody set a fire point.
        Vector3 from = firePoint != null ? firePoint.position : transform.position;

        Projectile shot = Instantiate(projectilePrefab, from, Quaternion.identity);

        // The tower owns the numbers, the projectile just carries them to the target.
        shot.damage = damage;
        shot.splashRadius = splashRadius;
        shot.piercesArmour = piercesArmour;
        shot.Launch(target, from);

        // Each tower carries its own shot sound on its prefab, the same way it carries its own projectile.
        GameAudio.Play(shootSound, shootVolume);

        if (animator != null)
        {
            animator.SetTrigger("Shoot");
        }
        else if (recoilDegrees > 0.01f && !isRecoiling)
        {
            StartCoroutine(Recoil());
        }
    }

    // Tips the turret back and lets it settle, for the tower that has no figure to animate.
    IEnumerator Recoil()
    {
        if (turretTransform == null)
        {
            yield break;
        }

        isRecoiling = true;

        float duration = 0.25f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed = elapsed + Time.deltaTime;

            float t = elapsed / duration;

            // Ramps up over the first half and back down over the second.
            float kick = Mathf.Sin(t * Mathf.PI);

            turretTransform.localRotation = Quaternion.Euler(-recoilDegrees * kick, 0f, 0f);

            yield return null;
        }

        turretTransform.localRotation = Quaternion.identity;
        isRecoiling = false;
    }

    // Draws this tower's reach in the Scene view.
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;

        // A flat ring reads better than a sphere for a range measured along the ground.
        int steps = 48;
        Vector3 previous = transform.position + new Vector3(range, 0f, 0f);

        for (int i = 1; i <= steps; i++)
        {
            float angle = (float)i / steps * Mathf.PI * 2f;
            Vector3 next = transform.position + new Vector3(Mathf.Cos(angle) * range, 0f, Mathf.Sin(angle) * range);

            Gizmos.DrawLine(previous, next);
            previous = next;
        }
    }
}
