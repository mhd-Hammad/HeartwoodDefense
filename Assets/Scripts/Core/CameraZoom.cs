using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

// CameraZoom: Pinch and scroll zoom plus drag panning for the level camera, kept inside the map.
public class CameraZoom : MonoBehaviour
{
    public static CameraZoom instance;

    [Header("Range, as a multiple of the authored framing")]
    // How far IN the player may pinch.
    public float maxZoomIn = 0.7f;

    // How far OUT the player may pinch.
    public float maxZoomOut = 1.2f;

    [Header("Feel")]
    // Orthographic units gained per pixel the two fingers travel apart.
    public float pinchSensitivity = 0.010f;

    // How quickly the view chases the fingers.
    public float smoothing = 12f;

    // Mouse wheel equivalent, in orthographic units per notch.
    public float wheelSensitivity = 0.6f;

    // One finger (or the mouse) dragged further than this, in screen pixels, is a pan.
    public float dragThreshold = 18f;

    [Header("State - shown for tuning, do not set by hand")]
    // True once the current press has turned into a drag or a pinch.
    public bool gestureWasDrag = false;

    public float defaultSize = 0f;
    public float minSize = 0f;
    public float maxSize = 0f;
    public float targetSize = 0f;

    private Camera cam;
    private Vector3 authoredPosition;
    private Vector2 authoredCentre;
    private Vector2 targetCentre;
    private float cameraHeight;
    private float sinPitch;

    void Awake()
    {
        instance = this;

        cam = GetComponent<Camera>();

        if (cam == null)
        {
            cam = Camera.main;
        }

        if (cam == null)
        {
            Debug.LogError(name + ": CameraZoom needs a Camera.");
            enabled = false;
            return;
        }

        defaultSize = cam.orthographicSize;
        targetSize = defaultSize;

        cameraHeight = cam.transform.position.y;

        float pitch = cam.transform.eulerAngles.x * Mathf.Deg2Rad;
        sinPitch = Mathf.Sin(pitch);

        if (sinPitch < 0.01f)
        {
            Debug.LogError(name + ": CameraZoom expects a camera tilted down onto the level.");
            enabled = false;
            return;
        }

        authoredPosition = cam.transform.position;
        authoredCentre = GroundCentre();
        targetCentre = authoredCentre;
    }

    // The point on the ground the middle of the screen is looking at.
    Vector2 GroundCentre()
    {
        float pitch = cam.transform.eulerAngles.x * Mathf.Deg2Rad;
        return new Vector2(
            cam.transform.position.x,
            cam.transform.position.z + cameraHeight / Mathf.Tan(pitch));
    }

    // Half the ground area the view covers, at a given orthographic size.
    Vector2 HalfExtents(float size)
    {
        return new Vector2(size * cam.aspect, size / sinPitch);
    }

    void Update()
    {
        if (cam == null)
        {
            return;
        }

        // Recomputed every frame.
        minSize = defaultSize * Mathf.Clamp(maxZoomIn, 0.2f, 1f);
        maxSize = defaultSize * Mathf.Max(1f, maxZoomOut);

        if (ReadPinch())
        {
            gestureWasDrag = true;
        }
        else
        {
            ReadDrag();
            ReadWheel();
        }

        targetSize = Mathf.Clamp(targetSize, minSize, maxSize);
        targetCentre = ClampCentre(targetCentre, targetSize);

        // Unscaled, so the view still answers the fingers after a win or a loss has frozen the clock and the player wants to look over the board.
        float k = 1f - Mathf.Exp(-smoothing * Time.unscaledDeltaTime);

        float size = Mathf.Lerp(cam.orthographicSize, targetSize, k);
        Vector2 centre = Vector2.Lerp(GroundCentre(), targetCentre, k);

        // Land exactly on the target once the drift is sub-pixel.
        if (Mathf.Abs(size - targetSize) < 0.005f)
        {
            size = targetSize;
        }

        if ((centre - targetCentre).sqrMagnitude < 0.000025f)
        {
            centre = targetCentre;
        }

        Apply(size, centre);
    }

    // Keeps the view inside the rectangle the authored framing covers.
    Vector2 ClampCentre(Vector2 centre, float size)
    {
        Vector2 room = HalfExtents(defaultSize) - HalfExtents(size);

        if (room.x <= 0f)
        {
            centre.x = authoredCentre.x;
        }
        else
        {
            centre.x = Mathf.Clamp(centre.x, authoredCentre.x - room.x, authoredCentre.x + room.x);
        }

        if (room.y <= 0f)
        {
            centre.y = authoredCentre.y;
        }
        else
        {
            centre.y = Mathf.Clamp(centre.y, authoredCentre.y - room.y, authoredCentre.y + room.y);
        }

        return centre;
    }

    void Apply(float size, Vector2 centre)
    {
        cam.orthographicSize = size;

        // At the resting framing, write the authored position straight back.
        if (size == defaultSize && centre == authoredCentre)
        {
            cam.transform.position = authoredPosition;
            return;
        }

        float pitch = cam.transform.eulerAngles.x * Mathf.Deg2Rad;

        cam.transform.position = new Vector3(
            centre.x,
            cameraHeight,
            centre.y - cameraHeight / Mathf.Tan(pitch));
    }

