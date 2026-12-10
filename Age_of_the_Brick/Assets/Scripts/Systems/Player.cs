using System;
using System.Collections.Generic;
using UnityEngine;
public class Player
{
    /// <summary>First playable era index (1-based era numbering).</summary>
    public const int StartingEra = 1;

    public int playerId;
    public string playerName;

    public Material playerMaterial; // 👈 reemplaza al Color

    private CivilizationSO civilization;
    private bool loggedMissingCivilization;
    private HeroSO pendingAgeUpHero;
    private readonly List<HeroSO> chosenHeroes = new List<HeroSO>();

    /// <summary>
    /// Roster composition root for this player. Null keeps pre-civilization permissive unlock behavior.
    /// </summary>
    public CivilizationSO Civilization => civilization;

    /// <summary>Hero selected for an in-progress age-up research, if any.</summary>
    public HeroSO PendingAgeUpHero => pendingAgeUpHero;

    /// <summary>Heroes applied after completed age-ups (append-only).</summary>
    public IReadOnlyList<HeroSO> ChosenHeroes => chosenHeroes;

    private int currentEra = StartingEra;
    public int CurrentEra => currentEra;

    // ✅ Registro de objetos poseídos
    public UnitRegistry Registry { get; private set; } = new UnitRegistry();

    /// <summary>
    /// Per-player vision/exploration grid. Null until VisionSystem initializes.
    /// </summary>
    public VisionGrid Vision { get; private set; }

    /// <summary>
    /// Called by VisionSystem when grids are created or rebuilt.
    /// </summary>
    public void AssignVisionGrid(VisionGrid grid)
    {
        Vision = grid;
    }

    private Dictionary<ResourceType, int> resources = new Dictionary<ResourceType, int>
    {
        { ResourceType.TreeBricks, 0 },
        { ResourceType.BrickFood, 0 },
        { ResourceType.BricklonBlocks, 0 },
        { ResourceType.RoyalCoins, 0 },
        { ResourceType.BrikionFragments, 0 }
    };

    // Evento que notifica la nueva era (solo para las unidades/estructuras de este jugador)
    public event Action<int> OnEraChanged;

    /// <summary>
    /// Event that notifies the update of a resource (Type, NewAmount)
    /// </summary>
    public event Action<ResourceType, int> OnResourceChanged;

    private int populationUsed;
    private int populationCapacity;
    private int populationHardCap;
    private int populationReserved;

    /// <summary>Current population used. Public read surface for UI/commands.</summary>
    public int PopulationUsed => populationUsed;

    /// <summary>
    /// Housing capacity from buildings (and seeds). Owner state — consumers should prefer <see cref="EffectiveMax"/>.
    /// </summary>
    public int PopulationCapacity => populationCapacity;

    /// <summary>
    /// Match hard cap. Owner state — consumers should prefer <see cref="EffectiveMax"/>.
    /// </summary>
    public int PopulationHardCap => populationHardCap;

    /// <summary>Population reserved by units in training queues.</summary>
    public int PopulationReserved => populationReserved;

    /// <summary>Public max: min(capacity, hardCap).</summary>
    public int EffectiveMax => Math.Min(populationCapacity, populationHardCap);

    /// <summary>Used + Reserved (HUD helper for effective occupation).</summary>
    public int PopulationDisplayUsed => populationUsed + populationReserved;

    /// <summary>EffectiveMax - Used - Reserved; may be negative if overpopulated.</summary>
    public int FreePopulation => EffectiveMax - populationUsed - populationReserved;

    /// <summary>Fired when Used and/or EffectiveMax change. Args: used, effectiveMax.</summary>
    public event Action<int, int> OnPopulationChanged;

    /// <summary>Fired when Reserved changes. Args: reserved.</summary>
    public event Action<int> OnPopulationReservedChanged;

    public Player(
        int id,
        string name,
        int startingEra = StartingEra,
        Material mat = null,
        int startingPopulationCapacity = 0,
        int populationHardCap = 200,
        CivilizationSO civilization = null)
    {
        playerId = id;
        playerName = name;
        playerMaterial = mat; // 👈 guarda el material
        currentEra = startingEra < StartingEra ? StartingEra : startingEra;
        this.civilization = civilization;

        this.populationUsed = 0;
        this.populationCapacity = Math.Max(0, startingPopulationCapacity);
        this.populationHardCap = Math.Max(0, populationHardCap);
        this.populationReserved = 0;
    }

