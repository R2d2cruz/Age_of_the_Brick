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