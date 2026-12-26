using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using Meitou.Cannibalism;
using Meitou.Simulation;
using Meitou.Simulation.Network;
using Meitou.Simulation.Replication;

static class Regression
{
    static void Main()
    {
        AssemblyLoadContext.Default.Resolving += (_, name) =>
        {
            string path = Path.Combine(Environment.GetEnvironmentVariable("MEITOU_RUNTIME")!, name.Name + ".dll");
            return File.Exists(path) ? AssemblyLoadContext.Default.LoadFromAssemblyPath(path) : null;
        };
        Run();
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    static void Run()
    {
        var original = new EatAliveOrder([new(5, 2), new(8, 4)], new(12, 3)) { Tick = 1234, Seat = 99 };
        using var writer = new WireWriter();
        try
        {
            new CommandWire().Encode(writer, original);
            throw new Exception("Unregistered command unexpectedly accepted");
        }
        catch (WireException) { Console.WriteLine("PASS: original missing-registration failure reproduced"); }

        var mods = new ModCommands();
        mods.Add(ModCommandType.Of("dxseba.cannibalism.shared", "eat-alive", new EatAliveOrderCodec(), EatAliveOrderCodec.Allow));
        var wire = new CommandWire(mods);
        wire.Encode(writer, original);
        var reader = new WireReader();
        byte[] bytes = writer.Written.ToArray();
        reader.Reset(bytes, 0, bytes.Length);
        Check(wire.TryDecode(reader, 2, out var decoded, out var error), error ?? "decode");
        var order = (EatAliveOrder)decoded!;
        Check(order.Target == original.Target && order.Eaters.SequenceEqual(original.Eaters), "character ids and generations");
        Check(order.Tick == 1234 && order.Seat == 2, "tick and connection-assigned seat");
        var system = new CannibalismSystem(new CannibalismSettings());
        system.Inputs(null!, [order]);
        Console.WriteLine("PASS: registered order crosses actual CommandWire and reaches mod Inputs; ids, tick and sender preserved");

        using var invalid = new MemoryStream();
        using var binary = new BinaryWriter(invalid, System.Text.Encoding.UTF8, true);
        binary.Write(12); binary.Write(3); binary.Write(int.MaxValue); binary.Flush(); invalid.Position = 0;
        try
        {
            new EatAliveOrderCodec().Read(new BinaryReader(invalid), 0);
            throw new Exception("Unbounded character count accepted");
        }
        catch (InvalidDataException) { Console.WriteLine("PASS: malformed count rejected before allocation"); }
        var victim = new CharacterSnapshot(new(12, 3), null, default, 0, []);
        void Set(string name, object value) => typeof(CharacterSnapshot).GetProperty(name)!.SetValue(victim, value);
        Check(!EatAliveMenu.Edible(victim), "healthy targets have no eating row");
        Set("Down", true);
        SimCommand? clicked = null;
        var rows = EatAliveMenu.Verbs(victim, original.Eaters, () => 1234, c => clicked = c).ToArray();
        Check(rows.Length == 1, "down target without detailed body still has eating row");
        rows[0].Choose();
        Check(clicked is EatAliveOrder meal && meal.Target == victim.Id && meal.Eaters.Count == 2,
            "menu click queues all selected eaters");
        Set("Body", new BodyStatus(0, 0, 0, false, true));
        Check(EatAliveMenu.Edible(victim), "dead targets on the ground have an eating row");
        Check(EatAliveMenu.Verbs(victim, original.Eaters, () => 1234, c => clicked = c).Any(), "corpse menu exposes eating command");
        Set("Body", new BodyStatus(1, 1, 1, true, false));
        Check(EatAliveMenu.Edible(victim), "unconscious targets retain eating row");
        Set("Down", false); Set("Body", new BodyStatus(1, 1, 1, false, false)); Set("Imprisoned", true);
        Check(EatAliveMenu.Edible(victim), "conscious prisoners have eating row");
        var ui = new Meitou.Game.Ui.UiHost();
        using var registration = ui.Register(new EatAliveMenu());
        var target = new Meitou.Game.Ui.UiMenuTarget(Meitou.Game.Ui.UiMenuTargetKind.Character, "Victim", default) { Character = victim };
        var menu = new Meitou.Game.Ui.UiMenuTargetContext(target, original.Eaters, default, () => false, () => 1234, c => clicked = c);
        Check(ui.MenuVerbs(menu).Any(v => v.Caption == "Eat Alive"), "registered menu row reaches installed 0.51.0 UI host");
        Console.WriteLine("PASS: living down/unconscious/caged menu targets and simultaneous-eater click");
        SharedRegression.Run();
    }

    static void Check(bool ok, string detail)
    {
        if (!ok) throw new Exception(detail);
    }
}

