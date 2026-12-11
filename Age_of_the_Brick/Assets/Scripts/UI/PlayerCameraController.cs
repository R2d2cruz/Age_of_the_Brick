using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerCameraController : MonoBehaviour
{
    [Header("Config")]
    public float moveSpeed = 10f;
    public float edgeScrollSpeed = 15f;
    [Tooltip("Pixel band from each screen edge. Wider = more noticeable speed ramp.")]
    public float edgeSize = 80f;
    [Tooltip("Speed factor at the inner edge of the band (1 = full edgeScrollSpeed at the screen border).")]
    [Range(0f, 1f)]
    public float edgeMinSpeedFactor = 0.25f;

    [Header("Middle Mouse Pan")]
    [Tooltip("World units moved per screen pixel while middle-mouse dragging (grab pan).")]
    public float middlePanSensitivity = 0.04f;

    [Header("Zoom")]
    public float zoomSpeed = 10f;
    public float minZoom = 10f; // minimum camera height
    public float maxZoom = 50f; // maximum camera height

    private Camera cam;
    private bool middlePanning;
    private Vector2 lastMiddleMousePos;

    private void Awake()
    {
        cam = Camera.main;
    }

    void Update()
    {
        HandleMiddlePan();
        HandleMovement();
        HandleZoom();
    }

    private void HandleMiddlePan()
    {
        if (cam == null || InputManager.Instance == null)
        {
            middlePanning = false;
            return;
        }

        var middle = InputManager.Instance.Actions.Gameplay.MiddleClick;

        if (middle.WasPressedThisFrame())
        {
            if (PointerUtil.IsOverUI())
            {
                middlePanning = false;
                return;
            }

            middlePanning = true;
            lastMiddleMousePos = InputManager.Instance.GetMousePosition();
            return;
        }

        if (!middlePanning)
            return;

        if (!middle.IsPressed())
        {
            middlePanning = false;
            return;
        }

        Vector2 mousePos = InputManager.Instance.GetMousePosition();
        Vector2 delta = mousePos - lastMiddleMousePos;
        lastMiddleMousePos = mousePos;

        if (delta.sqrMagnitude < 0.0001f)
            return;

        Vector3 camForward = cam.transform.forward;
        Vector3 camRight = cam.transform.right;
        camForward.y = 0f;
        camRight.y = 0f;
        camForward.Normalize();
        camRight.Normalize();

        // Grab-style: content follows the cursor.
        Vector3 move = (-camRight * delta.x - camForward * delta.y) * middlePanSensitivity;
        transform.Translate(move, Space.World);
    }

    private void HandleMovement()
    {
        if (cam == null)
            return;

        Vector3 keyboardDir = Vector3.zero;
        Vector3 edgeDir = Vector3.zero;

        if (Keyboard.current != null)
        {
            if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed)
                keyboardDir += Vector3.forward;
            if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed)
                keyboardDir += Vector3.back;
            if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed)
                keyboardDir += Vector3.left;
            if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed)
                keyboardDir += Vector3.right;
        }

        // Skip edge scroll while middle-mouse panning to avoid fighting the drag.
        float edgeBand = Mathf.Max(edgeSize, 0.0001f);
        if (!middlePanning && InputManager.Instance != null)
        {
            Vector2 mousePos = InputManager.Instance.GetMousePosition();

            // Linear penetration remapped to [edgeMinSpeedFactor, 1] so shallow entry still pans.
            if (mousePos.x <= edgeBand)
                edgeDir += Vector3.left * EdgeSpeedFactor(mousePos.x, edgeBand);
            else if (mousePos.x >= Screen.width - edgeBand)
                edgeDir += Vector3.right * EdgeSpeedFactor(Screen.width - mousePos.x, edgeBand);

            if (mousePos.y <= edgeBand)
                edgeDir += Vector3.back * EdgeSpeedFactor(mousePos.y, edgeBand);
            else if (mousePos.y >= Screen.height - edgeBand)
                edgeDir += Vector3.forward * EdgeSpeedFactor(Screen.height - mousePos.y, edgeBand);
        }

        Vector3 camForward = cam.transform.forward;
        Vector3 camRight = cam.transform.right;

        camForward.y = 0f;
        camRight.y = 0f;

        camForward.Normalize();
        camRight.Normalize();

        Vector3 move = Vector3.zero;
        if (keyboardDir.sqrMagnitude > 0f)
            move += (camForward * keyboardDir.z + camRight * keyboardDir.x).normalized * moveSpeed;
        if (edgeDir.sqrMagnitude > 0f)
            move += (camForward * edgeDir.z + camRight * edgeDir.x) * edgeScrollSpeed;

        if (move.sqrMagnitude > 0f)
            transform.Translate(move * Time.deltaTime, Space.World);
    }

    private void HandleZoom()
    {
        if (cam == null || InputManager.Instance == null)
            return;

        float scroll = InputManager.Instance.Actions.Gameplay.Scroll.ReadValue<Vector2>().y;

        if (Mathf.Abs(scroll) > 0.01f)
        {
            float newHeight = Mathf.Clamp(
                transform.position.y - scroll * zoomSpeed * Time.deltaTime,
                minZoom,
                maxZoom);
            Vector3 pos = transform.position;
            pos.y = newHeight;
            transform.position = pos;
        }
    }

    /// <summary>
    /// Maps distance-from-border (0 = on border, edgeBand = inner edge) to a [min,1] speed factor.
    /// </summary>
    private float EdgeSpeedFactor(float distanceFromBorder, float edgeBand)
    {
        float t = Mathf.Clamp01(1f - distanceFromBorder / edgeBand);
        return Mathf.Lerp(edgeMinSpeedFactor, 1f, t);
    }

    /// <summary>
    /// Pans the camera rig on XZ so the ground point under the view center moves toward <paramref name="worldPoint"/>.
    /// </summary>
    public void FocusOnWorldPoint(Vector3 worldPoint)
    {
        Vector3 camPos = cam != null ? cam.transform.position : transform.position;
        Vector3 delta = worldPoint - GetLookTargetApprox(camPos);
        delta.y = 0f;
        transform.position += delta;
    }

    private Vector3 GetLookTargetApprox(Vector3 camPos)
    {
        Plane ground = new Plane(Vector3.up, Vector3.zero);
        Vector3 forward = cam != null ? cam.transform.forward : Vector3.down;
        Ray ray = new Ray(camPos, forward);
        if (ground.Raycast(ray, out float enter))
            return ray.GetPoint(enter);

        Vector3 p = camPos;
        p.y = 0f;
        return p;
    }
}
