using Content.Server.Actions;
using Content.Server.Chat.Managers;
using Content.Server.DoAfter;
using Content.Server.Inventory;
using Content.Server.Mind;
using Content.Server.Popups;
using Content.Shared.Body.Components;
using Content.Shared.Body.Systems;
using Content.Shared.Chemistry.Components;
using Content.Shared.Chemistry.Reagent;
using Content.Shared.Damage.Systems;
using Content.Shared.DoAfter;
using Content.Shared.IdentityManagement;
using Content.Shared.Interaction.Components;
using Content.Shared.Mobs.Components;
using Content.Shared.Mobs.Systems;
using Content.Shared.NPC.Prototypes;
using Content.Shared.NPC.Systems;
using Content.Shared.Nutrition.Components;
using Content.Shared.Popups;
using Content.Shared.Speech;
using Content.Shared.Zombies;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;
using Robust.Shared.Timing;

namespace Content.Server.Crossed;

public sealed partial class CrossedSystem : EntitySystem
{
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private ActionsSystem _actions = default!;
    [Dependency] private SharedBloodstreamSystem _bloodstream = default!;
    [Dependency] private DamageableSystem _damageable = default!;
    [Dependency] private ServerInventorySystem _inventory = default!;
    [Dependency] private NpcFactionSystem _faction = default!;
    [Dependency] private PopupSystem _popup = default!;
    [Dependency] private MindSystem _mind = default!;
    [Dependency] private ISharedPlayerManager _player = default!;
    [Dependency] private IChatManager _chatMan = default!;
    [Dependency] private SharedAudioSystem _audio = default!;
    [Dependency] private MobStateSystem _mobState = default!;
    [Dependency] private IdentitySystem _identity = default!;
    [Dependency] private IRobustRandom _random = default!;
    [Dependency] private DoAfterSystem _doAfter = default!;

