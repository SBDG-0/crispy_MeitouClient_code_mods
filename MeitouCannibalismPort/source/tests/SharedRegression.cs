using System.Numerics;
using System.Reflection;
using HarmonyLib;
using Meitou.Cannibalism;
using Meitou.Data;
using Meitou.Data.Fcs;
using Meitou.Data.Gameplay;
using Meitou.Data.Gameplay.Ai;
using Meitou.Data.Gameplay.Bodies;
using Meitou.Data.World;
using Meitou.Simulation;
using Meitou.Simulation.Bodies;
using Meitou.Simulation.Construction;
using Meitou.Simulation.Kidnap;
using Meitou.Simulation.Movement;
using Meitou.Simulation.Population;

static class SharedRegression
{
    static void Check(bool ok, string detail)
    {
        if (!ok) throw new Exception(detail);
    }

    public static void Run()
    {
        using (var vanilla = new Rig(false))
        {
            vanilla.Order(vanilla.A);
            vanilla.Order(vanilla.B);
            Check(vanilla.Captives.Jobs.Count == 1, "baseline must reproduce one eater only");
        }
        var harmony = new Harmony("dxseba.cannibalism.shared.regression");
        SharedEating.Install(harmony);
        try
        {
            foreach (bool cage in new[] { false, true })
            {
                using var rig = new Rig(cage);
                rig.Order(rig.A, rig.B);
                Check(rig.Captives.Jobs.Count == 2, "two native jobs must start on the same victim");
                rig.World.RunTicks(30);
                Check(rig.Captives.Jobs.Count == 2 && rig.Captives.Jobs.All(j => j.Phase == CaptivePhase.Work), "both eaters working");
                Check(rig.Cold(rig.A).ActionClip == "eat" && rig.Cold(rig.B).ActionClip == "eat", "both native eating clips");
                Check(rig.Cold(rig.A).Medical!.Hunger > 1 && rig.Cold(rig.B).Medical!.Hunger > 1, "each eater fed");
                rig.Cold(rig.A).OrderQueue.Clear();
                rig.World.RunTicks(30);
                Check(rig.Captives.Jobs.Count == 1 && rig.Captives.Jobs[0].Worker == rig.B, "cancelling one leaves the other eating");
                Check(rig.Cold(rig.A).ActionClip is null && rig.Cold(rig.B).ActionClip == "eat", "independent clip cleanup");
                rig.Order(rig.A);
                Check(rig.Captives.Jobs.Count == 2, "another eater can join an existing meal");
                rig.World.Characters.Remove(rig.Victim);
                rig.World.RunTicks(30);
                Check(rig.Captives.Jobs.Count == 0 && rig.Cold(rig.A).ActionClip is null && rig.Cold(rig.B).ActionClip is null,
                    "victim removal cleans up all eaters");
                Console.WriteLine($"PASS: {(cage ? "cage" : "ground")} concurrent jobs, clips, individual feeding, cancellation, late join and target removal");
            }

            using (var rig = new Rig(false))
            {
                var cold = rig.Cold(rig.Victim);
                typeof(MedicalState).GetProperty("Dead")!.SetValue(cold.Medical, true);
                Check(cold.Medical!.Dead, "corpse fixture");
                rig.Order(rig.A, rig.B);
                rig.World.RunTicks(30);
                Check(rig.Captives.Jobs.Count == 2 && rig.Captives.Jobs.All(j => j.Phase == CaptivePhase.Work), "both eaters work on corpse");
                Check(rig.Cold(rig.A).ActionClip == "eat" && rig.Cold(rig.B).ActionClip == "eat", "corpse eating animations");
                Check(rig.Cold(rig.A).Medical!.Hunger > 1 && rig.Cold(rig.B).Medical!.Hunger > 1, "corpse feeds each eater");
                Console.WriteLine("PASS: two characters eat an already-dead victim and both regain hunger");
            }

            using (var one = new Rig(false))
            using (var two = new Rig(false))
            {
                float before = one.Health;
                one.Order(one.A); two.Order(two.A, two.B);
                one.World.RunTicks(30); two.World.RunTicks(30);
                float singleDamage = before - one.Health, sharedDamage = before - two.Health;
                Check(singleDamage > 0 && Math.Abs(sharedDamage - 2 * singleDamage) < 0.02f, "each eater applies its own native bite damage");
                Console.WriteLine($"PASS: additive bite damage (one={singleDamage}, two={sharedDamage})");
            }

            using (var rig = new Rig(false, distance: 300))
            {
                rig.Order(rig.A, rig.B);
                rig.World.RunTicks(60);
                Check(rig.World.Characters.Previous[rig.A.Slot].Position.X > 1000
                    && rig.World.Characters.Previous[rig.B.Slot].Position.X > 1010, "both distant eaters move toward the victim");
                rig.World.RunTicks(300);
                Check(rig.Captives.Jobs.Count == 2 && rig.Captives.Jobs.All(j => j.Phase == CaptivePhase.Work), "both distant eaters arrive and eat");
                Console.WriteLine("PASS: both eaters walk to a distant victim and begin eating");
            }

            using (var rig = new Rig(true))
            {
                rig.Order(rig.A, rig.B); rig.World.RunTicks(30);
                var cold = rig.Cold(rig.Victim);
                var ctx = new MedicalContext(GameConstants.Default, BodyOptions.Default, cold.Race!);
                for (int i = 0; i < 10 && !cold.Medical!.Dead; i++) cold.Medical!.BeingEaten(100000, 1, ctx, false);
                Check(cold.Medical!.Dead, "death fixture");
                rig.World.RunTicks(30);
                Check(rig.Captives.Jobs.Count == 0 && rig.Cold(rig.A).ActionClip is null && rig.Cold(rig.B).ActionClip is null,
                    "caged victim death ends all meals");
                Console.WriteLine("PASS: caged victim death ends both jobs and clears both clips");
            }

            using (var rig = new Rig(false))
            {
                var jobs = (List<CaptiveJob>)rig.Captives.Jobs;
                var blocker = new CaptiveJob { Kind = CaptiveJobKind.Gather, Worker = rig.A, Captive = rig.Victim, Cage = "", Faction = 1 };
                jobs.Add(blocker);
                rig.Order(rig.B);
                Check(jobs.Count == 1, "non-eating reservations must still block");
                jobs.Clear();
                jobs.Add(new CaptiveJob { Kind = CaptiveJobKind.EatBody, Worker = rig.A, Captive = rig.Victim, Cage = "", Faction = 1 });
                rig.Order(rig.B);
                Check(jobs.Count == 1, "NPC goal reservations must still block");
                jobs.Clear();
                rig.Order(rig.A);
                CannibalismMod.Settings.Enabled = false;
                try { rig.Order(rig.B); Check(jobs.Count == 1, "disabled mod retains vanilla exclusivity"); }
                finally { CannibalismMod.Settings.Enabled = true; }
                Console.WriteLine("PASS: non-eating jobs, NPC meals and disabled-mod behavior remain exclusive");
            }
        }
        finally { harmony.UnpatchAll(harmony.Id); }
    }

