using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UnityEngine.UI;

// GoldReward: Floating gold coin text shown where an enemy dies.
public class GoldReward : MonoBehaviour
{
    // Every coin currently on screen, oldest first.
    private static List<GoldReward> live = new List<GoldReward>();

    // Where coins get parented, looked up by name once and remembered.
    private static RectTransform rewardParent;

    // The camera used to turn a world position into a screen position.
    private static Camera viewCamera;

    [Header("Crowding")]
    // Most coins allowed on screen at once.
    public int maxOnScreen = 10;

    // Half-width of the random sideways nudge, in pixels.
    public float driftRange = 18f;

    [Header("Placement, in screen pixels")]
    // Lifts the coin off the body so it starts around chest height instead of at the feet.
    public float startHeight = 18f;

    [Header("Movement")]
    // How far the coin floats upward over its life, in pixels.
    public float riseDistance = 55f;

    // How long one coin lasts.
    public float lifeSeconds = 0.85f;

    // A short grow-in at the start so the eye catches it.
    public float popSeconds = 0.12f;

    [Header("Fade")]
    // Fraction of the life spent at full opacity before the fade begins.
    public float holdFraction = 0.35f;

    private RectTransform rect;

    // Fades the coin and the label together.
    private CanvasGroup group;

    private TMP_Text amountLabel;

    // Where the coin started, in canvas coordinates.
    private Vector2 restPosition;

    private float elapsed = 0f;

    // Sideways nudge chosen once at spawn, so the coin drifts in a straight line.
    private float drift = 0f;

    void Awake()
    {
        rect = GetComponent<RectTransform>();
        group = GetComponent<CanvasGroup>();
        amountLabel = GetComponentInChildren<TMP_Text>();
    }

    // Called by an enemy that just died.
    public static void Report(GameObject prefab, int amount, Vector3 worldPosition)
    {
        if (prefab == null || amount <= 0)
        {
            return;
        }

        if (rewardParent == null)
        {
            GameObject found = GameObject.Find("Rewards");

            if (found != null)
            {
                rewardParent = found.GetComponent<RectTransform>();
            }
        }

        if (rewardParent == null)
        {
            // Say so rather than failing silently.
            Debug.LogWarning("GoldReward: no object named 'Rewards' on the HUD, coin skipped.");
            return;
        }

        if (viewCamera == null)
        {
            viewCamera = Camera.main;
        }

        if (viewCamera == null)
        {
            Debug.LogWarning("GoldReward: no camera tagged MainCamera, coin skipped.");
            return;
        }

        // The authored values live on the prefab.
        GoldReward authored = prefab.GetComponent<GoldReward>();
        int ceiling = authored != null ? authored.maxOnScreen : 10;

        // Drop the oldest coins until there is room for this one.
        while (live.Count >= ceiling && live.Count > 0)
        {
            GoldReward oldest = live[0];
            live.RemoveAt(0);

            if (oldest != null)
            {
                Destroy(oldest.gameObject);
            }
        }

        // false keeps the prefab's authored anchored position; the position is set below.
        GameObject clone = Instantiate(prefab, rewardParent, false);
        GoldReward coin = clone.GetComponent<GoldReward>();

        if (coin == null)
        {
            Destroy(clone);
            return;
        }

        live.Add(coin);
        coin.Begin(amount, worldPosition);
    }

    void Begin(int amount, Vector3 worldPosition)
    {
        if (amountLabel != null)
        {
            amountLabel.text = "+" + amount;
        }

        // World to screen through the game camera, then screen to canvas.
        Vector3 screenPoint = viewCamera.WorldToScreenPoint(worldPosition);
        Vector2 local;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            rewardParent, new Vector2(screenPoint.x, screenPoint.y), null, out local);

        drift = Random.Range(-driftRange, driftRange);
        restPosition = local + new Vector2(0f, startHeight);
        rect.anchoredPosition = restPosition;
        elapsed = 0f;

        if (group != null)
        {
            group.alpha = 1f;
        }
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

        // Rise fast then slow, which reads as a coin tossed up rather than one on a conveyor.
        float eased = 1f - (1f - life) * (1f - life);
        rect.anchoredPosition = restPosition + new Vector2(drift * eased, riseDistance * eased);

        // Grow in over the first moment.
        float scale = 1f;

        if (popSeconds > 0.001f && elapsed < popSeconds)
        {
            scale = Mathf.Lerp(0.6f, 1f, elapsed / popSeconds);
        }

        rect.localScale = new Vector3(scale, scale, 1f);

        // Hold at full strength, then fade over whatever life is left.
        if (group != null)
        {
            float alpha = 1f;

            if (life > holdFraction && holdFraction < 1f)
            {
                alpha = 1f - (life - holdFraction) / (1f - holdFraction);
            }

            group.alpha = Mathf.Clamp01(alpha);
        }
    }

    void OnDestroy()
    {
        live.Remove(this);
    }
}
