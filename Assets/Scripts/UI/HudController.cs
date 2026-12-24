using UnityEngine;
using TMPro;
using UnityEngine.UI;

// HudController: Updates the health bar, gold and wave text, and keeps the HUD inside the safe area.
public class HudController : MonoBehaviour
{
    [Header("Where the numbers come from")]
    // Left empty this finds the GameManager on its own.
    public GameManager game;

    [Header("The bar")]
    // The green rectangle.
    public RectTransform healthFill;

    // Optional number on the bar, so "a bit red" also reads as "60 left".
    public TMP_Text healthLabel;

    [Header("Gold")]
    // Shows how much the player has to spend.
    public TMP_Text goldLabel;

    [Header("Waves")]
    // Shows which wave is running, or how long until the next one starts.
    public TMP_Text waveLabel;

    // How fast the bar slides to a new width, as a fraction of the full bar per second.
    public float slideSpeed = 1.5f;

    // How much of the bar is green right now.
    private float shownFraction = 1f;

    [Header("Safe area")]
    // The corner panels are moved in from the screen edges by this much (canvas units, the canvas is 1080 high) plus the phone's safe-area inset.
    public float sideMargin = 40f;
    public float topMargin = 16f;

    static readonly string[] PanelNames = { "GoldPanel", "WavePanel", "HealthStrip" };
    private RectTransform[] panels;
    private Vector2[] home;
    private Canvas canvas;
    private Rect lastSafe;
    private Vector2 lastScreen;

    void Start()
    {
        // Start the bar already full so it does not slide up from empty on the first frame.
        shownFraction = 1f;
        ApplyWidth();
        FindPanels();
        ApplySafeArea();
    }

    void Update()
    {
        // Screen.safeArea is the part of the screen Android promises is never covered.
        if (Screen.safeArea != lastSafe || new Vector2(Screen.width, Screen.height) != lastScreen)
        {
            ApplySafeArea();
        }

        // Awake order is not guaranteed.
        if (game == null)
        {
            game = GameManager.instance;
        }

        if (game == null)
        {
            return;
        }

        if (goldLabel != null)
        {
            goldLabel.text = game.gold.ToString();
        }

        UpdateWaveLabel();

        if (healthFill == null)
        {
            return;
        }

        // Work out how much of the bar should be green.
        float wanted = 0f;
        if (game.startingHealth > 0)
        {
            wanted = (float)game.baseHealth / (float)game.startingHealth;
        }

        wanted = Mathf.Clamp01(wanted);

        if (healthLabel != null)
        {
            healthLabel.text = game.baseHealth.ToString();
        }

        // Walk the displayed width towards the real one instead of snapping to it.
        shownFraction = Mathf.MoveTowards(shownFraction, wanted, slideSpeed * Time.deltaTime);

        ApplyWidth();
    }

    // Shows either the countdown to the next wave or which wave is running.
    void UpdateWaveLabel()
    {
        if (waveLabel == null)
        {
            return;
        }

        WaveManager waves = WaveManager.instance;

        if (waves == null)
        {
            waveLabel.text = "";
            return;
        }

        if (waves.betweenWaves)
        {
            // currentWave is 0 before the first wave.
            int next = waves.currentWave + 1;

            // Ceiling, so the last second reads "1" rather than flicking to "0" a second early.
            int left = Mathf.CeilToInt(waves.secondsUntilNextWave);

            waveLabel.text = "Wave " + next + " in " + left;
        }
        else
        {
            waveLabel.text = "Wave " + waves.currentWave + " / " + waves.TotalWaves();
        }
    }

    // Stretches the green rectangle to the current fraction of the bar.
    void ApplyWidth()
    {
        if (healthFill == null)
        {
            return;
        }

        // The left anchor stays at 0 and the right anchor moves.
        healthFill.anchorMin = new Vector2(0f, 0f);
        healthFill.anchorMax = new Vector2(shownFraction, 1f);
        healthFill.offsetMin = Vector2.zero;
        healthFill.offsetMax = Vector2.zero;
    }

    void FindPanels()
    {
        canvas = GetComponentInParent<Canvas>();
        if (canvas != null) canvas = canvas.rootCanvas;

        Transform root = canvas != null ? canvas.transform : transform;
        panels = new RectTransform[PanelNames.Length];
        home = new Vector2[PanelNames.Length];
        for (int i = 0; i < PanelNames.Length; i++)
        {
            panels[i] = FindRect(root, PanelNames[i]);
            if (panels[i] != null) home[i] = panels[i].anchoredPosition;
        }
    }

    void ApplySafeArea()
    {
        lastSafe = Screen.safeArea;
        lastScreen = new Vector2(Screen.width, Screen.height);
        if (panels == null) return;

        float scale = canvas != null && canvas.scaleFactor > 0f ? canvas.scaleFactor : 1f;
        Rect safe = Screen.safeArea;
        float left = safe.xMin / scale;
        float right = (Screen.width - safe.xMax) / scale;
        float top = (Screen.height - safe.yMax) / scale;

        for (int i = 0; i < panels.Length; i++)
        {
            RectTransform p = panels[i];
            if (p == null) continue;

            // Anchored to the right edge:
            bool rightSide = p.anchorMin.x > 0.5f;
            float dx = rightSide ? -(sideMargin + right) : (sideMargin + left);
            p.anchoredPosition = home[i] + new Vector2(dx, -(topMargin + top));
        }
    }

    static RectTransform FindRect(Transform t, string name)
    {
        if (t.name == name) return t as RectTransform;
        foreach (Transform c in t)
        {
            RectTransform r = FindRect(c, name);
            if (r != null) return r;
        }
        return null;
    }
}