    /// <summary>
    /// Assigns or replaces this player's civilization roster.
    /// </summary>
    public void SetCivilization(CivilizationSO civilization)
    {
        this.civilization = civilization;
        loggedMissingCivilization = false;
    }

    // --- Gestión de unidades ---
    public void RegisterUnit(Unit unit)
    {
        if (unit == null || Registry.allUnits.Contains(unit)) return;

        Registry.RegisterUnit(unit);

        if (unit.stats != null && unit.stats.unitSpace > 0)
            AddPopulationUsed(unit.stats.unitSpace);
    }

    public void UnregisterUnit(Unit unit)
    {
        if (unit == null || !Registry.allUnits.Contains(unit)) return;

        if (unit.stats != null && unit.stats.unitSpace > 0)
            RemovePopulationUsed(unit.stats.unitSpace);

        Registry.UnregisterUnit(unit);
    }
    public void RegisterBuilding(Building b) => Registry.RegisterBuilding(b);
    public void UnregisterBuilding(Building b) => Registry.UnregisterBuilding(b);

    public void Update(float deltaTime)
    {
    }

    // --- Eras ---
    public void AdvanceEra()
    {
        currentEra++;
        OnEraChanged?.Invoke(currentEra);
        Debug.Log($"Player {playerId} ({playerName}) advanced to era {currentEra}");
    }

    public void SetEra(int era)
    {
        currentEra = era < StartingEra ? StartingEra : era;
        OnEraChanged?.Invoke(currentEra);
    }

    /// <summary>
    /// Adds resources to the player's global storage.
    /// </summary>
    public void AddResource(ResourceType resourceType, int amount)
    {
        if (resources.ContainsKey(resourceType))
        {
            resources[resourceType] += amount;
            OnResourceChanged?.Invoke(resourceType, resources[resourceType]);
            Debug.Log($"Jugador {playerName} recibió {amount} de {resourceType}. Total: {resources[resourceType]}");
        }
    }

    public int GetResourceAmount(ResourceType resourceType)
    {
        return resources.TryGetValue(resourceType, out int amount) ? amount : 0;
    }

    public bool HasResourcesForUnit(UnitStats stats)
    {
        if (stats == null) return false;
        if (stats.creationCosts.Count == 0 || stats.creationCosts.Count > resources.Count) return false;
        foreach (ResourceType resource in stats.creationCosts.Keys) {
            if (stats.creationCosts[resource] > resources[resource]) return false;
        }

        return true;
    }

    public bool HasPopulationFor(UnitStats stats)
    {
        if (stats == null) return false;
        if (stats.unitSpace <= 0) return true;
        return FreePopulation >= stats.unitSpace;
    }

    public bool HasResourcesForBuilding(BuildingStats stats)
    {
        if (stats.constructionCosts.Count == 0 || stats.constructionCosts.Count > resources.Count) return false;
        foreach (ResourceType resource in stats.constructionCosts.Keys) {
            if (stats.constructionCosts[resource] > resources[resource]) return false;
        }

        return true;
    }

    public void UseResources(Dictionary<ResourceType, int> resourcesForUse)
    {
        foreach (ResourceType resource in resourcesForUse.Keys) {
            resources[resource] -= resourcesForUse[resource];
            OnResourceChanged?.Invoke(resource, resources[resource]);
        }
    }

    public void RefundResources(Dictionary<ResourceType, int> resourcesForUse)
    {
        foreach (ResourceType resource in resourcesForUse.Keys) {
            resources[resource] += resourcesForUse[resource];
            OnResourceChanged?.Invoke(resource, resources[resource]);
        }
    }

    private readonly HashSet<TechSO> researchedTechs = new();
    private readonly HashSet<TechSO> pendingTechs = new();

    public event Action<TechSO> OnTechResearched;

    public IReadOnlyCollection<TechSO> ResearchedTechs => researchedTechs;

    public bool HasResearched(TechSO tech) => tech != null && researchedTechs.Contains(tech);
    public bool IsResearchPending(TechSO tech) => tech != null && pendingTechs.Contains(tech);

