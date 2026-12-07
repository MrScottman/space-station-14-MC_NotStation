using Content.Shared.StatusIcon.Components;
using Content.Shared.Zombies;
using Robust.Shared.Prototypes;

namespace Content.Client.Crossed;

public sealed partial class CrossedSystem : EntitySystem
{
    [Dependency] private IPrototypeManager _prototype = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<CrossedComponent, GetStatusIconsEvent>(OnGetCrossedIcon);
        SubscribeLocalEvent<InitialCrossedComponent, GetStatusIconsEvent>(OnGetInitialIcon);
    }

    private void OnGetCrossedIcon(Entity<CrossedComponent> ent, ref GetStatusIconsEvent args)
    {
        args.StatusIcons.Add(_prototype.Index(ent.Comp.StatusIcon));
    }

    private void OnGetInitialIcon(Entity<InitialCrossedComponent> ent, ref GetStatusIconsEvent args)
    {
        if (HasComp<CrossedComponent>(ent))
            return;

        args.StatusIcons.Add(_prototype.Index(ent.Comp.StatusIcon));
    }
}
