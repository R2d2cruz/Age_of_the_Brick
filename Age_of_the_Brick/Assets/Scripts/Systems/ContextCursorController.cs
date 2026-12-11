using System;
using UnityEngine;

/// <summary>
/// Hover cursor feedback aligned with context-command priorities.
/// Empty texture slots leave the OS cursor unchanged.
/// </summary>
public class ContextCursorController : MonoBehaviour
{
    public enum CursorState
    {
        Default = 0,
        Move = 1,
        Attack = 2,
        Gather = 3,
        Build = 4,
    }

    [Serializable]
    public struct CursorVisual
    {
        public Texture2D texture;
        public Vector2 hotspot;
    }

    [Header("References")]
    [SerializeField] private SelectionHandler selectionHandler;
    [SerializeField] private LayerMask targetMask;
    [SerializeField] private LayerMask groundMask;
    [SerializeField] private int localPlayerId = 1;

    [Header("Cursor visuals (optional)")]
    [SerializeField] private CursorVisual defaultCursor;
    [SerializeField] private CursorVisual moveCursor;
    [SerializeField] private CursorVisual attackCursor;
    [SerializeField] private CursorVisual gatherCursor;
    [SerializeField] private CursorVisual buildCursor;

    [Header("Debug")]
    [SerializeField] private bool debugLogs;

    private Camera mainCamera;
    private CursorState currentState = (CursorState)(-1); // force first ApplyState to run
    private float nextDebugHeartbeat;

    private void Awake()
    {
        mainCamera = Camera.main;
        if (selectionHandler == null)
            selectionHandler = SelectionHandler.Instance;
    }

    private void Start()
    {
        if (debugLogs)
        {
            Debug.Log(
                $"ContextCursor: active on '{name}'. selectionHandler={(selectionHandler != null)}, " +
                $"targetMask={targetMask.value}, groundMask={groundMask.value}",
                this);
        }
    }

    private void OnDisable()
    {
        ApplyState(CursorState.Default, force: true);
    }

    private void Update()
    {
        if (mainCamera == null)
            mainCamera = Camera.main;

        CursorState next = ResolveState();
        ApplyState(next, force: false);

        if (debugLogs && Time.unscaledTime >= nextDebugHeartbeat)
        {
            nextDebugHeartbeat = Time.unscaledTime + 1f;
            int selected = selectionHandler != null ? selectionHandler.SelectedObjects.Count : -1;
            Debug.Log(
                $"ContextCursor heartbeat: state={currentState}, selectedCount={selected}, overUI={PointerUtil.IsOverUI()}",
                this);
        }
    }

    CursorState ResolveState()
    {
        if (PointerUtil.IsOverUI())
            return CursorState.Default;

        if (BuildingPlacementHandler.Instance != null &&
            BuildingPlacementHandler.Instance.IsPlacing)
            return CursorState.Default;

        if (selectionHandler == null)
            selectionHandler = SelectionHandler.Instance;
        if (selectionHandler == null || selectionHandler.SelectedObjects.Count == 0)
            return CursorState.Default;

        int activeLocalPlayerId = PlayerManager.Instance != null
            ? PlayerManager.Instance.GetLocalPlayerId()
            : localPlayerId;

        if (!HasLocalOwnedUnit(activeLocalPlayerId))
            return CursorState.Default;

        if (InputManager.Instance == null || mainCamera == null)
            return CursorState.Default;

        Vector2 mousePos = InputManager.Instance.GetMousePosition();
        Ray ray = mainCamera.ScreenPointToRay(mousePos);

        Selectable target = FindClosestTarget(ray);
        if (target != null)
        {
            if (CanAnyGather(target, activeLocalPlayerId))
                return CursorState.Gather;
            if (CanAnyAttack(target, activeLocalPlayerId))
                return CursorState.Attack;
            if (CanAnyBuild(target, activeLocalPlayerId))
                return CursorState.Build;
            return CursorState.Move;
        }

        if (groundMask.value != 0 &&
            Physics.Raycast(ray, out _, Mathf.Infinity, groundMask))
            return CursorState.Move;

        return CursorState.Move;
    }

