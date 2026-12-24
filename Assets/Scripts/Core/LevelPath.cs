using System.Collections.Generic;
using UnityEngine;

// LevelPath: The path enemies walk along, built as a smooth curve from control points.
public class LevelPath : MonoBehaviour
{
    // Drag the finish marker here.
    public Transform finishGate;

    // How many straight pieces each curve segment is chopped into.
    public int subdivisionsPerSegment = 20;

    // Height of the track surface, so enemies' feet stand on the dirt sheet (it sits 3.5 cm above the grass).
    public float surfaceHeight = 0.035f;

    public Vector3[] controlPoints =
    {
        new Vector3( -2f, 0f,  40f), new Vector3( -2f, 0f,  32f), new Vector3( -2f, 0f,  24f),
        new Vector3( -2f, 0f,  16f), new Vector3( -4f, 0f,  11f), new Vector3(-11f, 0f,   7f),
        new Vector3(-16f, 0f,   1f), new Vector3(-14f, 0f,  -6f), new Vector3( -7f, 0f, -10f),
        new Vector3(  1f, 0f,  -9f), new Vector3(  8f, 0f,  -5f), new Vector3( 13f, 0f,  -1f),
        new Vector3( 19f, 0f,   0f), new Vector3( 24f, 0f,  -2f), new Vector3( 29f, 0f,  -7f),
        new Vector3( 38f, 0f,  -7f), new Vector3( 47f, 0f,  -7f), new Vector3( 56f, 0f,  -7f)
    };

    // Filled in by Rebuild.
    public float totalLength = 0f;
    public float finishDistance = 0f;

    // The spline chopped into straight pieces, and how far along the path each piece starts.
    private List<Vector3> points = new List<Vector3>();
    private List<float> distances = new List<float>();
    private bool isBuilt = false;

    void Awake()
    {
        Build();
    }

    // Samples the spline.
    public void Build()
    {
        points.Clear();
        distances.Clear();
        totalLength = 0f;
        finishDistance = 0f;
        isBuilt = true;

        if (controlPoints == null || controlPoints.Length < 2)
        {
            return;
        }

        int steps = Mathf.Max(1, subdivisionsPerSegment);
        int last = controlPoints.Length - 1;

        Vector3 lift = Vector3.up * surfaceHeight;
        points.Add(controlPoints[0] + lift);
        distances.Add(0f);

        float walked = 0f;

        for (int i = 0; i < last; i++)
        {
            // The first and last points stand in for the neighbours that fall off the ends.
            Vector3 p0 = controlPoints[Mathf.Max(i - 1, 0)];
            Vector3 p1 = controlPoints[i];
            Vector3 p2 = controlPoints[i + 1];
            Vector3 p3 = controlPoints[Mathf.Min(i + 2, last)];

            for (int s = 1; s <= steps; s++)
            {
                float t = (float)s / steps;
                Vector3 next = Spline(p0, p1, p2, p3, t) + lift;

                walked = walked + Vector3.Distance(points[points.Count - 1], next);
                points.Add(next);
                distances.Add(walked);
            }
        }

        totalLength = walked;

        if (finishGate != null)
        {
            finishDistance = DistanceOfClosestPoint(finishGate.position);
        }
        else
        {
            finishDistance = walked;
        }
    }

    // The Catmull-Rom formula.
    Vector3 Spline(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
    {
        float t2 = t * t;
        float t3 = t2 * t;

        return 0.5f * ((2f * p1)
                     + (-p0 + p2) * t
                     + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2
                     + (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
    }

    // How far along the path the nearest point to worldPosition sits.
    public float DistanceOfClosestPoint(Vector3 worldPosition)
    {
        if (!isBuilt)
        {
            Build();
        }
        if (points.Count < 2)
        {
            return 0f;
        }

        float bestDistance = 0f;
        float bestGap = float.MaxValue;

        for (int i = 0; i < points.Count - 1; i++)
        {
            Vector3 a = points[i];
            Vector3 ab = points[i + 1] - a;

            float lengthSquared = ab.sqrMagnitude;
            float t = 0f;
            if (lengthSquared > 0.0001f)
            {
                t = Mathf.Clamp01(Vector3.Dot(worldPosition - a, ab) / lengthSquared);
            }

            Vector3 closest = a + ab * t;
            float gap = (worldPosition - closest).sqrMagnitude;

            if (gap < bestGap)
            {
                bestGap = gap;
                bestDistance = Mathf.Lerp(distances[i], distances[i + 1], t);
            }
        }

        return bestDistance;
    }

    // Where on the path you are after walking this far.
    public Vector3 GetPoint(float distance)
    {
        if (!isBuilt)
        {
            Build();
        }
        if (points.Count == 0)
        {
            return transform.position;
        }
        if (points.Count == 1 || distance <= 0f)
        {
            return points[0];
        }
        if (distance >= totalLength)
        {
            return points[points.Count - 1];
        }

        int i = FindPiece(distance);
        float pieceLength = distances[i + 1] - distances[i];

        float t = 0f;
        if (pieceLength > 0.0001f)
        {
            t = (distance - distances[i]) / pieceLength;
        }

        return Vector3.Lerp(points[i], points[i + 1], t);
    }

    // Which way the path is heading at that distance.
    public Vector3 GetDirection(float distance)
    {
        if (!isBuilt)
        {
            Build();
        }
        if (points.Count < 2)
        {
            return Vector3.forward;
        }

        int i = FindPiece(Mathf.Clamp(distance, 0f, totalLength));
        Vector3 direction = points[i + 1] - points[i];

        if (direction.sqrMagnitude < 0.0001f)
        {
            return Vector3.forward;
        }
        return direction.normalized;
    }

    // Sideways across the track, so a crowd does not walk in single file.
    public Vector3 GetLateral(float distance)
    {
        Vector3 sideways = Vector3.Cross(Vector3.up, GetDirection(distance));

        if (sideways.sqrMagnitude < 0.0001f)
        {
            return Vector3.right;
        }
        return sideways.normalized;
    }

    // Which straight piece of the path contains this distance.
    int FindPiece(float distance)
    {
        int low = 0;
        int high = distances.Count - 1;

        while (low < high - 1)
        {
            int middle = (low + high) / 2;
            if (distances[middle] <= distance)
            {
                low = middle;
            }
            else
            {
                high = middle;
            }
        }

        return Mathf.Clamp(low, 0, points.Count - 2);
    }

    // Draws the route in the Scene view.
    void OnDrawGizmosSelected()
    {
        if (!Application.isPlaying)
        {
            isBuilt = false;
            Build();
        }

        if (points.Count < 2)
        {
            return;
        }

        Gizmos.color = Color.cyan;
        for (int i = 0; i < points.Count - 1; i++)
        {
            Gizmos.DrawLine(points[i], points[i + 1]);
        }

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(GetPoint(finishDistance), 0.6f);
    }
}
