using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// AoE III–style overlay: large hero buttons shown when starting an age-up research.
/// </summary>
public class HeroAgeUpPanel : MonoBehaviour
{
    public static HeroAgeUpPanel Instance { get; private set; }

    [SerializeField] private RectTransform root;
    [SerializeField] private TextMeshProUGUI titleLabel;
    [SerializeField] private RectTransform optionsRoot;
    [SerializeField] private bool buildUiAtRuntime = true;

    Player _owner;
    TechSO _ageTech;
    TechResearcher _researcher;
    readonly List<GameObject> _optionObjects = new List<GameObject>();

    void Awake()
    {
        Instance = this;
        if (buildUiAtRuntime)
            EnsureRuntimeUi();
        Hide();
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    /// <summary>
    /// Finds an existing panel or creates one under the first overlay Canvas.
    /// </summary>
    public static HeroAgeUpPanel EnsureExists()
    {
        if (Instance != null)
            return Instance;

        HeroAgeUpPanel existing = FindFirstObjectByType<HeroAgeUpPanel>();
        if (existing != null)
        {
            Instance = existing;
            return existing;
        }

        Canvas canvas = FindHudCanvas();
        if (canvas == null)
        {
            Debug.LogError("[HeroAgeUpPanel] No Canvas found; cannot open age-up panel.");
            return null;
        }

        var go = new GameObject("HeroAgeUpPanel", typeof(RectTransform), typeof(HeroAgeUpPanel));
        go.transform.SetParent(canvas.transform, false);
        var panel = go.GetComponent<HeroAgeUpPanel>();
        panel.buildUiAtRuntime = true;
        panel.EnsureRuntimeUi();
        Instance = panel;
        return panel;
    }

    static Canvas FindHudCanvas()
    {
        Canvas[] canvases = FindObjectsByType<Canvas>(FindObjectsSortMode.None);
        Canvas best = null;
        for (int i = 0; i < canvases.Length; i++)
        {
            Canvas c = canvases[i];
            if (c == null || !c.isActiveAndEnabled) continue;
            if (c.renderMode == RenderMode.ScreenSpaceOverlay)
                return c;
            if (best == null)
                best = c;
        }
        return best;
    }

    void EnsureRuntimeUi()
    {
        if (root != null && optionsRoot != null && titleLabel != null)
            return;

        RectTransform self = transform as RectTransform;
        StretchFull(self);

        var backdrop = new GameObject("Backdrop", typeof(RectTransform), typeof(Image), typeof(Button));
        backdrop.transform.SetParent(transform, false);
        StretchFull(backdrop.transform as RectTransform);
        var backdropImage = backdrop.GetComponent<Image>();
        backdropImage.color = new Color(0f, 0f, 0f, 0.55f);
        backdrop.GetComponent<Button>().interactable = false;

        var panelGo = new GameObject("Panel", typeof(RectTransform), typeof(Image));
        panelGo.transform.SetParent(transform, false);
        root = panelGo.GetComponent<RectTransform>();
        root.anchorMin = new Vector2(0.5f, 0.5f);
        root.anchorMax = new Vector2(0.5f, 0.5f);
        root.pivot = new Vector2(0.5f, 0.5f);
        root.sizeDelta = new Vector2(920f, 420f);
        panelGo.GetComponent<Image>().color = new Color(0.12f, 0.14f, 0.18f, 0.96f);

        var titleGo = new GameObject("Title", typeof(RectTransform), typeof(TextMeshProUGUI));
        titleGo.transform.SetParent(root, false);
        var titleRt = titleGo.GetComponent<RectTransform>();
        titleRt.anchorMin = new Vector2(0f, 1f);
        titleRt.anchorMax = new Vector2(1f, 1f);
        titleRt.pivot = new Vector2(0.5f, 1f);
        titleRt.sizeDelta = new Vector2(-32f, 56f);
        titleRt.anchoredPosition = new Vector2(0f, -16f);
        titleLabel = titleGo.GetComponent<TextMeshProUGUI>();
        titleLabel.alignment = TextAlignmentOptions.Center;
        titleLabel.fontSize = 32;
        titleLabel.color = Color.white;
        titleLabel.text = "Advance Era";

        var optionsGo = new GameObject("Options", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        optionsGo.transform.SetParent(root, false);
        optionsRoot = optionsGo.GetComponent<RectTransform>();
        optionsRoot.anchorMin = new Vector2(0f, 0f);
        optionsRoot.anchorMax = new Vector2(1f, 1f);
        optionsRoot.offsetMin = new Vector2(24f, 24f);
        optionsRoot.offsetMax = new Vector2(-24f, -80f);
        var layout = optionsGo.GetComponent<HorizontalLayoutGroup>();
        layout.spacing = 16f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = true;
    }

    static void StretchFull(RectTransform rt)
    {
        if (rt == null) return;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    /// <summary>
    /// Shows large hero options. Confirming a hero sets pending and queues the age tech.
    /// </summary>
    public void Open(Player owner, TechSO ageTech, TechResearcher researcher, IReadOnlyList<HeroSO> heroes)
    {
        if (owner == null || ageTech == null || researcher == null || heroes == null || heroes.Count == 0)
            return;

        EnsureRuntimeUi();
        _owner = owner;
        _ageTech = ageTech;
        _researcher = researcher;

        int nextEra = owner.CurrentEra + 1;
        if (titleLabel != null)
            titleLabel.text = $"Advance to Age {nextEra}";

        ClearOptions();
        for (int i = 0; i < heroes.Count; i++)
        {
            HeroSO hero = heroes[i];
            if (hero == null) continue;
            CreateOptionButton(hero);
        }

        gameObject.SetActive(true);
        transform.SetAsLastSibling();
    }

    public void Close()
    {
        ClearOptions();
        _owner = null;
        _ageTech = null;
        _researcher = null;
        Hide();
    }

    void Hide()
    {
        gameObject.SetActive(false);
    }

    void ClearOptions()
    {
        for (int i = 0; i < _optionObjects.Count; i++)
        {
            if (_optionObjects[i] != null)
                Destroy(_optionObjects[i]);
        }
        _optionObjects.Clear();
    }

    void CreateOptionButton(HeroSO hero)
    {
        var go = new GameObject($"Hero_{hero.heroName}", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
        go.transform.SetParent(optionsRoot, false);
        go.GetComponent<Image>().color = new Color(0.22f, 0.26f, 0.32f, 1f);
        go.GetComponent<LayoutElement>().preferredWidth = 260f;
        go.GetComponent<LayoutElement>().preferredHeight = 280f;

        var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
        iconGo.transform.SetParent(go.transform, false);
        var iconRt = iconGo.GetComponent<RectTransform>();
        iconRt.anchorMin = new Vector2(0.5f, 1f);
        iconRt.anchorMax = new Vector2(0.5f, 1f);
        iconRt.pivot = new Vector2(0.5f, 1f);
        iconRt.sizeDelta = new Vector2(120f, 120f);
        iconRt.anchoredPosition = new Vector2(0f, -20f);
        var iconImage = iconGo.GetComponent<Image>();
        iconImage.color = Color.white;
        if (hero.icon != null)
            iconImage.sprite = hero.icon;
        else
            iconImage.color = new Color(0.45f, 0.5f, 0.55f, 1f);

        var nameGo = new GameObject("Name", typeof(RectTransform), typeof(TextMeshProUGUI));
        nameGo.transform.SetParent(go.transform, false);
        var nameRt = nameGo.GetComponent<RectTransform>();
        nameRt.anchorMin = new Vector2(0f, 0.35f);
        nameRt.anchorMax = new Vector2(1f, 0.55f);
        nameRt.offsetMin = new Vector2(12f, 0f);
        nameRt.offsetMax = new Vector2(-12f, 0f);
        var nameLabel = nameGo.GetComponent<TextMeshProUGUI>();
        nameLabel.alignment = TextAlignmentOptions.Center;
        nameLabel.fontSize = 24;
        nameLabel.color = Color.white;
        nameLabel.text = string.IsNullOrEmpty(hero.heroName) ? "Hero" : hero.heroName;

        var descGo = new GameObject("Description", typeof(RectTransform), typeof(TextMeshProUGUI));
        descGo.transform.SetParent(go.transform, false);
        var descRt = descGo.GetComponent<RectTransform>();
        descRt.anchorMin = new Vector2(0f, 0.05f);
        descRt.anchorMax = new Vector2(1f, 0.35f);
        descRt.offsetMin = new Vector2(12f, 8f);
        descRt.offsetMax = new Vector2(-12f, 0f);
        var descLabel = descGo.GetComponent<TextMeshProUGUI>();
        descLabel.alignment = TextAlignmentOptions.Top;
        descLabel.fontSize = 16;
        descLabel.color = new Color(0.85f, 0.88f, 0.9f, 1f);
        descLabel.text = hero.description ?? string.Empty;
        descLabel.enableWordWrapping = true;

        HeroSO captured = hero;
        go.GetComponent<Button>().onClick.AddListener(() => OnHeroChosen(captured));
        _optionObjects.Add(go);
    }

    void OnHeroChosen(HeroSO hero)
    {
        if (_owner == null || _ageTech == null || _researcher == null || hero == null)
            return;

        Player owner = _owner;
        TechSO tech = _ageTech;
        TechResearcher researcher = _researcher;

        owner.SetPendingAgeUpHero(hero);
        researcher.QueueResearch(tech);
        if (!owner.IsResearchPending(tech))
        {
            owner.ClearPendingAgeUpHero();
            return;
        }

        Close();
    }
}
