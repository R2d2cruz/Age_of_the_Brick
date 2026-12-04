using System.Collections.Generic;
using UnityEngine;

public class MenuNavigator : MonoBehaviour
{
    [System.Serializable]
    public class PanelEntry
    {
        public string id;
        public GameObject root;
    }

    [SerializeField] private List<PanelEntry> panels = new List<PanelEntry>();
    [SerializeField] private string initialPanelId = "Principal";

    /// <summary>Replaces panel entries and shows the initial panel.</summary>
    public void Configure(List<PanelEntry> entries, string initialId = "Principal")
    {
        panels = entries ?? new List<PanelEntry>();
        initialPanelId = string.IsNullOrEmpty(initialId) ? "Principal" : initialId;
        Show(initialPanelId);
    }

    void Start() => Show(initialPanelId);

    public void Show(string panelId)
    {
        for (int i = 0; i < panels.Count; i++)
        {
            PanelEntry e = panels[i];
            if (e?.root == null) continue;
            e.root.SetActive(e.id == panelId);
        }
    }
}