    /// <summary>
    /// Returns whether a unit type belongs to this player's civilization roster.
    /// When no civilization is assigned, returns true (legacy permissive path).
    /// </summary>
    public bool IsUnitInCivilization(UnitStats stats)
    {
        if (stats == null) return false;
        if (civilization == null)
        {
            WarnMissingCivilizationOnce();
            return true;
        }

        return civilization.ContainsUnit(stats);
    }

    /// <summary>
    /// Returns whether a building type belongs to this player's civilization roster.
    /// When no civilization is assigned, returns true (legacy permissive path).
    /// </summary>
    public bool IsBuildingInCivilization(BuildingStats stats)
    {
        if (stats == null) return false;
        if (civilization == null)
        {
            WarnMissingCivilizationOnce();
            return true;
        }

        return civilization.ContainsBuilding(stats);
    }

    /// <summary>
    /// Returns whether a tech belongs to this player's civilization roster.
    /// When no civilization is assigned, returns true (legacy permissive path).
    /// </summary>
    public bool IsTechInCivilization(TechSO tech)
    {
        if (tech == null) return false;
        if (civilization == null)
        {
            WarnMissingCivilizationOnce();
            return true;
        }

        return civilization.ContainsTech(tech);
    }

    /// <summary>
    /// Returns whether a unit type may be trained for this player (roster ∩ unlock gates).
    /// </summary>
    public bool IsUnitUnlocked(UnitStats stats)
    {
        if (stats == null) return false;
        if (!IsUnitInCivilization(stats)) return false;
        return IsContentUnlocked(stats.unlockMode, stats.requiredEra, stats.requiredTech);
    }

    /// <summary>
    /// Returns whether a building type may be placed for this player (roster ∩ unlock gates).
    /// </summary>
    public bool IsBuildingUnlocked(BuildingStats stats)
    {
        if (stats == null) return false;
        if (!IsBuildingInCivilization(stats)) return false;
        return IsContentUnlocked(stats.unlockMode, stats.requiredEra, stats.requiredTech);
    }

    private void WarnMissingCivilizationOnce()
    {
        if (loggedMissingCivilization) return;
        loggedMissingCivilization = true;
        Debug.LogWarning(
            $"Player {playerId} ({playerName}) has no Civilization assigned; using permissive unlock fallback.");
    }

    private bool IsContentUnlocked(ContentUnlockMode mode, int requiredEra, TechSO requiredTech)
    {
        switch (mode)
        {
            case ContentUnlockMode.None:
                return true;
            case ContentUnlockMode.Era:
                return CurrentEra >= requiredEra;
            case ContentUnlockMode.Tech:
                return requiredTech != null && HasResearched(requiredTech);
            default:
                return false;
        }
    }

    public bool HasResourcesForTech(TechSO tech)
    {
        if (tech == null) return false;
        if (tech.researchCosts == null || tech.researchCosts.Count == 0) return true;
        if (tech.researchCosts.Count > resources.Count) return false;
        foreach (ResourceType resource in tech.researchCosts.Keys)
        {
            if (!resources.ContainsKey(resource) || tech.researchCosts[resource] > resources[resource])
                return false;
        }

        return true;
    }

    /// <summary>
    /// Returns true when every non-null entry in <paramref name="tech"/>.requiredTechs
    /// is researched. Empty list is met. Cycles are treated as unmet.
    /// </summary>
    public bool HasTechPrerequisitesMet(TechSO tech)
    {
        if (tech == null) return false;
        if (tech.requiredTechs == null || tech.requiredTechs.Count == 0) return true;

        if (HasRequiredTechCycle(tech))
        {
            Debug.LogWarning(
                $"Tech '{tech.techName}' has a cycle in requiredTechs; treating prerequisites as unmet.");
            return false;
        }

        foreach (TechSO prereq in tech.requiredTechs)
        {
            if (prereq == null) continue;
            if (!HasResearched(prereq)) return false;
        }

        return true;
    }

