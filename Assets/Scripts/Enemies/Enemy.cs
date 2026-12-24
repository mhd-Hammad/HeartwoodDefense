using UnityEngine;

// Enemy: An enemy that walks the path, takes damage with armour, and leaks or dies.
public class Enemy : MonoBehaviour
{
    // Which path this enemy walks. Set by WaveManager through StartWalking, read by EnemyRegistry.
    [HideInInspector] public LevelPath path;

    [Header("Movement")]
    public float moveSpeed = 2f;

    // How far sideways off the centre line an enemy may wander.
    public float lateralOffsetRange = 0.85f;

    // Each enemy walks a few percent faster or slower, so they do not move like a block.
    public float speedJitter = 0.06f;

    [Header("Model")]
    // How fast the walk clip itself travels when played at normal speed, in units per second.
    public float clipGroundSpeed = 0.7875f;

    [Header("Fighting")]
    public float maxHealth = 110f;

    // Soaks up a flat amount from every hit that does not pierce.
    public float armour = 0f;

    // Paid to the player when this enemy dies.
    public int goldReward = 10;

    // Taken off the base when this enemy reaches the finish gate.
    public int leakDamage = 4;

    // Optional.
    public GameObject leakWarningPrefab;

    // Optional.
    public GameObject goldRewardPrefab;

    // Optional.
    public AudioClip deathSound;
    public float deathVolume = 0.55f;

    [Header("Death")]
    // Optional.
    public GameObject bloodBurstPrefab;
    public GameObject bloodDecalPrefab;

    // How long to leave the body on screen.
    public float deathClipSeconds = 1f;

    // How high above the ground the blood stain sits.
    public float decalHeight = 0.06f;

    // How far along the path this enemy has walked.
    public float distanceAlongPath = 0f;

    // What is left of maxHealth.
    public float health = 0f;

    // Worked out once when the enemy spawns.
    private Animator animator;
    private CapsuleCollider body;
    private float lateralOffset = 0f;
    private float actualSpeed = 0f;
    private bool isWalking = false;
    private bool isDead = false;

    void Awake()
    {
        // The Animator is not on this object.
        animator = GetComponentInChildren<Animator>();
        body = GetComponent<CapsuleCollider>();
        health = maxHealth;
    }

    // Called by the spawner right after Instantiate.
    public void StartWalking(LevelPath levelPath, float distanceFromStart)
    {
        StartWalking(levelPath, distanceFromStart, 0f, lateralOffsetRange);
    }

    // Same, but keeps this enemy to one side of the track:
    public void StartWalking(LevelPath levelPath, float distanceFromStart, float laneCentre, float laneSpread)
    {
        path = levelPath;

        if (path == null)
        {
            Debug.LogError(name + " has no LevelPath assigned, so it cannot walk.");
            return;
        }

        distanceAlongPath = distanceFromStart;
        health = maxHealth;

        // Pick this enemy's own lane and its own pace.
        lateralOffset = laneCentre + Random.Range(-laneSpread, laneSpread);
        actualSpeed = moveSpeed * Random.Range(1f - speedJitter, 1f + speedJitter);

        if (animator != null)
        {
            // The skeleton controllers use a bool called Moving to choose between Idle and Walk.
            animator.SetBool("Moving", true);

            // Play the clip at the rate that makes the feet match the ground speed.
            if (clipGroundSpeed > 0.01f)
            {
                animator.speed = actualSpeed / clipGroundSpeed;
            }
        }

        isWalking = true;

        // Towers can only shoot what is on this list.
        EnemyRegistry.Register(this);

        // Stand in the right place on the very first frame, before Update runs.
        PlaceOnPath();
    }

    void Update()
    {
        if (!isWalking || path == null)
        {
            return;
        }

        // Time.deltaTime turns "units per second" into "units this frame".
        distanceAlongPath = distanceAlongPath + actualSpeed * Time.deltaTime;

        if (distanceAlongPath >= path.finishDistance)
        {
            Escape();
            return;
        }

        PlaceOnPath();
    }

    // Puts the enemy at its current spot on the path and turns it to face the way it is going.
    void PlaceOnPath()
    {
        Vector3 centre = path.GetPoint(distanceAlongPath);
        Vector3 sideways = path.GetLateral(distanceAlongPath);

        transform.position = centre + sideways * lateralOffset;

        Vector3 heading = path.GetDirection(distanceAlongPath);
        if (heading.sqrMagnitude > 0.0001f)
        {
            // LookRotation builds a rotation facing that direction.
            transform.rotation = Quaternion.LookRotation(heading);
        }
    }

    // Where a projectile should fly to.
    public Vector3 AimPoint()
    {
        if (body != null)
        {
            return transform.TransformPoint(body.center);
        }

        return transform.position + Vector3.up * 0.8f;
    }

    // Called by a projectile when it lands.
    public void TakeDamage(float amount, bool piercesArmour)
    {
        if (isDead)
        {
            return;
        }

        // Armour takes a flat bite out of every hit.
        float applied = piercesArmour ? amount : Mathf.Max(1f, amount - armour);

        health = health - applied;

        if (health <= 0f)
        {
            health = 0f;
            Die();
        }
    }

    void Die()
    {
        isDead = true;
        isWalking = false;

        // Come off the list straight away.
        EnemyRegistry.Unregister(this);

        // Pay the bounty.
        if (GameManager.instance != null)
        {
            GameManager.instance.AddGold(goldReward);
            GameManager.instance.enemiesDefeated = GameManager.instance.enemiesDefeated + 1;
        }

        // Show what the kill paid, floating up off the body.
        GoldReward.Report(goldRewardPrefab, goldReward, transform.position);

        GameAudio.Play(deathSound, deathVolume);

        if (animator != null)
        {
            animator.SetBool("Moving", false);

            // The walk was sped up to match the ground; the death clip should play at normal rate.
            animator.speed = 1f;
            animator.SetTrigger("Die");
        }

        if (bloodBurstPrefab != null)
        {
            Instantiate(bloodBurstPrefab, transform.position, Quaternion.identity);
        }

        if (bloodDecalPrefab != null)
        {
            // Flat on the ground and lifted clear of the track surface.
            Vector3 where = new Vector3(transform.position.x, decalHeight, transform.position.z);
            Instantiate(bloodDecalPrefab, where, Quaternion.Euler(90f, Random.Range(0f, 360f), 0f));
        }

        // Stop the body blocking anything while the death clip plays.
        if (body != null)
        {
            body.enabled = false;
        }

        // Leave the body up long enough for the Death clip, then remove it.
        Destroy(gameObject, deathClipSeconds);
    }

    // Reached the finish gate.
    void Escape()
    {
        isWalking = false;
        EnemyRegistry.Unregister(this);

        // Found through the shared copy.
        if (GameManager.instance != null)
        {
            GameManager.instance.ApplyLeak(leakDamage);
        }

        // Tell the player it happened.
        LeakWarning.Report(leakWarningPrefab, leakDamage);

        // Shared across all enemy types:
        GameAudio.PlayLeak();

        Destroy(gameObject);
    }

    // Catches every other way this object can leave the scene.
    void OnDestroy()
    {
        EnemyRegistry.Unregister(this);
    }
}
