using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Handles unit and building selection using mouse clicks and drag-box selection.
/// Maintains the current selection state and notifies interested systems when
/// the selection changes.
/// </summary>
public class SelectionHandler : MonoBehaviour
{
    /// <summary>
    /// Singleton instance of the selection handler.
    /// </summary>
    public static SelectionHandler Instance { get; private set; }

    [Header("Click Selection")]

    /// <summary>
    /// Layer mask used to detect selectable entities.
    /// </summary>
    [SerializeField] private LayerMask selectableMask;

    [Header("Drag Selection")]

    /// <summary>
    /// UI element used to display the drag selection rectangle.
    /// </summary>
    [SerializeField] private RectTransform selectionBoxUI;

    [Header("Double Click")]

    /// <summary>
    /// Max seconds between clicks to count as double-click select-same-type.
    /// </summary>
    [SerializeField] private float doubleClickSeconds = 0.35f;

    [Header("Debug")]

    /// <summary>
    /// Enables additional debug logging.
    /// </summary>
    [SerializeField] private bool debugLogs = false;

    /// <summary>
    /// Initial mouse position when starting a selection.
    /// </summary>
    private Vector2 startPos;

    /// <summary>
    /// Current or final mouse position during selection.
    /// </summary>
    private Vector2 endPos;

    /// <summary>
    /// Collection of currently selected entities.
    /// </summary>
    public List<Selectable> SelectedObjects { get; private set; } = new List<Selectable>();

    /// <summary>
    /// Triggered whenever the selection changes.
    /// Used by UI systems and gameplay controllers.
    /// </summary>
    public event Action<List<Selectable>> OnSelectionChanged;

    /// <summary>
    /// Cached reference to the main camera.
    /// </summary>
    private Camera mainCamera;

    /// <summary>
    /// Parent canvas used to convert screen coordinates
    /// into UI coordinates for the drag box.
    /// </summary>
    private Canvas parentCanvas;

    /// <summary>
    /// Identifier of the local player.
    /// </summary>
    [SerializeField] private int localPlayerId = 1;

    /// <summary>
    /// Cached reference to the local player.
    /// </summary>
    private Player localPlayer;

    /// <summary>
    /// True after LeftClick callbacks are wired to <see cref="InputManager"/>.
    /// </summary>
    private bool inputSubscribed;

    /// <summary>
    /// True while a left-click selection session started on the world (not UI).
    /// </summary>
    private bool selectionSessionActive;

    private float lastClickTime = float.NegativeInfinity;
    private UnitStats lastClickedUnitStats;

    private void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
        {
            Destroy(gameObject);
            return;
        }

        mainCamera = Camera.main;

