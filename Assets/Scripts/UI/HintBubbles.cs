using UnityEngine;
using TMPro;
using UnityEngine.UI;

// HintBubbles: Short tutorial hints shown during the first level.
public class HintBubbles : MonoBehaviour
{
    [Header("Wiring")]
    // The HUD canvas the bubbles are positioned in, as SpawnMarker.canvasRect.
    public RectTransform canvasRect;

    // The little pointer under each bubble.
    public Sprite tailSprite;

    [Header("Look")]
    // How far above the plot's centre the tip of "Build here" points, in canvas pixels.
    public float plotLift = 40f;

    // Gentle up-and-down bob, in canvas pixels and cycles per second.
    public float bobAmount = 6f;
    public float bobSpeed = 0.9f;

    static readonly Color Ink = new Color(0.27f, 0.16f, 0.09f);
    static readonly Color Blood = new Color(0.86f, 0.27f, 0.22f);

    private RectTransform buildBubble;
    private RectTransform waveBubble;
    private BuildPlot hintPlot;
    private SpawnMarker spawn;
    private BuildMenuUI menu;
    private Camera viewCamera;
    private bool towerBuilt = false;

    void Start()
    {
        LevelEndUI look = GetComponent<LevelEndUI>();
        viewCamera = Camera.main;
        menu = FindAnyObjectByType<BuildMenuUI>(FindObjectsInactive.Include);
        spawn = FindAnyObjectByType<SpawnMarker>(FindObjectsInactive.Include);
        hintPlot = BestPlot();

        if (look == null || canvasRect == null)
        {
            Debug.LogWarning("HintBubbles: needs a LevelEndUI on the same HUD and a canvasRect.");
            enabled = false;
            return;
        }

        // Below the cards, which add themselves as the last child when they open.
        GameObject layer = new GameObject("Hints", typeof(RectTransform));
        layer.layer = 5;
        layer.transform.SetParent(transform, false);
        RectTransform lr = (RectTransform)layer.transform;
        lr.anchorMin = Vector2.zero;
        lr.anchorMax = Vector2.one;
        lr.offsetMin = Vector2.zero;
        lr.offsetMax = Vector2.zero;

        buildBubble = Bubble(lr, look, "BuildHere", "BUILD HERE!", null, new Vector2(270f, 78f), true);
        waveBubble = Bubble(lr, look, "WaveComing", "WAVE 1 IS COMING!", "TAP THE SKULL TO START NOW", new Vector2(430f, 108f), false);

        Update();
    }

    void Update()
    {
        if (buildBubble == null)
        {
            return;
        }

        bool cardUp = (InstructionsUI.instance != null && InstructionsUI.instance.IsOpen())
            || (PauseUI.instance != null && PauseUI.instance.IsOpen())
            || (GameManager.instance != null && GameManager.instance.isOver);

        if (!towerBuilt && AnyTowerBuilt())
        {
            towerBuilt = true;
        }

        float bob = bobAmount * Mathf.Sin(Time.unscaledTime * bobSpeed * Mathf.PI * 2f);

        // ---- Build here ----
        bool menuOpen = menu != null && menu.gameObject.activeInHierarchy;
        bool showBuild = !cardUp && !towerBuilt && !menuOpen && hintPlot != null && hintPlot.IsFree();
        buildBubble.gameObject.SetActive(showBuild);
        if (showBuild)
        {
            // Pivot is the tip of the tail, so this puts the tail on the plot.
            buildBubble.anchoredPosition = CanvasPoint(hintPlot.transform.position) + new Vector2(0f, plotLift + bob);
            KeepOnScreen(buildBubble);
        }

        // ---- Wave 1 is coming ----
        WaveManager waves = WaveManager.instance;
        bool showWave = !cardUp && spawn != null && waves != null && waves.currentWave == 0 && waves.CanCallNextWave();
        waveBubble.gameObject.SetActive(showWave);
        if (showWave)
        {
            // To the right of the skull pin, the tail pointing back at it.
            RectTransform pin = (RectTransform)spawn.transform;
            Vector2 pinCentre = ToHints(pin);
            waveBubble.anchoredPosition = pinCentre + new Vector2(pin.rect.width * 0.5f + 26f, bob * 0.5f);
            KeepOnScreen(waveBubble);
        }
    }

    // Shifts a bubble's body (not its tail) sideways so the whole body is inside the canvas.
    void KeepOnScreen(RectTransform bubble)
    {
        RectTransform body = (RectTransform)bubble.Find("Body");
        RectTransform tail = (RectTransform)bubble.Find("Tail");
        if (body == null) return;

        float halfCanvas = canvasRect.rect.width * 0.5f;
        float halfBody = body.sizeDelta.x * 0.5f;
        float margin = 16f;
        float home = (float)bodyHome[bubble];
        float centre = bubble.anchoredPosition.x + home;
        float shift = 0f;
        if (centre - halfBody < -halfCanvas + margin) shift = (-halfCanvas + margin) - (centre - halfBody);
        else if (centre + halfBody > halfCanvas - margin) shift = (halfCanvas - margin) - (centre + halfBody);

        // Never slide so far that the tail would leave the body.
        float limit = halfBody - tail.sizeDelta.x;
        if (Mathf.Abs(home + shift) > limit && body.anchoredPosition.y > 1f) shift = Mathf.Sign(home + shift) * limit - home;

        body.anchoredPosition = new Vector2(home + shift, body.anchoredPosition.y);
    }

    // Each bubble's body x before any edge shift.
    private System.Collections.Hashtable bodyHome = new System.Collections.Hashtable();

