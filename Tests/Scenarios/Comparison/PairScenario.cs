using ProjectRimFactory.AutoMachineTool;
using RimWorld;
using Verse;

namespace RimFactory.MachineTests;

public sealed partial class MachineTests
{
    private void RunPair(PairPlan plan, LoadedBuild build)
    {
        if (loaded != (plan.Name != "baseline") || loaded && !seededLoad)
            throw new InvalidDataException("Unexpected pair entry or unseeded load.");
        if (loaded && RunRequest.Hash(RestartPlan.InputPath(build.Profile)) != plan.InputSha256)
            throw new InvalidDataException("Unexpected pair save.");

        PrepareStoneMap();
        int start = Find.TickManager.TicksGame;
        Report($"{plan.Name} PID={build.Pid} start={start} map={map.uniqueID} seed={PairPlan.Seed}");
        var roles = new StoneRole[4];
        var inspect = new Func<int, Thing[], LaneState>[4];
        for (int i = 0; i < roles.Length; i++)
        {
            var table = Bench(i);
            var sal = AtCell<Building_AutoMachineTool>(table.InteractionCell, "PRF_AutoCrafter");
            var bill = (Bill_Production)table.BillStack.Bills.Single();
            var input = AtCell<Thing>(sal.Position + IntVec3.West, i < 2 ? "ChunkGranite" : "ChunkMarble");
            // Unreferenced loose chunks are compressed by RimWorld and receive fresh IDs on load.
            // A vanilla haul designation keeps each ID in the original save. The colonists are waiting.
            if (!loaded) map.designationManager.AddDesignation(new Designation(input, DesignationDefOf.Haul));
            roles[i] = new StoneRole(table.ThingID, sal.ThingID, bill.GetUniqueLoadID(), bill.recipe.defName,
                input.ThingID, input.def.defName);
            inspect[i] = (offset, blocks) => InspectLane(table, sal, bill, input, offset, blocks);
        }

        var frames = new List<PairFrame>();
        var core = new int[4];
        var manager = map.GetComponent<BreakdownManager>();
        var parts = map.listerBuildings.allBuildingsColonist.Select(b => b.GetComp<CompBreakdownable>())
            .Where(c => c != null).ToArray();
        foreach (var part in parts) manager.Deregister(part);
        Rand.PushState(PairPlan.Seed);
        try
        {
            Capture(0);
            string hash;
            if (!loaded)
            {
                // No tick before saving. All order IDs and loose chunks come from the old package.
                SaveWithoutProbe("baseline");
                hash = RunRequest.Hash(PairPlan.Original(build.Profile));
            }
            else
            {
                hash = plan.InputSha256;
                var worker = map.mapPawns.FreeColonistsSpawned.First();
                for (int i = 0; i < roles.Length; i++)
                {
                    var input = ThingMaker.MakeThing(DefDatabase<ThingDef>.GetNamed(roles[i].Material));
                    var recipe = StoneRecipe(Recipes[i]);
                    var product = GenRecipe.MakeRecipeProducts(recipe, worker, [input], input, Bench(i)).Single();
                    recipe.Worker.ConsumeIngredient(input, recipe, map);
                    if (!input.Destroyed || product.def.defName != (i < 2 ? "BlocksGranite" : "BlocksMarble"))
                        throw new InvalidDataException($"Unexpected Core result on lane {i + 1}");
                    core[i] = product.stackCount;
                }
                for (int tick = 1; tick <= PairPlan.End; tick++)
                {
                    Find.TickManager.DoSingleTick();
                    Capture(tick);
                }
            }
            var result = new PairResult(build, plan.Name, start, map.uniqueID, hash, roles, core, frames,
                Find.TickManager.TicksGame - start);
            RunRequest.Write(Path.Combine(build.Profile, "game-result.json"), result);
            Report("COMPLETE");
        }
        finally
        {
            Rand.PopState();
            foreach (var part in parts) manager.Register(part);
        }

        void Capture(int offset)
        {
            if (Find.TickManager.TicksGame != start + offset) throw new InvalidDataException($"Skipped tick at +{offset}");
            bool checkpoint = PairPlan.Checkpoints.Contains(offset);
            if (checkpoint) CheckArena(offset);
            var blocks = map.listerThings.ThingsInGroup(ThingRequestGroup.HaulableEver)
                .Where(t => t.def.defName.StartsWith("Blocks")).ToArray();
            var frame = new PairFrame(offset, inspect.Select(read => read(offset, blocks)).ToArray(), blocks.Sum(t => t.stackCount));
            if (!checkpoint && frame.SameState(frames[^1])) return;
            frames.Add(frame);
            Report($"+{offset} tick={start + offset} blocks={frame.TotalBlocks} buffered={frame.Lanes.Sum(l => l.Buffered)}");
        }
    }

    private static LaneState InspectLane(Building_WorkTable table, Building_AutoMachineTool sal,
        Bill_Production bill, Thing input, int offset, Thing[] blocks)
    {
        if (!sal.Spawned || !table.Spawned)
            throw new InvalidDataException($"+{offset}: missing {table.ThingID} or {sal.ThingID}");
        var target = ReadMember<SAL_TargetWorktable>(sal, "salTarget");
        var held = ReadMember<List<Thing>>(target, "ingredients")?.SingleOrDefault();
        var active = ReadMember<Bill>(target, "bill");
        bool bound = target.my_workTable == table && ReadMember<Building_AutoMachineTool>(target, "mySAL") == sal &&
            table.BillStack.Bills.Single() == bill && bill.repeatMode == BillRepeatModeDefOf.RepeatCount &&
            (held == null ? active == null : active == bill && held == input && held.stackCount == 1);
        string product = input.def.defName == "ChunkGranite" ? "BlocksGranite" : "BlocksMarble";
        var buffer = ReadMember<List<Thing>>(sal, "Products");
        var nearby = blocks.Where(t => t.Position.InHorDistOf(sal.Position, 5)).ToArray();
        return new LaneState(input.Spawned, held == input, input.Destroyed, bill.repeatCount,
            ReadMember<WorkingState>(sal, "state").ToString(),
            held != null ? offset - ReadMember<int>(sal, "ElapsedWorkTicks") : null,
            bound, ReadMember<bool>(target, "HasReservation"), sal.GetComp<CompPowerTrader>().PowerOn,
            sal.IsBrokenDown() || table.IsBrokenDown(), buffer.Sum(t => t.stackCount), nearby.Sum(t => t.stackCount),
            buffer.Concat(nearby).Where(t => t.def.defName != product).Sum(t => t.stackCount));
    }
}
