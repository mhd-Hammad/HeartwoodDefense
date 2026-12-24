using System.Collections.Generic;
using UnityEngine;

// EnemyRegistry: Keeps a list of the enemies that are alive so towers can find targets quickly.
public static class EnemyRegistry
{
    // Public so a play-mode check can read exactly who is alive.
    public static List<Enemy> active = new List<Enemy>();

    public static void Register(Enemy enemy)
    {
        if (enemy == null)
        {
            return;
        }

        // Guard against the same enemy being added twice.
        if (!active.Contains(enemy))
        {
            active.Add(enemy);
        }
    }

    public static void Unregister(Enemy enemy)
    {
        active.Remove(enemy);
    }

    // Kingdom Rush "first" targeting:
    public static Enemy FindFurthestAlongPath(Vector3 origin, float range)
    {
        Enemy best = null;
        float bestDistance = -1f;

        // Comparing squared lengths avoids a square root on every enemy every frame.
        float rangeSquared = range * range;

        for (int i = 0; i < active.Count; i++)
        {
            Enemy enemy = active[i];

            // A destroyed enemy compares equal to null, so this also skips stale entries.
            if (enemy == null)
            {
                continue;
            }

            Vector3 gap = enemy.transform.position - origin;
            gap.y = 0f;

            if (gap.sqrMagnitude > rangeSquared)
            {
                continue;
            }

            // Progress as a FRACTION of the route, not raw metres walked.
            float progress = enemy.distanceAlongPath;

            if (enemy.path != null && enemy.path.finishDistance > 0.001f)
            {
                progress = enemy.distanceAlongPath / enemy.path.finishDistance;
            }

            if (progress > bestDistance)
            {
                bestDistance = progress;
                best = enemy;
            }
        }

        return best;
    }

    // Everything within radius of a point.
    public static int GetInRadius(Vector3 centre, float radius, List<Enemy> results)
    {
        results.Clear();

        float radiusSquared = radius * radius;

        for (int i = 0; i < active.Count; i++)
        {
            Enemy enemy = active[i];

            if (enemy == null)
            {
                continue;
            }

            Vector3 gap = enemy.transform.position - centre;
            gap.y = 0f;

            if (gap.sqrMagnitude <= radiusSquared)
            {
                results.Add(enemy);
            }
        }

        return results.Count;
    }

    // A static list is not cleared.
    [RuntimeInitializeOnLoadMethod]
    static void ClearOnPlay()
    {
        active.Clear();
    }
}
