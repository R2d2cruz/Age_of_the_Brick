using UnityEngine;

/// <summary>
/// Local-player fog presentation for a unit/building. Driven by FogOfWarSystem only.
/// Does not query VisionGrid. Does not deactivate the root GameObject.
/// </summary>
[DisallowMultipleComponent]
public class FogVisibility : MonoBehaviour
{
    bool _revealedToLocal = true;
    bool _initialized;
    bool _hasCachedReveal;
    Renderer[] _renderers;
    bool[] _rendererWasEnabled;
    Selectable _selectable;
    Unit _unit;
    GameObject _selectionCircle;

    /// <summary>True when this entity should be shown/selectable for the local player.</summary>
    public bool IsRevealedToLocal => _revealedToLocal;

    void Awake()
    {
        CacheTargets();
        if (PlayerManager.Instance != null && _selectable != null)
        {
            int localId = PlayerManager.Instance.GetLocalPlayerId();
            if (_selectable.IsEnemyTo(localId))
                SetRevealedToLocal(false);
        }
    }

    void CacheTargets()
    {
        if (_initialized) return;
        _selectable = GetComponent<Selectable>();
        _unit = GetComponent<Unit>();
        _selectionCircle = _selectable != null ? _selectable.selectionCircle : null;

        var mesh = GetComponentsInChildren<MeshRenderer>(true);
        var skinned = GetComponentsInChildren<SkinnedMeshRenderer>(true);
        _renderers = new Renderer[mesh.Length + skinned.Length];
        int i = 0;
        for (int m = 0; m < mesh.Length; m++) _renderers[i++] = mesh[m];
        for (int s = 0; s < skinned.Length; s++) _renderers[i++] = skinned[s];

        _rendererWasEnabled = new bool[_renderers.Length];
        for (int r = 0; r < _renderers.Length; r++)
            _rendererWasEnabled[r] = _renderers[r] != null && _renderers[r].enabled;

        _initialized = true;
    }

    /// <summary>
    /// Sets local reveal state. Only FogOfWarSystem should call this.
    /// </summary>
    public void SetRevealedToLocal(bool revealed)
    {
        CacheTargets();
        if (_hasCachedReveal && revealed == _revealedToLocal)
            return;

        _hasCachedReveal = true;
        _revealedToLocal = revealed;
        Apply(revealed);
    }

    void Apply(bool revealed)
    {
        for (int i = 0; i < _renderers.Length; i++)
        {
            Renderer r = _renderers[i];
            if (r == null) continue;
            if (revealed)
                r.enabled = _rendererWasEnabled[i];
            else
            {
                _rendererWasEnabled[i] = r.enabled;
                r.enabled = false;
            }
        }

        if (_selectionCircle != null)
        {
            if (revealed)
            {
                // Only show circle if still selected; otherwise stay off.
                bool show = _selectable != null && _selectable.IsSelected;
                _selectionCircle.SetActive(show);
            }
            else
                _selectionCircle.SetActive(false);
        }

        if (_unit != null && HealthBarsManager.Instance != null)
            HealthBarsManager.Instance.SetUnitBarVisible(_unit, revealed);
    }
}