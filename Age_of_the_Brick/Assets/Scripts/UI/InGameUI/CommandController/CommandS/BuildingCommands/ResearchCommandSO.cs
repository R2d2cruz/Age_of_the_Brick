using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "NewResearchCommand", menuName = "AgeOfTheBrick/Commands/Research Command")]
public class ResearchCommandSO : CommandSO
{
    [Header("Tech Data Reference")]
    public TechSO techToResearch;

    public override bool ShouldDisplayAction(Selectable context)
    {
        if (context == null || techToResearch == null) return false;
        if (context.state != SelectableState.Alive) return false;
        if (context is Building building && !building.IsFullyBuilt) return false;
        if (!context.TryGetComponent(out TechResearcher _)) return false;

        Player owner = PlayerManager.Instance?.GetPlayer(context.ownerPlayerId);
        if (owner == null) return false;
        if (!owner.IsTechInCivilization(techToResearch)) return false;
        if (owner.HasResearched(techToResearch)) return false;
        if (!owner.HasTechPrerequisitesMet(techToResearch)) return false;
        // Age techs only show in the exact required era; other techs show from that era onward
        // (so evolution upgrades appear only after the matching age-up, and after prior techs via requiredTechs).
        if (techToResearch.advancesEra)
        {
            if (owner.CurrentEra != techToResearch.requiredEra)
                return false;
        }
        else if (owner.CurrentEra < techToResearch.requiredEra)
        {
            return false;
        }
        return true;
    }

    public override CommandAction CreateRuntimeAction(Selectable context)
    {
        Player owner = PlayerManager.Instance?.GetPlayer(context.ownerPlayerId);
        string name = techToResearch != null ? techToResearch.techName : "Tech";
        Sprite icon = techToResearch != null ? techToResearch.icon : null;

        return new CommandAction
        {
            id = $"research_{name.ToLower()}",
            displayName = $"Research {name}",
            description = techToResearch != null ? techToResearch.description : string.Empty,
            icon = icon,
            buttonType = EActionButtonType.Standard,
            gridIndex = defaultGridIndex,
            hotkey = defaultHotkey,
            isInteractable = () =>
            {
                if (context == null || context.state != SelectableState.Alive) return false;
                if (owner == null || techToResearch == null) return false;
                if (owner.HasResearched(techToResearch) || owner.IsResearchPending(techToResearch))
                    return false;
                if (owner.CurrentEra < techToResearch.requiredEra) return false;
                return owner.HasResourcesForTech(techToResearch);
            },
            actionCallback = () =>
            {
                if (context == null || !context.TryGetComponent(out TechResearcher researcher))
                    return;
                TryBeginAgeUpOrQueue(owner, context, researcher);
            }
        };
    }

    void TryBeginAgeUpOrQueue(Player owner, Selectable context, TechResearcher researcher)
    {
        if (owner == null || techToResearch == null || researcher == null)
            return;

        if (!techToResearch.advancesEra)
        {
            researcher.QueueResearch(techToResearch);
            return;
        }

        IReadOnlyList<HeroSO> pool = GetAgeUpHeroPool(owner);
        if (pool == null || pool.Count == 0)
        {
            researcher.QueueResearch(techToResearch);
            return;
        }

        bool isLocalHuman = PlayerManager.Instance != null &&
                            owner.playerId == PlayerManager.Instance.GetLocalPlayerId();

        if (!isLocalHuman)
        {
            owner.SetPendingAgeUpHero(pool[0]);
            researcher.QueueResearch(techToResearch);
            return;
        }

        HeroAgeUpPanel panel = HeroAgeUpPanel.EnsureExists();
        if (panel == null)
        {
            owner.SetPendingAgeUpHero(pool[0]);
            researcher.QueueResearch(techToResearch);
            return;
        }

        panel.Open(owner, techToResearch, researcher, pool);
    }

    static IReadOnlyList<HeroSO> GetAgeUpHeroPool(Player owner)
    {
        if (owner?.Civilization == null)
            return System.Array.Empty<HeroSO>();

        IReadOnlyList<HeroSO> pool = owner.Civilization.GetHeroPoolForEraTransition(owner.CurrentEra + 1);
        if (pool == null || pool.Count == 0)
            return System.Array.Empty<HeroSO>();

        var filtered = new List<HeroSO>();
        for (int i = 0; i < pool.Count; i++)
        {
            if (pool[i] != null)
                filtered.Add(pool[i]);
        }
        return filtered;
    }
}
