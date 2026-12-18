using System.Numerics;
using Meitou.Game.Ui;
using Meitou.Localisation;
using Meitou.Modding;
using Meitou.Simulation;
using Meitou.Simulation.Player;

namespace Meitou.SkillLevelUpInfo;

internal sealed class SkillState
{
    internal float Value, Pending;
    internal double First, Last;
    internal bool Leveled;
    internal void Observe(float before, float after, double now)
    {
        Value = after;
        if (after <= before) { Pending = 0; Leveled = false; return; }
        if (Pending <= 0) First = now;
        Pending += after - before;
        Last = now;
        Leveled |= Math.Floor(after) > Math.Floor(before);
    }
    internal int Take(double now, float minimum, float interval, bool allowFractional = true)
    {
        if (Pending <= 0) return 0;
        int kind = Leveled ? 2 : allowFractional && Pending * 100 >= minimum && now - First >= interval ? 1 : 0;
        if (kind != 0 || now - Last >= 120) { Pending = 0; Leveled = false; }
        return kind;
    }
}

internal sealed record FloatingLabel(long Id, CharacterId Character, string Text, bool Gold, double Born);
internal sealed record LabelDraw(long Id, string Text, bool Gold, Vector2 At, float Fade, float Scale);

internal sealed class Display(DisplaySettings settings, Action<string> log)
{
    readonly Dictionary<CharacterId, Dictionary<int, SkillState>> _skills = [];
    readonly Dictionary<CharacterId, List<int>> _rows = [];
    readonly List<FloatingLabel> _labels = [];
    readonly HashSet<CharacterId> _controlled = [];
    readonly Dictionary<CharacterId, CharacterSnapshot> _characters = [];
    readonly List<LabelDraw> _draws = [];
    readonly Dictionary<CharacterId, double> _nextBlue = [];
    long _lastNativeDraw;
    public IReadOnlyList<LabelDraw> Draws => _draws;
    string? _world;
    int _epoch = -1;
    long _last, _labelId;
    double _clock, _gameClock;
    bool _preview;

    internal void RequestPreview() => _preview = true;
    internal void Reset()
    {
        _skills.Clear(); _rows.Clear(); _labels.Clear(); _draws.Clear();
        _nextBlue.Clear();
        _lastNativeDraw = 0; _gameClock = 0;
        _world = null; _last = 0;
    }

    internal void Update(ModFrame frame)
    {
        _clock += frame.Seconds;
        // Same clock as DamageFloaters: real frame time multiplied by simulation speed.

        if (_epoch != frame.WorldNumber) { _epoch = frame.WorldNumber; Reset(); }
        var snapshot = frame.Snapshot;
        int seat = snapshot.Viewer.SeatId;
        bool owner = seat == 0 || snapshot.Players.FirstOrDefault(p => p.Seat == seat).Role == FactionRole.Owner;
        _controlled.Clear();
        foreach (var squad in snapshot.PlayerSquads)
            if (squad.ControlledBy(seat, owner)) _controlled.UnionWith(squad.Members);
        _characters.Clear();
        foreach (var c in snapshot.Characters)
            if (_controlled.Contains(c.Id)) _characters[c.Id] = c;

        if (snapshot.Extras.OfType<GainFeed>().FirstOrDefault() is { } feed)
        {
            if (_world != feed.World)
            {
                Reset(); _world = feed.World;
                _last = feed.Changes.LastOrDefault()?.Number ?? 0;
            }
            foreach (var gain in feed.Changes)
            {
                if (gain.Number <= _last) continue;
                _last = gain.Number;
                if (!settings.Enabled || !_controlled.Contains(gain.Character)) continue;
                if (!_skills.TryGetValue(gain.Character, out var skills)) _skills[gain.Character] = skills = [];
                if (!skills.TryGetValue(gain.Skill, out var state)) skills[gain.Skill] = state = new();
                state.Observe(gain.Before, gain.After, _clock);
            }
        }
        foreach (var id in _skills.Keys.Where(id => !_controlled.Contains(id)).ToArray()) { _skills.Remove(id); _rows.Remove(id); _nextBlue.Remove(id); }
        foreach (var (id, skills) in _skills)
        {
            var gold = new List<string>(); var blue = new List<string>();
            bool allowBlue = !_nextBlue.TryGetValue(id, out double next) || _clock >= next;
            if (frame.Speed <= 0) continue;
            foreach (var (index, state) in skills.OrderBy(pair => pair.Key))
            {
                float percent = state.Pending * 100;
                int kind = state.Take(_clock, Math.Clamp(settings.MinPercent, 0, 100), Math.Clamp(settings.AnnounceEverySeconds, 0.1f, 60), allowBlue);
                if (!settings.Enabled || settings.SelectedOnly && !frame.Selected.Contains(id)) continue;
                if (kind == 2 && settings.LevelUpLabels) gold.Add($"{Name(index)} {(int)Math.Floor(state.Value)}");
                else if (kind == 1 && settings.FloatingLabels) blue.Add($"+{percent:0}% {Name(index)}");
            }
            if (gold.Count > 0)
            {
                string text = Lines(gold);
                Add(id, text, true);
                if (settings.LogLevels) log($"{_characters.GetValueOrDefault(id)?.Name ?? "Character"}: {text}");
            }
            if (blue.Count > 0)
            {
                Add(id, Lines(blue), false);
                _nextBlue[id] = _clock + Math.Clamp(settings.XpTextCooldown, 0, 30);
            }
        }
        if (_preview && !frame.OpenScreens.Contains("settings") && frame.Selected.Count > 0)
        {
            _preview = false;
            Add(frame.Selected[0], Loc.Tr("Athletics") + " 24", true);
            Add(frame.Selected[0], "+3% " + Loc.Tr("Dexterity"), false);
        }
    }