        if (selectionBoxUI != null)
        {
            parentCanvas = selectionBoxUI.GetComponentInParent<Canvas>();
            selectionBoxUI.gameObject.SetActive(false);
        }
    }

    private void Start()
    {
        // InputManager.Awake may run after this component's OnEnable on the same
        // GameObject; Start always runs after every Awake, so retry subscription here.
        TrySubscribeInput();

        if (PlayerManager.Instance != null)
        {
            PlayerManager.Instance.OnLocalPlayerChanged += HandleLocalPlayerChanged;

            Player currentLocal = PlayerManager.Instance.GetLocalPlayer();
            if (currentLocal != null)
            {
                HandleLocalPlayerChanged(currentLocal);
            }
        }
    }

    private void OnDestroy()
    {
        if (PlayerManager.Instance != null)
        {
            PlayerManager.Instance.OnLocalPlayerChanged -= HandleLocalPlayerChanged;
        }
    }

    /// <summary>
    /// Updates local player references when ownership changes.
    /// </summary>
    /// <param name="newLocalPlayer">
    /// Newly assigned local player.
    /// </param>
    private void HandleLocalPlayerChanged(Player newLocalPlayer)
    {
        localPlayer = newLocalPlayer;
        localPlayerId = newLocalPlayer.playerId;
    }

    /// <summary>
    /// Subscribes to input events used for unit and building selection.
    /// </summary>
    private void OnEnable()
    {
        TrySubscribeInput();
    }

    /// <summary>
    /// Unsubscribes from selection input events.
    /// </summary>
    private void OnDisable()
    {
        UnsubscribeInput();
    }

    /// <summary>
    /// Wires LeftClick if InputManager is ready and not already subscribed.
    /// </summary>
    private void TrySubscribeInput()
    {
        if (inputSubscribed)
            return;

        if (InputManager.Instance == null)
            return;

        var gameplay = InputManager.Instance.Actions.Gameplay;
        gameplay.LeftClick.started += OnLeftClickStarted;
        gameplay.LeftClick.canceled += OnLeftClickCanceled;
        inputSubscribed = true;
    }

    /// <summary>
    /// Unwires LeftClick when previously subscribed.
    /// </summary>
    private void UnsubscribeInput()
    {
        if (!inputSubscribed)
            return;

        if (InputManager.Instance != null)
        {
            var gameplay = InputManager.Instance.Actions.Gameplay;
            gameplay.LeftClick.started -= OnLeftClickStarted;
            gameplay.LeftClick.canceled -= OnLeftClickCanceled;
        }

        inputSubscribed = false;
    }

    /// <summary>
    /// Triggered when the left mouse button is pressed.
    /// Begins a click or drag selection operation.
    /// </summary>
    /// <param name="ctx">
    /// Input callback context provided by the Unity Input System.
    /// </param>
    private void OnLeftClickStarted(InputAction.CallbackContext ctx)
    {
        OnLeftClickDown();
    }

    /// <summary>
    /// Triggered when the left mouse button is released.
    /// Completes the current click or drag selection operation.
    /// </summary>
    /// <param name="ctx">
    /// Input callback context provided by the Unity Input System.
    /// </param>
    private void OnLeftClickCanceled(InputAction.CallbackContext ctx)
    {
        OnLeftClickUp();
    }

    /// <summary>
    /// Begins a click or drag selection operation.
    /// </summary>
    private void OnLeftClickDown()
    {
        // Ignore selection while placing a building.
        if (BuildingPlacementHandler.Instance != null &&
            BuildingPlacementHandler.Instance.IsPlacing)
        {
            selectionSessionActive = false;
            return;
        }

        if (PointerUtil.IsOverUI())
        {
            selectionSessionActive = false;
            return;
        }

        if (InputManager.Instance == null)
        {
            selectionSessionActive = false;
            return;
        }

        selectionSessionActive = true;
        startPos = InputManager.Instance.GetMousePosition();

        if (selectionBoxUI != null)
            selectionBoxUI.gameObject.SetActive(true);
    }

    /// <summary>
    /// Completes a click or drag selection operation.
    /// </summary>
    private void OnLeftClickUp()
    {
        if (BuildingPlacementHandler.Instance != null &&
            BuildingPlacementHandler.Instance.IsPlacing)
        {
            selectionSessionActive = false;
            if (selectionBoxUI != null)
                selectionBoxUI.gameObject.SetActive(false);

            return;
        }

        if (!selectionSessionActive)
        {
            if (selectionBoxUI != null)
                selectionBoxUI.gameObject.SetActive(false);

            return;
        }

        selectionSessionActive = false;

        if (InputManager.Instance == null)
        {
            if (selectionBoxUI != null)
                selectionBoxUI.gameObject.SetActive(false);
            return;
        }

        endPos = InputManager.Instance.GetMousePosition();

        if (selectionBoxUI != null)
            selectionBoxUI.gameObject.SetActive(false);

        if (Vector2.Distance(endPos, startPos) < 10f)
        {
            HandleSingleClick(endPos);
        }
        else
        {
            lastClickedUnitStats = null;
            lastClickTime = float.NegativeInfinity;
            HandleDragSelection();
        }
    }

    static bool IsShiftHeld()
    {
        if (Keyboard.current == null)
            return false;
        return Keyboard.current.leftShiftKey.isPressed
               || Keyboard.current.rightShiftKey.isPressed;
    }

    static bool IsHiddenByFog(Selectable selectable)
    {
        if (selectable == null) return true;
        FogVisibility fog = selectable.GetComponent<FogVisibility>();
        return fog != null && !fog.IsRevealedToLocal;
    }

    /// <summary>
    /// Removes fog-hidden entities from the current selection and notifies listeners if needed.
    /// </summary>
    public void PruneFogHiddenSelection()
    {
        bool changed = false;
        for (int i = SelectedObjects.Count - 1; i >= 0; i--)
        {
            Selectable s = SelectedObjects[i];
            if (s == null || IsHiddenByFog(s))
            {
                if (s != null)
                    s.Deselect();
                SelectedObjects.RemoveAt(i);
                changed = true;
            }
        }
        if (changed)
            NotifySelectionChanged();
    }

    /// <summary>
    /// Processes a single-click selection.
    /// Attempts to select the closest selectable object
    /// under the mouse cursor.
    /// </summary>
    /// <param name="clickPos">
    /// Mouse position in screen coordinates.
    /// </param>
    private void HandleSingleClick(Vector2 clickPos)
    {
        if (PointerUtil.IsOverUI())
            return;

        bool additive = IsShiftHeld();
        Selectable selectable = FindSelectableAt(clickPos);

        if (selectable == null)
        {
            lastClickedUnitStats = null;
            lastClickTime = float.NegativeInfinity;
            if (additive)
                return;

            ClearSelection();
            NotifySelectionChanged();
            return;
        }

        Unit unit = selectable as Unit;
        int activeLocalPlayerId = localPlayer != null
            ? localPlayer.playerId
            : localPlayerId;
        bool localOwnedUnit = unit != null
            && unit.stats != null
            && unit.IsOwnedBy(activeLocalPlayerId);

        float now = Time.unscaledTime;
        bool isDoubleClick = localOwnedUnit
            && unit.stats == lastClickedUnitStats
            && (now - lastClickTime) <= doubleClickSeconds;

        if (isDoubleClick)
        {
            SelectAllOfTypeOnScreen(unit.stats, additive);
            lastClickedUnitStats = null;
            lastClickTime = float.NegativeInfinity;
            return;
        }

        if (!additive)
            ClearSelection();

        AddToSelection(selectable);
        NotifySelectionChanged();

        if (localOwnedUnit)
        {
            lastClickTime = now;
            lastClickedUnitStats = unit.stats;
        }
        else
        {
            lastClickedUnitStats = null;
            lastClickTime = float.NegativeInfinity;
        }
    }

    Selectable FindSelectableAt(Vector2 clickPos)
    {
        Ray ray = mainCamera.ScreenPointToRay(clickPos);

        if (Physics.Raycast(ray, out RaycastHit hit, Mathf.Infinity, selectableMask.value, QueryTriggerInteraction.Collide))
        {
            Selectable selectable = hit.collider.GetComponentInParent<Selectable>();
            if (selectable != null && !IsHiddenByFog(selectable))
                return selectable;
        }

        RaycastHit[] hits = Physics.RaycastAll(ray, Mathf.Infinity, ~0, QueryTriggerInteraction.Collide);
        float closestDist = Mathf.Infinity;
        Selectable closestSelectable = null;

        foreach (var h in hits)
        {
            var candidate = h.collider.GetComponentInParent<Selectable>();
            if (candidate != null && !IsHiddenByFog(candidate) && h.distance < closestDist)
            {
                closestDist = h.distance;
                closestSelectable = candidate;
            }
        }

        return closestSelectable;
    }

    /// <summary>
    /// Selects all local units with the given stats that are currently on screen.
    /// </summary>
    void SelectAllOfTypeOnScreen(UnitStats stats, bool additive)
    {
        if (stats == null || localPlayer == null || mainCamera == null)
            return;

        if (!additive)
            ClearSelection();

        List<Unit> units = localPlayer.Registry.allUnits;
        for (int i = 0; i < units.Count; i++)
        {
            Unit unit = units[i];
            if (unit == null || unit.stats != stats)
                continue;
            if (IsHiddenByFog(unit))
                continue;
            if (!IsOnScreen(unit.transform.position))
                continue;

            AddToSelection(unit);
        }

        NotifySelectionChanged();
    }

    bool IsOnScreen(Vector3 worldPos)
    {
        Vector3 screenPos = mainCamera.WorldToScreenPoint(worldPos);
        return screenPos.z > 0f
               && screenPos.x >= 0f && screenPos.x <= Screen.width
               && screenPos.y >= 0f && screenPos.y <= Screen.height;
    }

    /// <summary>
    /// Processes drag-box selection and selects all valid units
    /// inside the screen-space rectangle.
    /// </summary>
    private void HandleDragSelection()
    {
        if (localPlayer == null)
            return;

        Vector2 min = Vector2.Min(startPos, endPos);
        Vector2 max = Vector2.Max(startPos, endPos);

        if (!IsShiftHeld())
            ClearSelection();

        List<Unit> units = localPlayer.Registry.GetUnitsInScreenRect(mainCamera, min, max);

        foreach (var unit in units)
        {
            if (IsHiddenByFog(unit)) continue;
            AddToSelection(unit);
        }

        NotifySelectionChanged();
    }

    private void Update()
    {
        if (InputManager.Instance != null &&
            InputManager.Instance.Actions.Gameplay.LeftClick.IsPressed())
        {
            // Ignore selection box updates while placing a building.
            if (BuildingPlacementHandler.Instance != null &&
                BuildingPlacementHandler.Instance.IsPlacing)
                return;

            endPos = InputManager.Instance.GetMousePosition();
            UpdateSelectionBox();
        }
    }

    /// <summary>
    /// Updates the visual drag-selection rectangle.
    /// </summary>
    private void UpdateSelectionBox()
    {
        if (selectionBoxUI == null || parentCanvas == null) return;

        Vector2 localStart, localEnd;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            parentCanvas.transform as RectTransform, startPos,
            parentCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : parentCanvas.worldCamera,
            out localStart);

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            parentCanvas.transform as RectTransform, endPos,
            parentCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : parentCanvas.worldCamera,
            out localEnd);

        Vector2 min = Vector2.Min(localStart, localEnd);
        Vector2 max = Vector2.Max(localStart, localEnd);
        Vector2 size = max - min;

        selectionBoxUI.anchoredPosition = min;
        selectionBoxUI.sizeDelta = size;
    }

    /// <summary>
    /// Adds a selectable entity to the current selection.
    /// </summary>
    /// <param name="selectable">
    /// Entity to be selected.
    /// </param>
    private void AddToSelection(Selectable selectable)
    {
        if (selectable == null || IsHiddenByFog(selectable))
            return;

        if (!SelectedObjects.Contains(selectable))
        {
            SelectedObjects.Add(selectable);
            selectable.Select();
        }
    }

    /// <summary>
    /// Clears the current selection and deselects all entities.
    /// </summary>
    private void ClearSelection()
    {
        foreach (var obj in SelectedObjects)
        {
            obj.Deselect();
        }
        SelectedObjects.Clear();
    }

    /// <summary>
    /// Replaces the current selection with the given selectables (local-owned filter optional at caller).
    /// </summary>
    /// <param name="newSelection">New selection list, or null to clear.</param>
    public void SetSelection(List<Selectable> newSelection)
    {
        ClearSelection();
        if (newSelection == null)
        {
            NotifySelectionChanged();
            return;
        }

        for (int i = 0; i < newSelection.Count; i++)
        {
            Selectable s = newSelection[i];
            if (s == null || s.state != SelectableState.Alive || IsHiddenByFog(s)) continue;
            AddToSelection(s);
        }

        NotifySelectionChanged();
    }

    /// <summary>
    /// Notifies all listeners that the current selection has changed.
    /// </summary>
    public void NotifySelectionChanged()
    {
        OnSelectionChanged?.Invoke(SelectedObjects);
    }
}