    private static readonly ProtoId<NpcFactionPrototype> CrossedFaction = "Zombie";
    private static readonly ProtoId<ReagentPrototype> CrossedBloodReagent = "CrossedBlood";
    private static readonly ProtoId<ReagentPrototype> EpinephrineReagent = "Epinephrine";

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<InitialCrossedComponent, ComponentStartup>(OnInitialStartup);
        SubscribeLocalEvent<InitialCrossedComponent, CrossedTurnSelfActionEvent>(OnTurnSelf);
        SubscribeLocalEvent<CrossedComponent, CrossedAdrenalineActionEvent>(OnAdrenaline);
        SubscribeLocalEvent<CrossedComponent, CrossedInfectTargetActionEvent>(OnInfectTarget);
        SubscribeLocalEvent<CrossedComponent, CrossedInfectDoAfterEvent>(OnInfectDoAfter);
        SubscribeLocalEvent<CrossedComponent, AccentGetEvent>(OnAccent);
    }

    private void OnInitialStartup(EntityUid uid, InitialCrossedComponent comp, ComponentStartup args)
    {
        _actions.AddAction(uid, ref comp.TurnAction, comp.TurnActionPrototype);
    }

    private void OnTurnSelf(EntityUid uid, InitialCrossedComponent comp, ref CrossedTurnSelfActionEvent args)
    {
        if (args.Handled)
            return;

        args.Handled = true;
        TurnIntoCrossed(uid);

        if (comp.TurnAction != null)
            _actions.RemoveAction(uid, comp.TurnAction.Value);
    }

    private void OnAdrenaline(EntityUid uid, CrossedComponent comp, ref CrossedAdrenalineActionEvent args)
    {
        if (args.Handled)
            return;

        args.Handled = true;

        _bloodstream.TryAddToBloodstream(uid, new Solution(EpinephrineReagent, 5));
        _damageable.TryChangeDamage(uid, comp.AdrenalineSelfDamage, ignoreResistances: true);

        _popup.PopupEntity(Loc.GetString("crossed-adrenaline-popup"), uid, uid, PopupType.MediumCaution);
    }

    private void OnInfectTarget(EntityUid uid, CrossedComponent comp, ref CrossedInfectTargetActionEvent args)
    {
        if (args.Handled || args.Target == uid)
            return;

        if (HasComp<CrossedComponent>(args.Target) || HasComp<CrossedImmuneComponent>(args.Target))
        {
            _popup.PopupEntity(Loc.GetString("crossed-infect-already"), uid, uid);
            return;
        }

        if (!HasComp<BloodstreamComponent>(args.Target))
            return;

        args.Handled = true;

        _popup.PopupEntity(Loc.GetString("crossed-infect-start", ("user", uid), ("target", args.Target)), args.Target, PopupType.LargeCaution);

        var doAfterArgs = new DoAfterArgs(EntityManager, uid, comp.InfectDelay, new CrossedInfectDoAfterEvent(), uid, target: args.Target)
        {
            BreakOnMove = true,
            BreakOnDamage = true,
            NeedHand = false,
            DistanceThreshold = 1.5f
        };

        _doAfter.TryStartDoAfter(doAfterArgs);
    }

    private void OnInfectDoAfter(EntityUid uid, CrossedComponent comp, ref CrossedInfectDoAfterEvent args)
    {
        if (args.Cancelled || args.Handled || args.Args.Target is not { } target)
            return;

        args.Handled = true;

        if (_bloodstream.TryAddToBloodstream(target, new Solution(CrossedBloodReagent, comp.InfectAmount)))
        {
            _popup.PopupEntity(Loc.GetString("crossed-infect-success", ("user", uid), ("target", target)), target, PopupType.LargeCaution);
        }
    }

    private void OnAccent(EntityUid uid, CrossedComponent comp, AccentGetEvent args)
    {
        var index = _random.Next(1, 11);
        args.Message = Loc.GetString($"accent-words-crossed-{index}");
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);
        var curTime = _timing.CurTime;

        var query = EntityQueryEnumerator<PendingCrossedComponent, MobStateComponent>();
        while (query.MoveNext(out var uid, out var pending, out var mobState))
        {
            if (_mobState.IsDead(uid, mobState))
                continue;

            if (curTime >= pending.NextWarning)
            {
                pending.NextWarning = curTime + TimeSpan.FromSeconds(30);
                _popup.PopupEntity(Loc.GetString("crossed-infection-warning"), uid, uid, PopupType.SmallCaution);
            }

            if (curTime >= pending.TurnTime)
            {
                TurnIntoCrossed(uid);
            }
        }
    }

    public void TurnIntoCrossed(EntityUid target)
    {
        if (HasComp<CrossedComponent>(target) || HasComp<CrossedImmuneComponent>(target))
            return;

        var comp = AddComp<CrossedComponent>(target);
        RemCompDeferred<PendingCrossedComponent>(target);
        RemComp<HungerComponent>(target);
        RemComp<ThirstComponent>(target);

        _bloodstream.ChangeBloodReagents(target, new Solution(CrossedBloodReagent, 1));

        if (_inventory.TryGetSlotEntity(target, "eyes", out var existingEyes))
        {
            RemComp<UnremoveableComponent>(existingEyes.Value);
            _inventory.TryUnequip(target, "eyes", true, true);
        }

        var rashEnt = Spawn(comp.RashClothingPrototype, Transform(target).Coordinates);
        _inventory.TryEquip(target, rashEnt, "eyes", true, true);

        _actions.AddAction(target, ref comp.AdrenalineAction, comp.AdrenalineActionPrototype);
        _actions.AddAction(target, ref comp.InfectAction, comp.InfectActionPrototype);

        _faction.ClearFactions(target, dirty: false);
        _faction.AddFaction(target, CrossedFaction);

        _identity.QueueIdentityUpdate(target);
        _popup.PopupEntity(Loc.GetString("crossed-transform-popup", ("target", target)), target, PopupType.LargeCaution);

        if (_mind.TryGetMind(target, out _, out var mind) && mind != null && _player.TryGetSessionById(mind.UserId, out var session))
        {
            _chatMan.DispatchServerMessage(session, Loc.GetString("crossed-greeting"));
            _audio.PlayGlobal(comp.GreetSound, session);
        }
    }
}
