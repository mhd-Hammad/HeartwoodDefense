using UnityEngine;
using UnityEngine.UI;

// SpawnMarker: Skull marker over the enemy gate showing where the next wave comes from.
public class SpawnMarker : MonoBehaviour
{
    [Header("Where it sits")]
    // An empty object parked on the path at the spawn distance.
    public Transform worldAnchor;

    // The camera the anchor is projected through.
    public Camera viewCamera;

    // The RectTransform the marker is positioned inside, normally the HUD's full-screen holder.
    public RectTransform canvasRect;

    [Header("Parts")]
    public Button button;
    public Image art;

    [Header("Look")]
    // Lifts the marker clear of the ground.
    public float screenLift = 54f;

    // Full colour while a wave can be called in.
    public Color readyTint = Color.white;

    // Dimmed while a wave is already running and there is nothing to bring forward.
    public Color waitingTint = new Color(1f, 1f, 1f, 0.45f);

    [Header("Attention pulse")]
    // How much the marker swells while it is callable, as a fraction of its size.
    public float pulseAmount = 0.08f;

    // Pulses per second.
    public float pulseSpeed = 1.6f;

    private RectTransform rect;

    void Awake()
    {
        rect = GetComponent<RectTransform>();
    }

    private CanvasGroup group;

    void Start()
    {
        if (viewCamera == null)
        {
            viewCamera = Camera.main;
        }

        if (button != null)
        {
            button.onClick.AddListener(Clicked);
        }
    }

    void Clicked()
    {
        if (WaveManager.instance != null)
        {
            WaveManager.instance.CallNextWaveNow();
        }
    }

    void Update()
    {
        if (rect == null || worldAnchor == null || canvasRect == null)
        {
            return;
        }

        if (viewCamera == null)
        {
            viewCamera = Camera.main;

            if (viewCamera == null)
            {
                return;
            }
        }

        // World to screen through the game camera, then screen to canvas.
        Vector3 screenPoint = viewCamera.WorldToScreenPoint(worldAnchor.position);
        Vector2 local;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            canvasRect, new Vector2(screenPoint.x, screenPoint.y), null, out local);

        rect.anchoredPosition = local + new Vector2(0f, screenLift);

        // Hidden, and not tappable.
        bool cardUp = (PauseUI.instance != null && PauseUI.instance.IsOpen())
            || (InstructionsUI.instance != null && InstructionsUI.instance.IsOpen())
            || (GameManager.instance != null && GameManager.instance.isOver);
        if (group == null)
        {
            group = rect.GetComponent<CanvasGroup>();
            if (group == null) group = rect.gameObject.AddComponent<CanvasGroup>();
        }
        group.alpha = cardUp ? 0f : 1f;
        group.blocksRaycasts = !cardUp;

        bool callable = !cardUp && WaveManager.instance != null && WaveManager.instance.CanCallNextWave();

        if (button != null)
        {
            button.interactable = callable;
        }

        if (art != null)
        {
            art.color = callable ? readyTint : waitingTint;
        }

        // Breathe while it can be clicked.
        float scale = 1f;

        if (callable && pulseSpeed > 0.001f)
        {
            float wave = Mathf.Sin(Time.unscaledTime * pulseSpeed * Mathf.PI * 2f);
            scale = 1f + pulseAmount * 0.5f * (wave + 1f);
        }

        rect.localScale = new Vector3(scale, scale, 1f);
    }
}