    private static bool HasRequiredTechCycle(TechSO root)
    {
        var visiting = new HashSet<TechSO>();
        var visited = new HashSet<TechSO>();

        bool Dfs(TechSO node)
        {
            if (node == null) return false;
            if (visited.Contains(node)) return false;
            if (!visiting.Add(node)) return true;

            if (node.requiredTechs != null)
            {
                foreach (TechSO next in node.requiredTechs)
                {
                    if (next == null) continue;
                    if (Dfs(next)) return true;
                }
            }

            visiting.Remove(node);
            visited.Add(node);
            return false;
        }

        return Dfs(root);
    }

    public bool TryBeginResearch(TechSO tech)
    {
        if (tech == null) return false;
        if (!IsTechInCivilization(tech)) return false;
        if (HasResearched(tech) || IsResearchPending(tech)) return false;
        if (tech.advancesEra)
        {
            if (CurrentEra != tech.requiredEra) return false;
        }
        else if (CurrentEra < tech.requiredEra)
        {
            return false;
        }
        if (!HasTechPrerequisitesMet(tech)) return false;
        if (!HasResourcesForTech(tech)) return false;

        SpendTechCosts(tech);
        pendingTechs.Add(tech);
        return true;
    }

    public void ClearResearchPending(TechSO tech)
    {
        if (tech == null) return;
        pendingTechs.Remove(tech);
        if (tech.advancesEra)
            ClearPendingAgeUpHero();
    }

    /// <summary>Stores the hero that will be applied when the current age-up research completes.</summary>
    public void SetPendingAgeUpHero(HeroSO hero)
    {
        pendingAgeUpHero = hero;
    }

    /// <summary>Clears a pending age-up hero without recording a choice.</summary>
    public void ClearPendingAgeUpHero()
    {
        pendingAgeUpHero = null;
    }

    /// <summary>
    /// Records the pending age-up hero, optionally spawns its unit near <paramref name="sourceBuilding"/>, then clears pending.
    /// </summary>
    public void ApplyPendingAgeUpHero(Building sourceBuilding)
    {
        if (pendingAgeUpHero == null)
            return;

        HeroSO hero = pendingAgeUpHero;
        pendingAgeUpHero = null;
        chosenHeroes.Add(hero);

        TrySpawnAgeUpHero(hero, sourceBuilding);
    }

    void TrySpawnAgeUpHero(HeroSO hero, Building sourceBuilding)
    {
        if (hero == null || hero.unitStats == null)
            return;

        int heroTier = hero.unitStats.GetEffectiveEvolutionTier(this);
        GameObject prefab = hero.unitStats.prefabsPerEra != null
            ? hero.unitStats.prefabsPerEra.GetForEra(heroTier)
            : null;
        if (prefab == null)
        {
            Debug.Log(
                $"[Player] Age-up hero '{hero.heroName}' has no prefab for evolution tier {heroTier}; choice stored only.");
            return;
        }

        Vector3 spawnPos = ResolveHeroSpawnPosition(sourceBuilding);
        GameObject instance = UnityEngine.Object.Instantiate(prefab, spawnPos, Quaternion.identity);
        if (instance.TryGetComponent(out Unit unit))
        {
            unit.Initialize(this);
            return;
        }

        Debug.LogWarning(
            $"[Player] Age-up hero prefab for '{hero.heroName}' has no Unit component; destroying spawn.");
        UnityEngine.Object.Destroy(instance);
    }

    Vector3 ResolveHeroSpawnPosition(Building sourceBuilding)
    {
        if (sourceBuilding != null)
        {
            var producer = sourceBuilding.GetComponent<UnitProducerComponent>();
            if (producer != null)
                return producer.GetSpawnPosition();
            return sourceBuilding.transform.position + sourceBuilding.transform.forward * 2f;
        }

        if (Registry != null && Registry.allBuildings != null && Registry.allBuildings.Count > 0)
        {
            Building first = Registry.allBuildings[0];
            if (first != null)
            {
                var producer = first.GetComponent<UnitProducerComponent>();
                if (producer != null)
                    return producer.GetSpawnPosition();
                return first.transform.position + first.transform.forward * 2f;
            }
        }

        return Vector3.zero;
    }

    /// <summary>
    /// Completes research. When <paramref name="sourceBuilding"/> is set, age-up hero spawn uses that building.
    /// </summary>
    public void CompleteResearch(TechSO tech, Building sourceBuilding = null)
    {
        if (tech == null) return;
        pendingTechs.Remove(tech);
        if (!researchedTechs.Add(tech)) return;

        if (tech.advancesEra && CurrentEra == tech.requiredEra)
        {
            AdvanceEra();
            ApplyPendingAgeUpHero(sourceBuilding);
        }

        OnTechResearched?.Invoke(tech);
    }

