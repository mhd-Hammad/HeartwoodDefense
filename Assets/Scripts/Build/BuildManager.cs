using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

// BuildManager: Handles tapping a build plot, opening the tower menu and paying for the chosen tower.
public class BuildManager : MonoBehaviour
{
    // Reached by the menu buttons, in the same way GameManager is reached.
    public static BuildManager instance;

    [Header("Wiring")]
    // The camera the player looks through.
    public Camera viewCamera;

    // The ring of tower choices.
    public BuildMenuUI menu;

    [Header("What can be built")]
    // The three towers, in the order the menu shows them.
    public Tower[] towerPrefabs;

    [Header("Tapping")]
    // Must be set to the BuildPlot layer.
    public LayerMask plotLayers;

    // How far the tap ray reaches.
    public float rayLength = 500f;

    // The plot whose menu is currently open, or null.
    private BuildPlot openPlot;

    private bool pressStartedOnUI = false;

    void Awake()
    {
        instance = this;

        if (viewCamera == null)
        {
            viewCamera = Camera.main;
        }
    }

    void Update()
    {
        if (Pointer.current == null || viewCamera == null)
        {
            return;
        }

        // Whether the press began over UI is decided as it lands.
        if (Pointer.current.press.wasPressedThisFrame)
        {
            pressStartedOnUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        }

        // Acted on when the finger lifts, not.
        if (!Pointer.current.press.wasReleasedThisFrame)
        {
            return;
        }

        if (CameraZoom.instance != null && CameraZoom.instance.gestureWasDrag)
        {
            return;
        }

        if (pressStartedOnUI)
        {
            return;
        }

        // A tap that landed on the menu is the menu's business, not ours.
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
        {
            return;
        }

        Vector2 screenPoint = Pointer.current.position.ReadValue();
        Ray ray = viewCamera.ScreenPointToRay(screenPoint);
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit, rayLength, plotLayers))
        {
            BuildPlot plot = hit.collider.GetComponent<BuildPlot>();

            if (plot == null)
            {
                plot = hit.collider.GetComponentInParent<BuildPlot>();
            }

            // An occupied plot is deliberately silent.
            if (plot != null && plot.IsFree())
            {
                Open(plot);
                return;
            }
        }

        Close();
    }

    void Open(BuildPlot plot)
    {
        openPlot = plot;

        // Clicked on opening only, not on closing.
        GameAudio.PlayClick();

        if (menu != null)
        {
            menu.Open(plot, towerPrefabs);
        }
    }

    public void Close()
    {
        openPlot = null;

        if (menu != null)
        {
            menu.Close();
        }
    }

    // Called by the menu buttons.
    public void ChooseTower(int index)
    {
        if (openPlot == null || towerPrefabs == null)
        {
            return;
        }

        if (index < 0 || index >= towerPrefabs.Length)
        {
            return;
        }

        Tower prefab = towerPrefabs[index];

        if (prefab == null || !openPlot.IsFree())
        {
            return;
        }

        if (GameManager.instance == null)
        {
            return;
        }

        // TrySpend both checks the price and takes the gold.
        if (!GameManager.instance.TrySpend(prefab.goldCost))
        {
            return;
        }

        openPlot.Build(prefab);

        // After TrySpend succeeded.
        GameAudio.PlayBuild();

        Close();
    }
}
