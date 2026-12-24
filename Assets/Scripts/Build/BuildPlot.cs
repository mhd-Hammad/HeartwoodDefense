using UnityEngine;

// BuildPlot: A spot on the map where one tower can be built.
public class BuildPlot : MonoBehaviour
{
    [Header("Looks")]
    // The axe sign marking an empty plot.
    public Transform marker;

    [Header("State")]
    // What was built here, or null while the plot is still empty.
    public Tower builtTower;

    void Awake()
    {
        if (marker == null)
        {
            marker = transform.Find("Marker");
        }
    }

    // True while this plot can still be built on.
    public bool IsFree()
    {
        return builtTower == null;
    }

    // Puts a tower up.
    public void Build(Tower prefab)
    {
        if (prefab == null || !IsFree())
        {
            return;
        }

        // The prefab is authored standing upright at the right size.
        builtTower = Instantiate(prefab, transform.position, prefab.transform.rotation);
        builtTower.name = prefab.name + "_on_" + name;

        // The sign means "you can build here", so it comes down once you have.
        if (marker != null)
        {
            marker.gameObject.SetActive(false);
        }
    }
}