    sealed class Rig : IDisposable
    {
        public World World { get; }
        public CaptiveSystem Captives { get; }
        public CharacterId A, B, Victim;
        readonly CannibalismSystem _mod = new(CannibalismMod.Settings);
        public float Health => Cold(Victim).Medical!.Parts.Sum(p => p.Flesh);
        public CharacterCold Cold(CharacterId id) => World.Characters.Cold(id.Slot)!;

        public Rig(bool cage, float distance = 20)
        {
            var db = new GameDatabase();
            var fn = new FcsRecord { StringId = "91-test", Flags = 0x10, Name = "cage function", RecordType = FcsRecordType.BuildingFunctionality };
            fn.Ints["function"] = TownBuildings.CageFunction;
            fn.Floats["use range"] = 25;
            var record = new FcsRecord { StringId = "63-test", Flags = 0x10, Name = "cage", RecordType = FcsRecordType.Building };
            record.References["functionality"] = [new FcsReference(fn.StringId, 0, 0, 0)];
            var file = new FcsFile(); file.Records.AddRange([fn, record]); db.Apply(file, "fixture.mod");
            var data = PopulationData.Create(db, []);
            Captives = new CaptiveSystem(data, null);
            var walk = new OpenGroundWalkability((_, _) => 300);
            World = new World(new WorldSettings { Seed = 7, PublishSnapshots = false }, walk,
                [new MovementSystem(new PathService(walk, true)), Captives, _mod]);
            World.Player.Faction = 1;

            var chest = new BodyPartTemplate { StringId = "chest-test", Name = "Chest", Type = BodyPartType.Torso, Vital = true, Collapses = true };
            var leg = new BodyPartTemplate { StringId = "leg-test", Name = "Leg", Type = BodyPartType.Leg, Severance = true, CollapsePart = 16 };
            var race = new RaceData { StringId = "human-test", Name = "Human", Anatomy = [new(chest, 100, 100), new(leg, 100, 100)] };
            CharacterId Add(float x, bool player)
            {
                var cold = new CharacterCold { Race = race, Medical = MedicalState.Create(race, 50), IsPlayer = player, Faction = player ? 1 : 2 };
                cold.Medical.Hunger = 1;
                return World.Characters.Spawn(new CharacterHot { Position = new Vector3(x, 300, 1000), MaxSpeed = 40, WalkSpeed = 15 }, cold, 0);
            }
            A = Add(1000, true); B = Add(1010, true); Victim = Add(1000 + distance, false);
            Cold(Victim).Medical!.KnockOut(100000);
            if (cage)
            {
                var site = new BuildSite { Id = "test-cage", Record = record.StringId, Position = new Vector3(1020, 300, 1000), Owner = 1,
                    Materials = [], Complete = true };
                World.Buildings.Add(site);
                World.Fixtures.RegisterPlayerBuilding(World, data, site);
                Check(World.Fixtures.Imprison(World, Victim, World.Fixtures.OfBuilding(site.Id).Single()), "fixture imprisonment");
            }
        }

        public void Order(params CharacterId[] who)
        {
            _mod.Inputs(World, [new EatAliveOrder(who, Victim) { Tick = World.Tick }]);
            _mod.SlowWorld(World);
        }
        public void Dispose() => World.Dispose();
    }
}
