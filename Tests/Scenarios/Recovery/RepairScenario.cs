using ProjectRimFactory;
using ProjectRimFactory.AutoMachineTool;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimFactory.MachineTests;

public sealed partial class MachineTests
{
    private sealed partial class RecoveryRun
    {
        private Building_WorkTable bench;
        private Building_AutoMachineTool machine;
        private SAL_TargetWorktable Target => ReadMember<SAL_TargetWorktable>(machine, "salTarget");
        private UnfinishedThing Workpiece => ReadMember<UnfinishedThing>(Target, "unfinished");
        private int Progress => ReadMember<int>(machine, "ElapsedWorkTicks");
        private Bill_ProductionWithUft Bill => (Bill_ProductionWithUft)bench.BillStack.Bills.Single();
        private List<Thing> Buffer => ReadMember<List<Thing>>(machine, "Products");
        private ThingDef Hat => ThingDef.Named("Apparel_Tuque");
        private Pawn mechanic;
        private Thing cloth, component;
        private UnfinishedThing original;
        private int frozen;
        private bool interrupted;
        private string lastRepair;
        private bool Fixing => mechanic.CurJobDef == JobDefOf.FixBrokenDownBuilding && mechanic.CurJob.targetA.Thing == bench;
        private int Claims => Map.reservationManager.ReservationsReadOnly.Count(r => r.Target.Thing == bench &&
            r.Claimant == PRFGameComponent.PRF_StaticPawn && r.Job == PRFGameComponent.PRF_StaticJob);
        private bool Owns => Fixing && Map.reservationManager.ReservedBy(bench, mechanic, mechanic.CurJob);
        private int Loose(ThingDef def) => Map.listerThings.ThingsOfDef(def).Sum(t => t.stackCount);

        private string RepairState() =>
            $"bench={bench.ThingID} sal={machine.ThingID} bill={Bill.GetUniqueLoadID()} piece={Workpiece?.ThingID} " +
            $"cloth={cloth?.ThingID}/{cloth?.stackCount} elapsed={Progress} pawn={mechanic.ThingID} " +
            $"job={mechanic.CurJob?.GetUniqueLoadID()} giver={mechanic.CurJob?.workGiverDef?.defName} " +
            $"part={mechanic.carryTracker.CarriedThing?.ThingID} broken={bench.IsBrokenDown()} claim={Claims} owns={Owns}";

        private Pawn MakeMechanic()
        {
            for (int i = 0; i < 50; i++)
            {
                var p = PawnGenerator.GeneratePawn(PawnKindDefOf.Colonist, Faction.OfPlayer);
                if (p.Downed || p.WorkTypeIsDisabled(WorkTypeDefOf.Construction) ||
                    !p.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation)) continue;
                p.skills.GetSkill(SkillDefOf.Construction).Level = 15;
                if (p.GetStatValue(StatDefOf.FixBrokenDownBuildingSuccessChance) < 1f) continue;
                GenSpawn.Spawn(p, At(7, -6), Map);
                p.inventory.innerContainer.ClearAndDestroyContents();
                foreach (var need in p.needs.AllNeeds) need.CurLevelPercentage = 0.95f;
                for (int hour = 0; hour < 24; hour++) p.timetable.SetAssignment(hour, TimeAssignmentDefOf.Work);
                p.workSettings.EnableAndInitializeIfNotAlreadyInitialized();
                p.workSettings.DisableAll();
                if (issue != Recovery.Contended) p.workSettings.SetPriority(WorkTypeDefOf.Construction, 1);
                Note($"Mechanic {p.ThingID} construction={p.skills.GetSkill(SkillDefOf.Construction).Level} " +
                    $"success={p.GetStatValue(StatDefOf.FixBrokenDownBuildingSuccessChance)} home={Map.areaManager.Home[bench.Position]}");
                return p;
            }
            throw new InvalidOperationException("No capable repair worker.");
        }

