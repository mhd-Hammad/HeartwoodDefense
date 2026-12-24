using UnityEngine;

// FadeAndDestroy: Fades an effect out and then removes it.
public class FadeAndDestroy : MonoBehaviour
{
    [Header("Timing")]
    // Seconds at full strength before the fade starts.
    public float holdSeconds = 3f;

    // Seconds spent fading from full strength to invisible.
    public float fadeSeconds = 3f;

    // What is being faded.
    private Renderer target;

    // The material instance belonging to this one stain, and the alpha it started at.
    private Material fadingMaterial;
    private Color startColour;
    private float elapsed = 0f;
    private bool canFade = false;

    void Start()
    {
        target = GetComponent<Renderer>();

        if (target == null)
        {
            target = GetComponentInChildren<Renderer>();
        }

        if (target == null)
        {
            // Nothing to fade, so just clean up on schedule.
            Destroy(gameObject, holdSeconds + fadeSeconds);
            return;
        }

        // Renderer.material, NOT sharedMaterial.
        fadingMaterial = target.material;
        startColour = fadingMaterial.GetColor("_BaseColor");
        canFade = true;
    }

    void Update()
    {
        if (!canFade)
        {
            return;
        }

        elapsed = elapsed + Time.deltaTime;

        if (elapsed < holdSeconds)
        {
            return;
        }

        float fadeProgress = 0f;

        if (fadeSeconds > 0.01f)
        {
            fadeProgress = (elapsed - holdSeconds) / fadeSeconds;
        }
        else
        {
            // A zero fade time would divide by zero, so treat it as "already finished".
            fadeProgress = 1f;
        }

        if (fadeProgress >= 1f)
        {
            Destroy(gameObject);
            return;
        }

        Color faded = startColour;
        faded.a = startColour.a * (1f - fadeProgress);
        fadingMaterial.SetColor("_BaseColor", faded);
    }
}
