using UnityEngine;
using TMPro;
using UnityEngine.UI;

// BuildMenuUI: The ring of tower buttons shown around a build plot.
public class BuildMenuUI : MonoBehaviour
{
    [Header("Wiring")]
    // The object that actually gets moved to the plot.
    public RectTransform ring;

    // The canvas this lives on, used to convert screen points into canvas points.
    public RectTransform canvasRect;

    // The camera the plot is seen through.
    public Camera viewCamera;

    [Header("Buttons, in the same order as BuildManager.towerPrefabs")]
    public Button[] buttons;
    public Image[] icons;
    public TMP_Text[] costLabels;

    [Header("Look")]
    // Tint for a tower the player can pay for, and for one they cannot.
    public Color affordableTint = Color.white;
    public Color tooPoorTint = new Color(0.45f, 0.45f, 0.45f, 1f);

    // Cost text colours, matching the tints.
    public Color affordableText = new Color(1f, 0.87f, 0.35f);
    public Color tooPoorText = new Color(0.85f, 0.30f, 0.25f);

    // Keeps the ring this far inside the screen edges.
    public float edgePadding = 70f;

    void Start()
    {
        if (ring == null)
        {
            ring = GetComponent<RectTransform>();
        }

        if (viewCamera == null)
        {
            viewCamera = Camera.main;
        }

        if (buttons != null)
        {
            for (int i = 0; i < buttons.Length; i++)
            {
                if (buttons[i] == null)
                {
                    continue;
                }

                // Copy the loop counter into a local before handing it to the listener.
                int index = i;
                buttons[i].onClick.AddListener(delegate { Choose(index); });
            }
        }

        // Start hidden.
        Close();
    }

    // What a button press actually does.
    public void Choose(int index)
    {
        if (BuildManager.instance != null)
        {
            BuildManager.instance.ChooseTower(index);
        }
    }

    // Shows the ring around a plot, priced for whatever the player can currently afford.
    public void Open(BuildPlot plot, Tower[] towerPrefabs)
    {
        if (plot == null || ring == null)
        {
            return;
        }

        gameObject.SetActive(true);
        PositionOver(plot);
        Refresh(towerPrefabs);
    }

    public void Close()
    {
        gameObject.SetActive(false);
    }

    // Moves the ring onto the plot, nudged back inside the screen if the plot is near an edge.
    void PositionOver(BuildPlot plot)
    {
        if (viewCamera == null || canvasRect == null)
        {
            return;
        }

        Vector3 screenPoint = viewCamera.WorldToScreenPoint(plot.transform.position);
        Vector2 local;

        // The last argument is null because the canvas is Screen Space - Overlay.
        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenPoint, null, out local);

        float halfWidth = canvasRect.rect.width * 0.5f;
        float halfHeight = canvasRect.rect.height * 0.5f;

        // How far the buttons (with their price labels) reach out from the ring's centre.
        float left = edgePadding, right = edgePadding, down = edgePadding, up = edgePadding;
        const float margin = 8f;
        if (buttons != null)
        {
            for (int i = 0; i < buttons.Length; i++)
            {
                if (buttons[i] == null)
                {
                    continue;
                }
                Bounds b = RectTransformUtility.CalculateRelativeRectTransformBounds(ring, buttons[i].transform);
                left = Mathf.Max(left, -b.min.x + margin);
                right = Mathf.Max(right, b.max.x + margin);
                down = Mathf.Max(down, -b.min.y + margin);
                up = Mathf.Max(up, b.max.y + margin);
            }
        }

        local.x = Mathf.Clamp(local.x, -halfWidth + left, halfWidth - right);
        local.y = Mathf.Clamp(local.y, -halfHeight + down, halfHeight - up);

        ring.anchoredPosition = local;
    }

    // Re-reads the prices and decides which buttons are live.
    void Refresh(Tower[] towerPrefabs)
    {
        if (buttons == null || towerPrefabs == null)
        {
            return;
        }

        for (int i = 0; i < buttons.Length; i++)
        {
            bool hasTower = i < towerPrefabs.Length && towerPrefabs[i] != null;

            if (buttons[i] != null)
            {
                buttons[i].gameObject.SetActive(hasTower);
            }

            if (!hasTower)
            {
                continue;
            }

            Tower tower = towerPrefabs[i];

            bool canAfford = GameManager.instance != null
                && GameManager.instance.CanAfford(tower.goldCost);

            if (buttons[i] != null)
            {
                // Interactable false is what actually refuses the press.
                buttons[i].interactable = canAfford;

                Image frame = buttons[i].GetComponent<Image>();

                if (frame != null)
                {
                    frame.color = canAfford ? affordableTint : tooPoorTint;
                }
            }

            if (i < icons.Length && icons[i] != null)
            {
                icons[i].color = canAfford ? affordableTint : tooPoorTint;
            }

            if (i < costLabels.Length && costLabels[i] != null)
            {
                costLabels[i].text = tower.goldCost.ToString();
                costLabels[i].color = canAfford ? affordableText : tooPoorText;
            }
        }
    }
}