        private void Repair()
        {
            if (resume == null)
            {
                var builder = new Warehouse(test, trace);
                Grid(builder);
                bench = builder.Building<Building_WorkTable>("ElectricTailoringBench", Map.Center, Rot4.North, false);
                machine = builder.Building<Building_AutoMachineTool>("PRF_AutoCrafter", bench.InteractionCell, Rot4.North, false);
                WarmUp(bench, machine);
                var project = DefDatabase<ResearchProjectDef>.GetNamed("ComplexClothing");
                if (!project.IsFinished) Find.ResearchManager.FinishProject(project, doCompletionLetter: false);
                var recipe = DefDatabase<RecipeDef>.GetNamed("Make_Apparel_Tuque");
                var bill = new Bill_ProductionWithUft(recipe) { repeatMode = BillRepeatModeDefOf.RepeatCount, repeatCount = 1 };
                bench.BillStack.AddBill(bill);
                test.Check(Claims == 1 && recipe.UsesUnfinishedThing && recipe.products.Single().thingDef == Hat &&
                    recipe.products.Single().count == 1 && recipe.ingredients.Single().CountRequiredOfFor(ThingDefOf.Cloth, recipe, bill) == 20,
                    "One S.A.L. claim and a Core tuque order for 20 cloth");
                mechanic = MakeMechanic();
                cloth = GenSpawn.Spawn(ThingDefOf.Cloth, machine.Position + IntVec3.West, Map);
                cloth.stackCount = 20;
                cloth.SetForbidden(false, false);
                Until(() => Workpiece != null && Progress >= 80, 650, "work did not start");
                original = Workpiece;
                frozen = Progress;
                bench.GetComp<CompBreakdownable>().DoBreakdown();
                interrupted = true;
                ObserveRepair();
                Mark("break", bench.IsBrokenDown() && Claims == 0 && mechanic.CanReserve(bench) && frozen > 0,
                    $"Bench released immediately with {original.ThingID}, 20 cloth and {frozen} work ticks");
                if (issue == Recovery.Contended) HoldAfterRepair();
                else BeginRepair();
            }
            else
            {
                bench = Map.Center.GetFirstThing<Building_WorkTable>(Map);
                machine = bench.InteractionCell.GetFirstThing<Building_AutoMachineTool>(Map);
                mechanic = Map.mapPawns.FreeColonistsSpawned.Single(p => p.CurJobDef == JobDefOf.FixBrokenDownBuilding);
                component = mechanic.carryTracker.CarriedThing;
                original = Workpiece;
                frozen = Progress;
                cloth = original.ingredients.Single();
                interrupted = true;
                VerifyLoaded(RepairState());
                Require(Owns && Claims == 0 && bench.IsBrokenDown() && component?.def == ThingDefOf.ComponentIndustrial &&
                    mechanic.CurJob.playerForced == false && frozen > 0, "Lost repair ownership or carried component");
                ObserveRepair();
            }
            if (issue != Recovery.Contended)
            {
                Until(() => !bench.IsBrokenDown(), 6000, "repair timed out");
                Mark("repair", component.Destroyed && !Fixing && Loose(ThingDefOf.ComponentIndustrial) == 0 &&
                    mechanic.carryTracker.CarriedThing == null && !Map.reservationManager.IsReserved(component),
                    "Repair finished and consumed the one delivered component");
            }
            Until(() => Claims == 1 && Progress > frozen, Age + 600, "work did not resume");
            Mark("resume", Workpiece == original && !mechanic.CanReserve(bench) && !mechanic.CanReserve(bench, ignoreOtherReservations: true),
                $"Same workpiece resumed at {Progress} after {frozen}, exactly one S.A.L. claim");
            Until(() => Loose(Hat) == 1 && Bill.repeatCount == 0, Age + 5000, "no finished tuque");
            Through(Age + 600);
            Mark("hat", Claims == 1 && !Fixing && Bill.repeatCount == 0 && cloth.Destroyed && original.Destroyed &&
                Workpiece == null && Buffer.Count == 0 && Loose(ThingDefOf.Cloth) == 0 &&
                Map.listerThings.ThingsOfDef(Hat).Single().Stuff == ThingDefOf.Cloth,
                "One cloth tuque, no extra inputs, unfinished item, buffered product or repeat in 600 ticks");
        }

