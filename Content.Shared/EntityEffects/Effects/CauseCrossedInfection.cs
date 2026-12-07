using Content.Shared.Body.Components;
using Content.Shared.Chemistry.EntitySystems;
using Content.Shared.Chemistry.Reagent;
using Content.Shared.Mobs.Components;
using Content.Shared.Zombies;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;
using Robust.Shared.Timing;

namespace Content.Shared.EntityEffects.Effects;

public sealed partial class CauseCrossedInfectionEntityEffectsSystem : EntityEffectSystem<MobStateComponent, CauseCrossedInfection>
{
    [Dependency] private SharedSolutionContainerSystem _solution = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private IRobustRandom _random = default!;

    protected override void Effect(Entity<MobStateComponent> entity, ref EntityEffectEvent<CauseCrossedInfection> args)
    {
        if (HasComp<CrossedComponent>(entity) ||
            HasComp<PendingCrossedComponent>(entity) ||
            HasComp<CrossedImmuneComponent>(entity))
            return;

        if (!TryComp<BloodstreamComponent>(entity, out var bloodstream) ||
            !_solution.ResolveSolution(entity.Owner, bloodstream.BloodSolutionName, ref bloodstream.BloodSolution, out var bloodSol))
            return;

        if (bloodSol.GetReagentQuantity(new ReagentId("CrossedBlood", null)) < args.Effect.RequiredAmount)
            return;

        var pending = EnsureComp<PendingCrossedComponent>(entity);
        var delay = _random.NextFloat(args.Effect.MinTurnSeconds, args.Effect.MaxTurnSeconds);
        pending.TurnTime = _timing.CurTime + TimeSpan.FromSeconds(delay);
        pending.NextWarning = _timing.CurTime + TimeSpan.FromSeconds(45);
    }
}

public sealed partial class CauseCrossedInfection : EntityEffectBase<CauseCrossedInfection>
{
    [DataField]
    public float RequiredAmount = 2f;

    [DataField]
    public float MinTurnSeconds = 180f;

    [DataField]
    public float MaxTurnSeconds = 300f;

    public override string EntityEffectGuidebookText(IPrototypeManager prototype, IEntitySystemManager entSys)
        => Loc.GetString("entity-effect-guidebook-cause-crossed-infection", ("chance", Probability));
}
