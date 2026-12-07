using Content.Shared.Actions;
using Content.Shared.Damage;
using Content.Shared.DoAfter;
using Content.Shared.StatusIcon;
using Robust.Shared.Audio;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.Serialization.TypeSerializers.Implementations.Custom;

namespace Content.Shared.Zombies;

[RegisterComponent, NetworkedComponent]
public sealed partial class CrossedComponent : Component
{
    [DataField("statusIcon")]
    public ProtoId<FactionIconPrototype> StatusIcon { get; set; } = "CrossedFaction";

    [DataField("greetSound")]
    public SoundSpecifier GreetSound = new SoundPathSpecifier("/Audio/_MC-NotStation/Antag/crossedsound.ogg");

    [DataField("rashClothingPrototype")]
    public EntProtoId RashClothingPrototype = "MadnessClothingEyesCrossedRash";

    [DataField("adrenalineActionPrototype")]
    public EntProtoId AdrenalineActionPrototype = "ActionCrossedAdrenaline";

    [DataField]
    public EntityUid? AdrenalineAction;

    [DataField("infectActionPrototype")]
    public EntProtoId InfectActionPrototype = "ActionCrossedInfectTarget";

    [DataField]
    public EntityUid? InfectAction;

    [DataField("infectDelay")]
    public float InfectDelay = 5f;

    [DataField("infectAmount")]
    public float InfectAmount = 2f;

    [DataField("adrenalineSelfDamage")]
    public DamageSpecifier AdrenalineSelfDamage = new()
    {
        DamageDict = new()
        {
            { "Cellular", 5 }
        }
    };
}

[RegisterComponent]
public sealed partial class PendingCrossedComponent : Component
{
    [DataField(customTypeSerializer: typeof(TimeOffsetSerializer))]
    public TimeSpan TurnTime;

    [DataField(customTypeSerializer: typeof(TimeOffsetSerializer))]
    public TimeSpan NextWarning;
}

[RegisterComponent, NetworkedComponent]
public sealed partial class InitialCrossedComponent : Component
{
    [DataField("statusIcon")]
    public ProtoId<FactionIconPrototype> StatusIcon { get; set; } = "CrossedFaction";

    [DataField("turnActionPrototype")]
    public EntProtoId TurnActionPrototype = "ActionCrossedTurnSelf";

    [DataField]
    public EntityUid? TurnAction;
}

[RegisterComponent]
public sealed partial class CrossedImmuneComponent : Component;

public sealed partial class CrossedTurnSelfActionEvent : InstantActionEvent;

public sealed partial class CrossedAdrenalineActionEvent : InstantActionEvent;

public sealed partial class CrossedInfectTargetActionEvent : EntityTargetActionEvent;

[Serializable, NetSerializable]
public sealed partial class CrossedInfectDoAfterEvent : SimpleDoAfterEvent;