        private void BeginRepair()
        {
            var giver = (WorkGiver_FixBrokenDownBuilding)DefDatabase<WorkGiverDef>.GetNamed("FixBrokenDownBuilding").Worker;
            if (issue == Recovery.Repair)
            {
                Through(Age + 600);
                Mark("shortage", !Fixing && Claims == 0 && bench.IsBrokenDown() &&
                    Loose(ThingDefOf.ComponentIndustrial) == 0 && !giver.HasJobOnThing(mechanic, bench),
                    "600 ticks without a component, no repair, frozen order intact");
            }
            component = GenSpawn.Spawn(ThingDefOf.ComponentIndustrial, At(5, -4), Map);
            component.SetForbidden(false, false);
            int available = Age;
            test.Check(giver.HasJobOnThing(mechanic, bench), "Repair work giver sees the worker, bench and component");
            if (issue == Recovery.Ordered)
            {
                var order = giver.JobOnThing(mechanic, bench, true);
                order.workGiverDef = giver.def;
                test.Check(mechanic.jobs.TryTakeOrderedJob(order), "Manual repair order accepted");
            }
            Until(() => Owns && mechanic.carryTracker.CarriedThing == component, available + 4500,
                "worker did not reserve the bench and pick up the component");
            var job = mechanic.CurJob;
            Mark("job", job.playerForced == (issue == Recovery.Ordered) && job.workGiverDef == giver.def &&
                job.targetB.Thing == component && Map.reservationManager.ReservedBy(component, mechanic, job),
                $"{job.workGiverDef} forced={job.playerForced}, worker owns bench and component");
            if (issue == Recovery.Repair)
            {
                Through(Age + 250);
                Require(Owns && bench.IsBrokenDown() && mechanic.carryTracker.CarriedThing == component, "Not mid-repair");
                Save(Recovery.RepairLoad, RepairState);
            }
        }

        private void HoldAfterRepair()
        {
            // Controlled reservation race only. The other branches use the game's actual repair driver.
            var job = JobMaker.MakeJob(JobDefOf.Wait);
            job.expiryInterval = 300;
            mechanic.jobs.StartJob(job, JobCondition.InterruptForced);
            test.Check(mechanic.Reserve(bench, job), "Acquired a competing claim while broken");
            bench.GetComp<CompBreakdownable>().Notify_Repaired();
            for (int n = 0; n < 70; n++)
            {
                Step();
                Require(Map.reservationManager.ReservedBy(bench, mechanic, job) && Claims == 0, "S.A.L. stole the bench");
            }
            Mark("hold", Progress == frozen, "Foreign claim held for 70 ticks after simulated repair");
            Map.reservationManager.Release(bench, mechanic, job);
            int release = Age;
            Until(() => Claims == 1, release + 31, "S.A.L. missed the next claim attempt");
            Mark("claim", Claims == 1, $"Single claim restored in {Age - release} ticks");
        }

        private void ObserveRepair()
        {
            int claims = Claims;
            bool broken = bench.IsBrokenDown();
            Require(claims <= 1 && (!broken || claims == 0) && (!Owns || claims == 0) &&
                ReadMember<bool>(Target, "HasReservation") == (claims == 1), "Inconsistent or overlapping bench claims");
            string state = $"broken={broken} owner={claims} job={mechanic.CurJobDef}/{mechanic.CurJob?.workGiverDef} " +
                $"forced={mechanic.CurJob?.playerForced} repairClaim={Owns} carrying={mechanic.carryTracker.CarriedThing?.ThingID} " +
                $"piece={Workpiece?.ThingID} pending={Bill.repeatCount} hats={Loose(Hat)} buffer={Buffer.Count}";
            if (state != lastRepair)
            {
                lastRepair = state;
                Note($"{state} elapsed={(Workpiece != null ? Progress : 0)}");
            }
            if (!interrupted) return;
            if (broken || claims == 0)
                Require(Progress == frozen && Bill.repeatCount == 1 && Workpiece == original, "Progress changed without bench");
            Require(Loose(ThingDefOf.Cloth) == 0, "Loose or duplicated cloth");
            if (Bill.repeatCount == 1)
            {
                Require(Workpiece == original && !original.Destroyed && !original.Spawned && original.ingredients.Single() == cloth &&
                    ReadMember<List<Thing>>(Target, "ingredients").Single() == cloth && ReadMember<Bill>(Target, "bill") == Bill &&
                    !cloth.Spawned && !cloth.Destroyed && cloth.stackCount == 20 && cloth.def == ThingDefOf.Cloth &&
                    Buffer.Count == 0 && Loose(Hat) == 0 && Progress >= frozen, "Workpiece, ingredient or order changed");
            }
            else Require(Bill.repeatCount == 0 && cloth.Destroyed && Workpiece == null &&
                Loose(Hat) + Buffer.Where(t => t.def == Hat).Sum(t => t.stackCount) == 1, "Incorrect recipe balance");
        }
    }
}