    bool HasLocalOwnedUnit(int activeLocalPlayerId)
    {
        var selected = selectionHandler.SelectedObjects;
        for (int i = 0; i < selected.Count; i++)
        {
            Selectable s = selected[i];
            if (s == null || !s.IsOwnedBy(activeLocalPlayerId))
                continue;
            if (s is Unit || s.GetComponent<Unit>() != null)
                return true;
        }
        return false;
    }

    Selectable FindClosestTarget(Ray ray)
    {
        RaycastHit[] hits = Physics.RaycastAll(
            ray, Mathf.Infinity, targetMask, QueryTriggerInteraction.Collide);
        float closest = Mathf.Infinity;
        Selectable best = null;
        for (int i = 0; i < hits.Length; i++)
        {
            Selectable candidate = hits[i].collider.GetComponentInParent<Selectable>();
            if (candidate == null || IsHiddenByFog(candidate))
                continue;
            if (hits[i].distance < closest)
            {
                closest = hits[i].distance;
                best = candidate;
            }
        }
        return best;
    }

    static bool IsHiddenByFog(Selectable selectable)
    {
        FogVisibility fog = selectable.GetComponent<FogVisibility>();
        return fog != null && !fog.IsRevealedToLocal;
    }

    bool CanAnyGather(Selectable target, int activeLocalPlayerId)
    {
        if (!target.CompareTag("Resource"))
            return false;
        Resource resource = target as Resource;
        if (resource == null)
            resource = target.GetComponent<Resource>();
        if (resource == null)
            return false;

        var selected = selectionHandler.SelectedObjects;
        for (int i = 0; i < selected.Count; i++)
        {
            Unit unit = selected[i] as Unit;
            if (unit == null)
                unit = selected[i] != null ? selected[i].GetComponent<Unit>() : null;
            if (unit == null || !unit.IsOwnedBy(activeLocalPlayerId))
                continue;
            if (unit.TryGetComponent(out IGatherer _))
                return true;
        }
        return false;
    }

    bool CanAnyAttack(Selectable target, int activeLocalPlayerId)
    {
        if (!target.IsEnemyTo(activeLocalPlayerId))
            return false;

        var selected = selectionHandler.SelectedObjects;
        for (int i = 0; i < selected.Count; i++)
        {
            Unit unit = selected[i] as Unit;
            if (unit == null)
                unit = selected[i] != null ? selected[i].GetComponent<Unit>() : null;
            if (unit == null || !unit.IsOwnedBy(activeLocalPlayerId))
                continue;
            if (unit.TryGetComponent(out IAttacker _))
                return true;
        }
        return false;
    }

    bool CanAnyBuild(Selectable target, int activeLocalPlayerId)
    {
        if (!target.CompareTag("Building") || target.IsEnemyTo(activeLocalPlayerId))
            return false;

        Building building = target as Building;
        if (building == null)
            building = target.GetComponent<Building>();
        if (building == null || building.IsFullyBuilt)
            return false;

        var selected = selectionHandler.SelectedObjects;
        for (int i = 0; i < selected.Count; i++)
        {
            Unit unit = selected[i] as Unit;
            if (unit == null)
                unit = selected[i] != null ? selected[i].GetComponent<Unit>() : null;
            if (unit == null || !unit.IsOwnedBy(activeLocalPlayerId))
                continue;
            if (unit.TryGetComponent(out IBuilder _))
                return true;
        }
        return false;
    }

    void ApplyState(CursorState state, bool force)
    {
        if (!force && state == currentState)
            return;

        currentState = state;
        CursorVisual visual = GetVisual(state);

        if (visual.texture != null)
            Cursor.SetCursor(visual.texture, visual.hotspot, CursorMode.Auto);
        else
            Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);

        if (debugLogs)
            Debug.Log($"ContextCursor: {state} (texture={(visual.texture != null ? visual.texture.name : "none")})", this);
    }

    CursorVisual GetVisual(CursorState state)
    {
        switch (state)
        {
            case CursorState.Move: return moveCursor;
            case CursorState.Attack: return attackCursor;
            case CursorState.Gather: return gatherCursor;
            case CursorState.Build: return buildCursor;
            default: return defaultCursor;
        }
    }
}