    internal void AdvanceLabels(long stamp, double speed)
    {
        double seconds = _lastNativeDraw == 0 ? 0 : (stamp - _lastNativeDraw) / (double)System.Diagnostics.Stopwatch.Frequency;
        _lastNativeDraw = stamp;
        _gameClock += Math.Max(0, seconds * speed);
    }

    // Called in DamageFloaters.AddFloaters, after the current camera and character poses are ready.
    internal IReadOnlyList<LabelDraw> PrepareDraws(Func<CharacterSnapshot, Vector3> where, Func<Vector3, Vector2?> project, float uiScale)
    {
        _labels.RemoveAll(label => _gameClock - label.Born >= Math.Clamp(settings.Duration, 0.5f, 10) || !_controlled.Contains(label.Character));
        _draws.Clear();
        if (!settings.Enabled) return _draws;
        foreach (var label in _labels)
        {
            if (!_characters.TryGetValue(label.Character, out var c) || c.Body is { Dead: true }) continue;
            float age = (float)(_gameClock - label.Born), life = Math.Clamp(settings.Duration, 0.5f, 10);
            float rise = age * 12 / life;
            var worldAt = where(c) + new Vector3(0, Math.Clamp(settings.Height, 0, 40) * Math.Max(0.25f, c.Scale) + rise, 0);
            if (project(worldAt) is not { } at) continue;
            float fade = Math.Clamp(1 - (rise - 8) * 0.25f, 0, 1);
            _draws.Add(new(label.Id, label.Text, label.Gold, at, fade, uiScale));
        }
        return _draws;
    }
    void Add(CharacterId id, string text, bool gold)
    {
        _labels.Add(new(++_labelId, id, text, gold, _gameClock));
        if (_labels.Count > 128) _labels.RemoveAt(0);
    }

    internal IEnumerable<UiCharacterLine> Panel(UiCharacterContext context)
    {
        if (!settings.Enabled || !settings.PanelBars || !_controlled.Contains(context.Id)
            || !_skills.TryGetValue(context.Id, out var skills)) return [];
        if (!_rows.TryGetValue(context.Id, out var rows)) _rows[context.Id] = rows = [];
        int capacity = Math.Clamp(settings.MaxRows, 1, 2);
        rows.RemoveAll(i => !skills.TryGetValue(i, out var state) || _clock - state.Last > Math.Clamp(settings.RecentSeconds, 1, 3600));
        if (rows.Count > capacity) rows.RemoveRange(capacity, rows.Count - capacity);
        foreach (var pair in skills.OrderByDescending(p => p.Value.Last))
        {
            if (rows.Contains(pair.Key) || _clock - pair.Value.Last > Math.Clamp(settings.RecentSeconds, 1, 3600)) continue;
            if (rows.Count < capacity) rows.Add(pair.Key);
            else
            {
                int oldest = rows.OrderBy(i => skills[i].Last).First();
                if (_clock - skills[oldest].Last > 5 && pair.Value.Last > skills[oldest].Last) rows[rows.IndexOf(oldest)] = pair.Key;
            }
        }
        if (rows.Count == 0) return [];
        var result = new List<UiCharacterLine> { new("") { Divider = true } };
        foreach (int i in rows)
        {
            float progress = skills[i].Value - MathF.Floor(skills[i].Value);
            result.Add(new(Name(i), $"{progress * 100:0}%", progress, "Progress to the next trained skill level."));
        }
        return result;
    }

    static string Name(int index) => Loc.Tr(Skills.Watched[index].Name);
    static string Lines(List<string> lines) => string.Join("\n", lines.Take(4)) + (lines.Count > 4 ? $"\n+{lines.Count - 4}" : "");
}