    // The ground point currently under a screen position, worked out from the view rectangle.
    Vector2 GroundUnderScreen(Vector2 screenPosition, Vector2 centre, float size)
    {
        if (cam.pixelWidth <= 0 || cam.pixelHeight <= 0)
        {
            return centre;
        }

        float u = (screenPosition.x / cam.pixelWidth) * 2f - 1f;
        float v = (screenPosition.y / cam.pixelHeight) * 2f - 1f;

        Vector2 half = HalfExtents(size);

        return new Vector2(centre.x + u * half.x, centre.y + v * half.y);
    }

    // Moves the centre so that 'anchor' stays under the same screen position after the size change.
    void KeepAnchorUnderScreen(Vector2 anchor, Vector2 screenPosition, float size)
    {
        if (cam.pixelWidth <= 0 || cam.pixelHeight <= 0)
        {
            return;
        }

        float u = (screenPosition.x / cam.pixelWidth) * 2f - 1f;
        float v = (screenPosition.y / cam.pixelHeight) * 2f - 1f;

        Vector2 half = HalfExtents(size);

        targetCentre = new Vector2(anchor.x - u * half.x, anchor.y - v * half.y);
    }

    // Returns true when two fingers are down, whether or not they moved.
    bool ReadPinch()
    {
        Touchscreen screen = Touchscreen.current;

        if (screen == null)
        {
            return false;
        }

        TouchControl first = null;
        TouchControl second = null;

        for (int i = 0; i < screen.touches.Count; i++)
        {
            TouchControl touch = screen.touches[i];

            if (!touch.press.isPressed)
            {
                continue;
            }

            if (first == null)
            {
                first = touch;
            }
            else
            {
                second = touch;
                break;
            }
        }

        if (first == null || second == null)
        {
            return false;
        }

        Vector2 nowA = first.position.ReadValue();
        Vector2 nowB = second.position.ReadValue();
        Vector2 moveA = first.delta.ReadValue();
        Vector2 moveB = second.delta.ReadValue();

        // Ignore a frame where neither finger actually travelled.
        if (moveA.sqrMagnitude < 0.01f && moveB.sqrMagnitude < 0.01f)
        {
            return true;
        }

        float apartNow = (nowA - nowB).magnitude;
        float apartBefore = ((nowA - moveA) - (nowB - moveB)).magnitude;

        Vector2 midpoint = (nowA + nowB) * 0.5f;
        Vector2 anchor = GroundUnderScreen(midpoint, targetCentre, targetSize);

        // Fingers moving apart shrinks the orthographic size, which is zooming in.
        targetSize = targetSize - (apartNow - apartBefore) * pinchSensitivity;
        targetSize = Mathf.Clamp(targetSize, minSize, maxSize);

        KeepAnchorUnderScreen(anchor, midpoint, targetSize);

        return true;
    }

    private Vector2 pressStart;
    private bool pressOnUI = false;

    // One-finger pan.
    void ReadDrag()
    {
        Pointer pointer = Pointer.current;

        if (pointer == null)
        {
            return;
        }

        Vector2 now = pointer.position.ReadValue();

        if (pointer.press.wasPressedThisFrame)
        {
            pressStart = now;
            gestureWasDrag = false;

            // A press that starts on a button belongs to the button.
            pressOnUI = UnityEngine.EventSystems.EventSystem.current != null
                && UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject();
            return;
        }

        if (!pointer.press.isPressed || pressOnUI)
        {
            return;
        }

        float threshold = dragThreshold * Mathf.Max(1f, Screen.dpi / 160f);

        if (!gestureWasDrag && (now - pressStart).magnitude < threshold)
        {
            return;
        }

        gestureWasDrag = true;

        Vector2 delta = pointer.delta.ReadValue();

        if (delta.sqrMagnitude < 0.0001f || cam.pixelWidth <= 0 || cam.pixelHeight <= 0)
        {
            return;
        }

        // Screen pixels to ground units, so the ground stays under the finger.
        Vector2 half = HalfExtents(targetSize);
        targetCentre = targetCentre - new Vector2(
            delta.x / cam.pixelWidth * 2f * half.x,
            delta.y / cam.pixelHeight * 2f * half.y);
    }

    void ReadWheel()
    {
        Mouse mouse = Mouse.current;

        if (mouse == null)
        {
            return;
        }

        // The Input System reports a wheel notch as 120.
        float wheel = mouse.scroll.ReadValue().y;

        if (Mathf.Abs(wheel) < 0.01f)
        {
            return;
        }

        Vector2 pointer = mouse.position.ReadValue();
        Vector2 anchor = GroundUnderScreen(pointer, targetCentre, targetSize);

        targetSize = targetSize - Mathf.Sign(wheel) * wheelSensitivity;
        targetSize = Mathf.Clamp(targetSize, minSize, maxSize);

        KeepAnchorUnderScreen(anchor, pointer, targetSize);
    }
}
