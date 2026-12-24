using UnityEngine;
using UnityEngine.UI;

// LeakWarning: Red warning sign and sound when an enemy reaches the Heartwood.
public class LeakWarning : MonoBehaviour
{
    // The warning currently on screen, or null when there is none.
    public static LeakWarning active;

    // Where warnings get parented.
    private static RectTransform warningParent;

    [Header("Size, in screen pixels at the canvas reference height")]
    // Height of a warning for a single point of leak damage, before the per-damage bonus.
    public float baseSize = 50f;

    // Added per point of leak damage, so a Brute's warning is visibly bigger than a Scout's.
    public float sizePerDamage = 7f;

    // Hard ceiling.
    public float maxSize = 96f;

    [Header("Movement")]
    // How far the emote floats upward over its life, in pixels.
    public float riseDistance = 90f;

    // How long one pulse lasts before the emote is gone.
    public float lifeSeconds = 1.3f;

    // A short grow-in at the start so the eye is drawn to it.
    public float popSeconds = 0.15f;

    [Header("Fade")]
    // Fraction of the life spent at full opacity before the fade begins.
    public float holdFraction = 0.4f;

    private RectTransform rect;
    private Image art;

    // The spot the prefab was authored at.
    private Vector2 restPosition;

    private float elapsed = 0f;

    // Total leak damage this one warning stands for.
    private int totalDamage = 0;

    void Awake()
    {
        rect = GetComponent<RectTransform>();
        art = GetComponent<Image>();
    }

    // Called by an enemy that just got through.
    public static void Report(GameObject prefab, int damage)
    {
        if (prefab == null)
        {
            return;
        }

        // Something is already on screen, so add to it rather than stacking another icon.
        if (active != null)
        {
            active.Add(damage);
            return;
        }

        if (warningParent == null)
        {
            GameObject found = GameObject.Find("Warnings");

            if (found != null)
            {
                warningParent = found.GetComponent<RectTransform>();
            }
        }

        if (warningParent == null)
        {
            // No HUD to put it on.
            Debug.LogWarning("LeakWarning: no object named 'Warnings' on the HUD, warning skipped.");
            return;
        }

        // false keeps the prefab's authored anchored position instead of its world position.
        GameObject clone = Instantiate(prefab, warningParent, false);
        LeakWarning warning = clone.GetComponent<LeakWarning>();

        if (warning == null)
        {
            Destroy(clone);
            return;
        }

        active = warning;
        warning.Begin(damage);
    }

    void Begin(int damage)
    {
        totalDamage = 0;
        restPosition = rect.anchoredPosition;
        Add(damage);
    }

    // Folds another leak into this warning.
    void Add(int damage)
    {
        totalDamage = totalDamage + damage;
        elapsed = 0f;
        rect.anchoredPosition = restPosition;
        ApplySize();

        if (art != null)
        {
            Color full = art.color;
            full.a = 1f;
            art.color = full;
        }
    }

    // Sizes the emote from the damage it stands for, keeping the sprite's own proportions.
    void ApplySize()
    {
        float height = baseSize + sizePerDamage * totalDamage;

        if (height > maxSize)
        {
            height = maxSize;
        }

        float aspect = 1f;

        if (art != null && art.sprite != null && art.sprite.rect.height > 0f)
        {
            aspect = art.sprite.rect.width / art.sprite.rect.height;
        }

        rect.sizeDelta = new Vector2(height * aspect, height);
    }

    void Update()
    {
        if (lifeSeconds <= 0.01f)
        {
            Destroy(gameObject);
            return;
        }

        elapsed = elapsed + Time.deltaTime;

        float life = elapsed / lifeSeconds;

        if (life >= 1f)
        {
            Destroy(gameObject);
            return;
        }

        // Rise, fast at first and slowing towards the top.
        float eased = 1f - (1f - life) * (1f - life);
        rect.anchoredPosition = restPosition + new Vector2(0f, riseDistance * eased);

        // Grow in over the first moment.
        float scale = 1f;

        if (popSeconds > 0.001f && elapsed < popSeconds)
        {
            scale = Mathf.Lerp(0.6f, 1f, elapsed / popSeconds);
        }

        rect.localScale = new Vector3(scale, scale, 1f);

        // Hold at full strength, then fade out over whatever life is left.
        if (art != null)
        {
            float alpha = 1f;

            if (life > holdFraction && holdFraction < 1f)
            {
                alpha = 1f - (life - holdFraction) / (1f - holdFraction);
            }

            Color faded = art.color;
            faded.a = Mathf.Clamp01(alpha);
            art.color = faded;
        }
    }

    void OnDestroy()
    {
        // Let the next leak create a fresh warning.
        if (active == this)
        {
            active = null;
        }
    }
}