    private void SpendTechCosts(TechSO tech)
    {
        if (tech.researchCosts == null || tech.researchCosts.Count == 0) return;
        UseResources(tech.researchCosts);
    }

    public void RefundTechCosts(TechSO tech)
    {
        if (tech?.researchCosts == null || tech.researchCosts.Count == 0) return;
        RefundResources(tech.researchCosts);
    }

    private static int NonNegativeDelta(int amount) => amount < 0 ? 0 : amount;

    private void NotifyPopulationChangedIfNeeded(int previousUsed, int previousEffectiveMax)
    {
        if (populationUsed == previousUsed && EffectiveMax == previousEffectiveMax)
            return;
        OnPopulationChanged?.Invoke(populationUsed, EffectiveMax);
    }

    public void AddPopulationUsed(int amount)
    {
        int previousUsed = populationUsed;
        int previousEffective = EffectiveMax;
        populationUsed = Math.Max(0, populationUsed + NonNegativeDelta(amount));
        NotifyPopulationChangedIfNeeded(previousUsed, previousEffective);
    }

    public void RemovePopulationUsed(int amount)
    {
        int previousUsed = populationUsed;
        int previousEffective = EffectiveMax;
        populationUsed = Math.Max(0, populationUsed - NonNegativeDelta(amount));
        NotifyPopulationChangedIfNeeded(previousUsed, previousEffective);
    }

    public void SetPopulationUsed(int value)
    {
        int previousUsed = populationUsed;
        int previousEffective = EffectiveMax;
        populationUsed = Math.Max(0, value);
        Debug.Log(populationUsed.ToString() + "/" + populationCapacity.ToString());
        NotifyPopulationChangedIfNeeded(previousUsed, previousEffective);
    }

    public void AddPopulationCapacity(int amount)
    {
        int previousUsed = populationUsed;
        int previousEffective = EffectiveMax;
        populationCapacity = Math.Max(0, populationCapacity + NonNegativeDelta(amount));
        Debug.Log(populationUsed.ToString() + "/" + populationCapacity.ToString());
        NotifyPopulationChangedIfNeeded(previousUsed, previousEffective);
    }

    public void RemovePopulationCapacity(int amount)
    {
        int previousUsed = populationUsed;
        int previousEffective = EffectiveMax;
        populationCapacity = Math.Max(0, populationCapacity - NonNegativeDelta(amount));
        NotifyPopulationChangedIfNeeded(previousUsed, previousEffective);
    }

    public void SetPopulationCapacity(int value)
    {
        int previousUsed = populationUsed;
        int previousEffective = EffectiveMax;
        populationCapacity = Math.Max(0, value);
        NotifyPopulationChangedIfNeeded(previousUsed, previousEffective);
    }

    public void SetPopulationHardCap(int value)
    {
        int previousUsed = populationUsed;
        int previousEffective = EffectiveMax;
        populationHardCap = Math.Max(0, value);
        NotifyPopulationChangedIfNeeded(previousUsed, previousEffective);
    }

    private void NotifyPopulationReservedChangedIfNeeded(int previousReserved)
    {
        if (populationReserved == previousReserved)
            return;
        OnPopulationReservedChanged?.Invoke(populationReserved);
    }

    public void AddPopulationReserved(int amount)
    {
        int previousReserved = populationReserved;
        populationReserved = Math.Max(0, populationReserved + NonNegativeDelta(amount));
        NotifyPopulationReservedChangedIfNeeded(previousReserved);
    }

    public void RemovePopulationReserved(int amount)
    {
        int previousReserved = populationReserved;
        populationReserved = Math.Max(0, populationReserved - NonNegativeDelta(amount));
        NotifyPopulationReservedChangedIfNeeded(previousReserved);
    }

    public void SetPopulationReserved(int value)
    {
        int previousReserved = populationReserved;
        populationReserved = Math.Max(0, value);
        NotifyPopulationReservedChangedIfNeeded(previousReserved);
    }
}
