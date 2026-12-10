using UnityEngine;

/// <summary>
/// Handles player-issued commands such as movement, attack, and interactions
/// for the currently selected units.
/// </summary>
public class CommandHandler : MonoBehaviour
{
    static bool IsHiddenByFog(Selectable selectable)
    {
        if (selectable == null) return false;
        FogVisibility fog = selectable.GetComponent<FogVisibility>();
        return fog != null && !fog.IsRevealedToLocal;
    }
    [Header("References")]
    [SerializeField] private SelectionHandler selectionHandler;

    [Header("Layer Masks")]
    [SerializeField] private LayerMask groundMask;  // capa del suelo
    [SerializeField] private LayerMask targetMask;  // capa de enemigos, recursos, etc.

    [Header("Player Settings")]
    [SerializeField] private int localPlayerId = 1; // 🔹 el jugador actual

    private Camera mainCamera;

    /// <summary>
    /// Gets the main camera reference.
    /// </summary>
    private void Awake()
    {
        mainCamera = Camera.main;
    }

    /// <summary>
    /// Checks for right-click input each frame and processes commands accordingly.
    /// </summary>
    private void Update()
    {
        if (InputManager.Instance == null)
            return;

        var gameplay = InputManager.Instance.Actions.Gameplay;
        if (!gameplay.RightClick.WasPressedThisFrame())
            return;

        if (PointerUtil.IsOverUI())
            return;

        if (BuildingPlacementHandler.Instance != null &&
            BuildingPlacementHandler.Instance.IsPlacing)
            return;

        HandleCommand();
    }

    /// <summary>
    /// Determines whether the player's click is on a target (enemy, resource, etc.)
    /// or on the ground, and issues the appropriate command to the selected units.
    /// </summary>
    private void HandleCommand()
    {
        // Dynamically obtain the ID of the current local player
        int activeLocalPlayerId = PlayerManager.Instance != null
            ? PlayerManager.Instance.GetLocalPlayerId()
            : localPlayerId;

        Vector2 mousePos = InputManager.Instance.GetMousePosition();
        Ray ray = mainCamera.ScreenPointToRay(mousePos);

        RaycastHit[] targetHits = Physics.RaycastAll(ray, Mathf.Infinity, targetMask, QueryTriggerInteraction.Collide);
        float closestTargetDist = Mathf.Infinity;
        Selectable target = null;
        foreach (var hit in targetHits)
        {
            Selectable candidate = hit.collider.GetComponentInParent<Selectable>();
            if (candidate == null || IsHiddenByFog(candidate))
                continue;
            if (hit.distance < closestTargetDist)
            {
                closestTargetDist = hit.distance;
                target = candidate;
            }
        }

        if (target != null)
        {
            bool hostile = target.IsEnemyTo(activeLocalPlayerId);
                if (hostile
                    && FormationManager.Instance != null
                    && FormationManager.Instance.TryGetSharedGroup(
                        selectionHandler.SelectedObjects, out FormationGroup attackGroup))
                {
                    FormationManager.Instance.IssueFormationAttackApproach(
                        attackGroup, target, selectionHandler.SelectedObjects);

                    foreach (var obj in selectionHandler.SelectedObjects)
                    {
                        if (!obj.IsOwnedBy(activeLocalPlayerId)) continue;
                        Unit unit = obj.GetComponent<Unit>();
                        if (unit == null) continue;
                        if (!FormationManager.IsFormationEligible(unit) || !attackGroup.Contains(unit))
                            unit.ExecuteContextCommand(target);
                    }

                    return;
                }

                foreach (var obj in selectionHandler.SelectedObjects)
                {
                    if (obj.IsOwnedBy(activeLocalPlayerId))
                    {
                        Unit unit = obj.GetComponent<Unit>();
                        if (unit != null)
                            unit.ExecuteContextCommand(target);
                    }
                }
            return;
        }

        // Click on the ground → move
        if (Physics.Raycast(ray, out RaycastHit groundHit, Mathf.Infinity, groundMask))
        {
            IssueMoveToWorld(groundHit.point);
        }
    }

    /// <summary>
    /// Issues a ground move (and formation move when applicable) for locally owned
    /// selected units to <paramref name="destination"/>. Used by world ground RMB
    /// and minimap RMB. Does not raycast or run context/attack commands.
    /// </summary>
    public void IssueMoveToWorld(Vector3 destination)
    {
        if (selectionHandler == null) return;

        int activeLocalPlayerId = PlayerManager.Instance != null
            ? PlayerManager.Instance.GetLocalPlayerId()
            : localPlayerId;

        if (FormationManager.Instance != null
            && FormationManager.Instance.TryGetSharedGroup(
                selectionHandler.SelectedObjects, out FormationGroup sharedGroup))
        {
            FormationManager.Instance.IssueFormationMove(
                sharedGroup, destination, selectionHandler.SelectedObjects);

            foreach (var obj in selectionHandler.SelectedObjects)
            {
                if (!obj.IsOwnedBy(activeLocalPlayerId)) continue;

                Unit unit = obj.GetComponent<Unit>();
                if (unit == null) continue;

                if (!FormationManager.IsFormationEligible(unit) || !sharedGroup.Contains(unit))
                    unit.MoveTo(destination);
            }

            return;
        }

        foreach (var obj in selectionHandler.SelectedObjects)
        {
            if (obj.IsOwnedBy(activeLocalPlayerId))
            {
                Unit unit = obj.GetComponent<Unit>();
                if (unit != null)
                    unit.MoveTo(destination);
            }
        }
    }
}
