using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// WaveManager: Sends the waves of enemies, the countdown between waves and the early-call bonus.
[System.Serializable]
public class SpawnGroup
{
    public Enemy prefab;
    public int count = 8;
    public float interval = 1.2f;
}

// One wave:
[System.Serializable]
public class Wave
{
    // Shown in the Inspector only, so the array is readable while tuning.
    public string label = "";

    public SpawnGroup[] groups;

    // Seconds of quiet after this wave finishes spawning.
    public float gapAfter = 14f;
}

// Runs the level:
public class WaveManager : MonoBehaviour
{
    // So the HUD can read the wave number without an Inspector slot.
    public static WaveManager instance;

    [Header("What to send")]
    public Wave[] waves;

    [Header("Where they come from")]
    // Drag the LevelPath object here.
    public LevelPath path;

    // Optional second route.
    public LevelPath secondPath;

    // Lanes for the two routes, used only when secondPath is set.
    public float pathLane = 0f;
    public float secondPathLane = 0f;
    public float laneSpread = 0.85f;

    // How far along the path enemies walk on from.
    public float spawnDistance = 24.38f;

    [Header("Order")]
    // How much each enemy's place is shuffled, so weak-to-strong order is mixed a little.
    public float orderJitter = 0.9f;

    // An enemy with at least this much health counts as a boss and is held to the end.
    public float bossHealth = 700f;


    [Header("Timing")]
    // Quiet time before wave 1, so the player can place a first tower.
    public float firstWaveDelay = 6f;

    [Header("Read-only state, shown for debugging")]
    // 0 before the first wave starts, then 1 upwards.
    public int currentWave = 0;

    // True during the gap between waves, and during the delay before wave 1.
    public bool betweenWaves = true;

    // Counts down during a gap.
    public float secondsUntilNextWave = 0f;

    // Countdown seconds the player skipped by calling waves early, for the score.
    public float secondsSaved = 0f;

    // True once the last enemy of the last wave has been created.
    public bool allWavesSent = false;

    void Awake()
    {
        instance = this;
    }

    void Start()
    {
        if (waves == null || waves.Length == 0 || path == null)
        {
            Debug.LogError(name + ": assign the Waves and the Path in the Inspector.");
            return;
        }

        StartCoroutine(RunLevel());
    }

    // How many waves there are in total.
    public int TotalWaves()
    {
        return waves == null ? 0 : waves.Length;
    }

    // Whether the player is allowed to call the next wave in early right now.
    public bool CanCallNextWave()
    {
        if (GameManager.instance != null && GameManager.instance.isOver)
        {
            return false;
        }

        // Only during a gap.
        return betweenWaves && !allWavesSent;
    }

    // Brings the next wave forward, skipping whatever is left of the gap.
    public void CallNextWaveNow()
    {
        if (!CanCallNextWave())
        {
            return;
        }

        // Every second skipped counts towards the early-wave bonus in the score.
        secondsSaved = secondsSaved + Mathf.Max(0f, secondsUntilNextWave);
        secondsUntilNextWave = 0f;
    }

    IEnumerator RunLevel()
    {
        // The opening quiet counts as being between waves.
        yield return Countdown(firstWaveDelay);

        for (int w = 0; w < waves.Length; w++)
        {
            // The player died partway through.
            if (GameManager.instance != null && GameManager.instance.isOver)
            {
                yield break;
            }

            currentWave = w + 1;
            betweenWaves = false;
            secondsUntilNextWave = 0f;

            // Sounded as the wave turns over.
            GameAudio.PlayWaveIncoming();

            yield return SpawnWave(waves[w]);

            // Hold the gap only between waves, never after the last one.
            if (w < waves.Length - 1)
            {
                betweenWaves = true;
                yield return Countdown(waves[w].gapAfter);
            }
        }

        allWavesSent = true;

        // Victory is the registry emptying, not the last spawn.
        while (EnemyRegistry.active.Count > 0)
        {
            if (GameManager.instance != null && GameManager.instance.isOver)
            {
                yield break;
            }

            yield return null;
        }

        if (GameManager.instance != null)
        {
            GameManager.instance.Victory();
        }
    }

    // Waits, while publishing how long is left so the HUD can show a countdown.
    IEnumerator Countdown(float seconds)
    {
        betweenWaves = true;
        secondsUntilNextWave = seconds;

        while (secondsUntilNextWave > 0f)
        {
            yield return null;
            secondsUntilNextWave = secondsUntilNextWave - Time.deltaTime;
        }

        secondsUntilNextWave = 0f;
    }

    IEnumerator SpawnWave(Wave wave)
    {
        if (wave.groups == null)
        {
            yield break;
        }

        List<SpawnGroup> order = WaveOrder(wave);

        for (int i = 0; i < order.Count; i++)
        {
            if (GameManager.instance != null && GameManager.instance.isOver)
            {
                yield break;
            }

            SpawnOne(order[i].prefab);

            // No trailing wait after the last enemy.
            if (i < order.Count - 1)
            {
                yield return new WaitForSeconds(order[i].interval);
            }
        }
    }

    // One entry per enemy, in the order they will walk out.
    List<SpawnGroup> WaveOrder(Wave wave)
    {
        List<SpawnGroup> order = new List<SpawnGroup>();
        List<float> keys = new List<float>();

        // Tier = rank of the group's enemy by health within this wave.
        List<float> healths = new List<float>();
        for (int g = 0; g < wave.groups.Length; g++)
        {
            SpawnGroup group = wave.groups[g];
            if (group != null && group.prefab != null && !healths.Contains(group.prefab.maxHealth))
            {
                healths.Add(group.prefab.maxHealth);
            }
        }
        healths.Sort();

        for (int g = 0; g < wave.groups.Length; g++)
        {
            SpawnGroup group = wave.groups[g];

            if (group == null || group.prefab == null)
            {
                Debug.LogWarning(name + ": a spawn group has no prefab, skipped.");
                continue;
            }

            float tier = healths.IndexOf(group.prefab.maxHealth);
            bool boss = group.prefab.maxHealth >= bossHealth;

            for (int i = 0; i < group.count; i++)
            {
                float key;
                if (boss)
                {
                    key = 1000f + i;
                }
                else
                {
                    key = tier + Random.Range(-orderJitter, orderJitter);
                }

                order.Add(group);
                keys.Add(key);
            }
        }

        // Sort the entries by key.
        for (int i = 1; i < order.Count; i++)
        {
            SpawnGroup entry = order[i];
            float key = keys[i];
            int j = i - 1;
            while (j >= 0 && keys[j] > key)
            {
                order[j + 1] = order[j];
                keys[j + 1] = keys[j];
                j--;
            }
            order[j + 1] = entry;
            keys[j + 1] = key;
        }

        return order;
    }

    // How many enemies have been sent so far this level.
    private int spawnCount = 0;

    void SpawnOne(Enemy prefab)
    {
        // Strict alternation, first route first.
        LevelPath chosen = (secondPath != null && (spawnCount % 2) == 1) ? secondPath : path;
        spawnCount = spawnCount + 1;

        Vector3 where = chosen.GetPoint(spawnDistance);

        // Quaternion.identity means "no extra rotation".
        Enemy enemy = Instantiate(prefab, where, Quaternion.identity);

        if (secondPath != null)
        {
            float lane = chosen == secondPath ? secondPathLane : pathLane;
            enemy.StartWalking(chosen, spawnDistance, lane, laneSpread);
        }
        else
        {
            enemy.StartWalking(chosen, spawnDistance);
        }
    }
}
