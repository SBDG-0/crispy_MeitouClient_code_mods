using Meitou.Game.Ui;
using Meitou.Modding;
using Meitou.Simulation;

namespace SparringMeitou;

/// <summary>
/// Sparring for Meitou: right-click a squadmate and choose Spar, and the selected character and that squadmate fight one on one for combat experience.
/// Written for Meitou from the behaviour of the RE_Kenshi plugin "Sparring" (Workshop 3776308916); no code of it is used. See README.txt.
/// </summary>
public sealed class SparringMod : IMod
{
    /// <summary>
    /// The context, for logging from the simulation.
    /// </summary>
    internal static ModContext? Context;


    internal static void ResetDraft() { }

    internal static volatile WorldSnapshot? Shown;

    // Other player factions use Meitou's consent-based Offer to spar instead.
    internal static bool SameFaction(CharacterSnapshot target, IReadOnlyList<CharacterId> selected) =>
        Shown is { } snapshot && target.Faction == snapshot.Viewer.Faction
        && selected.All(id => snapshot.Characters.Any(c => c.Id == id && c.Faction == target.Faction));

    /// <inheritdoc/>
    public void Initialize(ModContext c)
    {
        Context = c;
        var settings = new SparringSettings();
        var group = c.AddSettings(settings);
        SparOptions.Current = settings.ToOptions();
        group.Changed += _ => SparOptions.Current = settings.ToOptions();

        c.AddSystem("sparring", build => new SparSystem(build.Data, build.Find<Meitou.Simulation.Combat.CombatSystem>()), SystemAnchor.End);
        Multiplayer.Register(c);
        SquadsSparButton.Register(c);
        c.AddUi(new MenuRows());
        c.AddFrame(frame => Shown = frame.Snapshot);
        c.AddDebugCommand("Sparring: status", _ => SparSystem.Current?.Status() ?? Multiplayer.Status);
        c.Log($"ready {c.Manifest.Version}: {SparOptions.Current.Describe()}");
    }

    /// <summary>
    /// The row on a squadmate's right-click menu. Runs on the window thread, every frame a character is under the pointer: it reads only the menu's
    /// context and what the simulation published, and the simulation repeats every check when the row is chosen.
    /// </summary>
    internal static IEnumerable<UiMenuVerb> Rows(UiMenuContext context)
    {
        var target = context.Target;
        var selected = context.Selected;

        // A selected character has no menu of its own unless a row makes one, and a plain right click must stay what it was.
        if (selected.Count == 0 || target.Animal || selected.Contains(target.Id)) return [];

        // A prisoner bout another mod started: either fighter can be clicked, the prisoner too.
        var id = target.Id;
        var view = Multiplayer.View ?? SparSystem.Current?.ApiView ?? SparSystem.SparApiView.Empty;
        if (view.BoutOpponents.ContainsKey(id))
            return [new UiMenuVerb("Stop Bout", () => context.Enqueue(new StopSparCommand(id) { Tick = context.Tick }))];

        if (!target.IsPlayer) return [];
        if (view.Opponents.ContainsKey(id))
            return [new UiMenuVerb("Stop Sparring", () => context.Enqueue(new StopSparCommand(id) { Tick = context.Tick }))];

        if (target.Down || target.Imprisoned || !target.CarriedBy.IsNone || target.Body is not { Dead: false }) return [];

        if (selected.Count != 1 || !view.Ready || !SameFaction(target, selected)) return [];
        return [new UiMenuVerb("Spar", () => context.Enqueue(new SparCommand(selected[0], id) { Tick = context.Tick }))];
    }
    sealed class MenuRows : IUiExtension
    {
        public string Id => "SparringMeitou.menu";

        public void Register(UiRegistration registration) => registration.AddCharacterMenuVerbs(Rows);
    }
}

/// <summary>
/// The settings group on Esc > Settings > Mods.
/// </summary>
public sealed class SparringSettings
{
    /// <summary>
    /// How hard sparring partners hit each other.
    /// </summary>
    [Setting("Damage while sparring (%)", Min = 10, Max = 100, Step = 5,
        Hint = "How much of a normal blow lands in a spar. Less damage means a longer fight and more practice.")]
    public int DamagePercent { get; set; } = 50;

    /// <summary>
    /// How much experience a spar gives.
    /// </summary>
    [Setting("Experience from sparring (%)", Min = 0, Max = 100, Step = 5,
        Hint = "How much of the usual combat and toughness experience a spar gives. Lower it to keep training slow.")]
    public int ExperiencePercent { get; set; } = 100;

    /// <summary>
    /// How far from where a spar starts the fighters may go.
    /// </summary>
    [Setting("Sparring circle (metres)", Min = 0, Max = 20, Step = 2,
        Hint = "Keeps both fighters this close to where the one you right-clicked stood, so a spar stays inside a dojo. 0: no circle. Used from the next spar.")]
    public int CircleMetres { get; set; }

    /// <summary>
    /// The safety rules.
    /// </summary>
    [Setting("Keep sparring safe", Hint = "No one dies or loses a limb: blows are held back, the spar stops before a serious injury, and anyone bleeding to death is healed.")]
    public bool KeepSafe { get; set; } = true;

    /// <summary>
    /// The message at the end of a spar.
    /// </summary>
    [Setting("Announce the result", Hint = "Show a message saying who won or why the spar ended.")]
    public bool Announce { get; set; } = true;

    internal SparOptions ToOptions() => new(Math.Clamp(DamagePercent, 10, 100), Math.Clamp(ExperiencePercent, 0, 100),
        SparRules.CircleUnits(CircleMetres), KeepSafe, Announce);
}

/// <summary>
/// The settings as one immutable value: the window thread replaces it, the simulation copies it once per tick. <paramref name="Circle"/> is in world
/// units (0: none).
/// </summary>
internal sealed record SparOptions(int DamagePercent, int ExperiencePercent, float Circle, bool KeepSafe, bool Announce)
{
    static volatile SparOptions _current = new(50, 100, 0, true, true);

    internal static SparOptions Current
    {
        get => _current;
        set => _current = value;
    }

    internal string Describe() => $"damage {DamagePercent}%, experience {ExperiencePercent}%, "
        + $"circle {(Circle > 0 ? $"{Circle / SparRules.Metre:0} m" : "off")}, safe {(KeepSafe ? "on" : "off")}, announce {(Announce ? "on" : "off")}";
}


