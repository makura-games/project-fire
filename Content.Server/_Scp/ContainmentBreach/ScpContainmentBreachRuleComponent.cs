using Robust.Shared.GameObjects;
using Robust.Shared.Timing;
using Robust.Shared.Audio;
using Robust.Shared.Localization;

namespace Content.Shared._Scp.GameTicking.Rules.ContainmentBreachRuleSystem;

[RegisterComponent]
public sealed partial class ScpContainmentBreachRuleComponent : Component
{
    /// <summary>
    /// Время до начала всего режима. Укаызвается в секундах.
    /// </summary>
    [DataField]
    public TimeSpan DelayTime = TimeSpan.FromSeconds(600);

    /// <summary>
    /// Время ограничения ЛКП после срабатывания режима. Указывается в секундах
    /// </summary>
    [DataField]
    public TimeSpan DelayTimeAPC = TimeSpan.FromSeconds(600);

    /// <summary>
    /// Звук, который воспроизводится в момент начала режима. 
    /// </summary>
    [DataField]
    public SoundSpecifier ToggleSound = new SoundPathSpecifier("/Audio/_Scp/Effects/Blackout/lever_toggled.ogg");

    /// <summary>
    /// Звук, который будет зациклен до окнчания раунда. Включается в момент начала режима.
    /// </summary>
    [DataField]
    public SoundSpecifier BreachMusic = new SoundPathSpecifier("/Audio/_Scp/Misc/SCPCBMenuTheme.ogg");

    /// <summary>
    /// Сообщения для игроков во время старта режима.
    /// </summary>
    [DataField]
    public LocId BreachMessageSCP = "scp-breach-message-scp";
    [DataField]
    public LocId BreachMessageDClass = "scp-breach-message-dclass";
    [DataField]
    public LocId BreachMessageStaff = "scp-breach-message-staff";

    /// <summary>
    /// Переменная, которая показывает открытие дверей с меткой "SCPDoorMark".
    /// </summary>
    [ViewVariables]
    public bool IsBreached = false;
    
    /// <summary>
    /// Переменная, которая показывает возможность переключения рубильника у ЛКП.
    /// </summary>
    [ViewVariables]
    public bool EnableAPC = false;

    /// <summary>
    /// Переменная для отсчёта времени срабатывания.
    /// </summary>
    [ViewVariables]
    public TimeSpan  TriggerTime;
}