    // A pin's centre, from wherever it sits in the HUD, as a point in the Hints layer.
    Vector2 ToHints(RectTransform r)
    {
        Vector3 world = r.TransformPoint(r.rect.center);
        return (Vector2)canvasRect.InverseTransformPoint(world);
    }

    Vector2 CanvasPoint(Vector3 world)
    {
        if (viewCamera == null) viewCamera = Camera.main;
        Vector3 screen = viewCamera.WorldToScreenPoint(world);
        Canvas canvas = canvasRect.GetComponentInParent<Canvas>();
        Camera uiCam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        Vector2 local;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, uiCam, out local);
        return local;
    }

    static bool AnyTowerBuilt()
    {
        foreach (BuildPlot p in FindObjectsByType<BuildPlot>(FindObjectsSortMode.None))
        {
            if (!p.IsFree()) return true;
        }
        return false;
    }

    // The free plot covering the most road within the cheapest tower's reach:
    BuildPlot BestPlot()
    {
        WaveManager waves = WaveManager.instance != null ? WaveManager.instance : FindAnyObjectByType<WaveManager>();
        BuildManager build = BuildManager.instance != null ? BuildManager.instance : FindAnyObjectByType<BuildManager>();
        if (waves == null || waves.path == null) return null;

        float range = 11f;
        if (build != null && build.towerPrefabs != null)
        {
            int cheapest = int.MaxValue;
            foreach (Tower t in build.towerPrefabs)
            {
                if (t != null && t.goldCost < cheapest) { cheapest = t.goldCost; range = t.range; }
            }
        }

        BuildPlot best = null;
        int bestCount = -1;
        foreach (BuildPlot p in FindObjectsByType<BuildPlot>(FindObjectsSortMode.InstanceID))
        {
            int count = 0;
            foreach (LevelPath path in new[] { waves.path, waves.secondPath })
            {
                if (path == null) continue;
                float end = path.finishDistance > 0f ? path.finishDistance : path.totalLength;
                for (float d = waves.spawnDistance; d < end; d += 1f)
                {
                    Vector3 q = path.GetPoint(d);
                    float dx = q.x - p.transform.position.x, dz = q.z - p.transform.position.z;
                    if (dx * dx + dz * dz <= range * range) count++;
                }
            }
            if (count > bestCount) { bestCount = count; best = p; }
        }
        return best;
    }

    // A cream bubble with a red title and an optional ink line.
    RectTransform Bubble(Transform parent, LevelEndUI look, string name, string title, string line, Vector2 size, bool tailDown)
    {
        GameObject root = new GameObject(name, typeof(RectTransform));
        root.layer = 5;
        root.transform.SetParent(parent, false);
        RectTransform r = (RectTransform)root.transform;
        r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
        r.sizeDelta = Vector2.zero;

        const float tailLength = 26f;

        GameObject tail = Part("Tail", r);
        Image tailImage = tail.AddComponent<Image>();
        tailImage.sprite = tailSprite;
        tailImage.raycastTarget = false;
        RectTransform tr = (RectTransform)tail.transform;
        tr.sizeDelta = new Vector2(36f, tailLength + 2f);

        GameObject body = Part("Body", r);
        Image bodyImage = body.AddComponent<Image>();
        bodyImage.sprite = look.cardSprite;
        bodyImage.type = Image.Type.Sliced;
        bodyImage.raycastTarget = false;
        RectTransform br = (RectTransform)body.transform;
        br.sizeDelta = size;

        Shadow drop = body.AddComponent<Shadow>();
        drop.effectColor = new Color(0f, 0f, 0f, 0.3f);
        drop.effectDistance = new Vector2(0f, -5f);

        if (tailDown)
        {
            tr.anchoredPosition = new Vector2(0f, tailLength * 0.5f);
            br.anchoredPosition = new Vector2(0f, tailLength + size.y * 0.5f - 3f);
        }
        else
        {
            tr.localRotation = Quaternion.Euler(0f, 0f, -90f);
            tr.anchoredPosition = new Vector2(tailLength * 0.5f, 0f);
            br.anchoredPosition = new Vector2(tailLength + size.x * 0.5f - 3f, 0f);
        }

        // Body drawn after the tail so the seam is hidden under the card's border.
        body.transform.SetAsLastSibling();
        bodyHome[r] = br.anchoredPosition.x;

        float titleY = line == null ? 2f : 18f;
        TMP_Text t = Label(br, look.tmpFont, title, 40, Blood, new Vector2(0f, titleY), new Vector2(size.x - 20f, 50f));
        UIText.Drop(t.gameObject, new Color(Ink.r, Ink.g, Ink.b, 0.35f), new Vector2(0f, -3f));

        if (line != null)
        {
            Label(br, look.tmpFont, line, 26, Ink, new Vector2(0f, -24f), new Vector2(size.x - 20f, 36f));
        }

        root.SetActive(false);
        return r;
    }

    static GameObject Part(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.layer = 5;
        go.transform.SetParent(parent, false);
        RectTransform r = (RectTransform)go.transform;
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0.5f);
        return go;
    }

    static TMP_Text Label(Transform parent, TMP_FontAsset font, string text, int size, Color colour, Vector2 pos, Vector2 box)
    {
        GameObject go = Part("Text", parent);
        RectTransform r = (RectTransform)go.transform;
        r.anchoredPosition = pos;
        r.sizeDelta = box;
        TMP_Text label = UIText.Add(go, font, text, size, colour);
        return label;
    }
}
