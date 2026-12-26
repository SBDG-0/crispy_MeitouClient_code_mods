using Meitou.Modding;
using Meitou.Simulation;
using Meitou.Game.Ui;

namespace Meitou.SkillLevelUpInfo;

public sealed class SkillLevelUpMod : IMod
{
    public void Initialize(ModContext context)
    {
        var settings = new DisplaySettings();
        var display = new Display(settings, context.Log);
        var group = context.AddSettings(settings);
        group.Changed += _ => display.Reset();
        settings.Preview = display.RequestPreview;
        context.RegisterSnapshotExtra("skill-gains", new GainCodec());
        context.AddSystem("skill-gains", _ => new GainWatch(), SystemAnchor.End);
        context.AddFrame(display.Update);
        context.AddUi(new FloatingUi(display));
        NativeFloaterRenderer.Install(context, display, settings);
        context.Log("Skill Level Up Info: floating gold levels, blue XP gains and recent-training bars ready");
    }
}

public sealed class DisplaySettings
{
    [Setting("Enabled")]
    public bool Enabled { get; set; } = true;
    [Setting("XP gain text", Hint = "Accumulated skill gains as rising blue text, such as +3% Athletics.")]
    public bool FloatingLabels { get; set; } = true;
    [Setting("Skill level-up text", Hint = "Reached whole skill levels as rising gold text, such as Athletics 24.")]
    public bool LevelUpLabels { get; set; } = true;
    [Setting("Recent training bars")]
    public bool PanelBars { get; set; } = true;
    [Setting("Recent training rows", Min = 1, Max = 2)]
    public int MaxRows { get; set; } = 2;
    [Setting("Minimum XP gain (%)", Min = 0, Max = 100, Step = 0.25)]
    public float MinPercent { get; set; } = 5;
    [Setting("XP collection interval (seconds)", Min = 0.1, Max = 60, Step = 0.1)]
    public float AnnounceEverySeconds { get; set; } = 5;
    [Setting("XP text cooldown (seconds)", Hint = "Minimum real-time gap between blue labels for each character. Gains accumulate during the cooldown. Gold level-ups stay immediate; multiple labels may remain visible.", Min = 0, Max = 30, Step = 0.25)]
    public float XpTextCooldown { get; set; } = 10;
    [Setting("Recent training lifetime (seconds)", Min = 1, Max = 3600)]
    public float RecentSeconds { get; set; } = 120;
    [Setting("Selected characters only", Hint = "Only show floating text for selected characters. Hidden gains are not replayed later.")]
    public bool SelectedOnly { get; set; }
    [Setting("Text duration (seconds)", Min = 0.5, Max = 10, Step = 0.25)]
    public float Duration { get; set; } = 3;
    [Setting("Text scale", Min = 0.5, Max = 3, Step = 0.1)]
    public float Scale { get; set; } = 1;
    [Setting("Anchor height", Hint = "World-space height above the character's feet. Default places labels around the torso.", Min = 0, Max = 40)]
    public float Height { get; set; } = 10;
    [Setting("Hide with game UI")]
    public bool HideWithGameUi { get; set; } = true;
    [Setting("Log reached levels", Hint = "Copy reached levels to the Meitou log.")]
    public bool LogLevels { get; set; }
    [Setting("Preview", Button = "Show floating preview", Hint = "Shows a gold level-up and blue gain on the selected character after closing Settings.")]
    public Action Preview { get; set; } = () => { };
}



