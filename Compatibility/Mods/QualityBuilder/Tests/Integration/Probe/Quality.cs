using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

public sealed partial class CompatibilityProbe
{
    private void Quality()
    {
        foreach (var research in new[] {"PRF_BasicDrones","PRF_ImprovedDrones","PRF_AdvancedDrones"})
        {
            var project=DefDatabase<ResearchProjectDef>.GetNamed(research);
            if(!project.IsFinished) Find.ResearchManager.FinishProject(project,false);
        }
        var station=Place("PRF_MiniHelper",0,0);
        var work=(Dictionary<WorkTypeDef,bool>)station.GetType().GetProperty("GetWorkSettings").GetValue(station);
        foreach(var key in work.Keys.ToArray()) work[key]=false;
        work[WorkTypeDefOf.Construction]=true;
        var drone=PawnGenerator.GeneratePawn(DefDatabase<PawnKindDef>.GetNamed("PRFDroneKind"),Faction.OfPlayer);
        drone.GetType().GetField("BaseStation").SetValue(drone,station);
        GenSpawn.Spawn(drone,At(3,0),map);
        drone.workSettings ??= new Pawn_WorkSettings(drone);
        drone.workSettings.EnableAndInitialize();
        drone.workSettings.SetPriority(WorkTypeDefOf.Construction,1);
        Check(drone.skills.GetSkill(SkillDefOf.Construction).Level==20,"drone has research level 20");
        Pawn Human(int x,int level)
        {
            Pawn pawn;
            int attempts=0;
            do
            {
                pawn=PawnGenerator.GeneratePawn(PawnKindDefOf.Colonist,Faction.OfPlayer);
                attempts++;
            }
            while (pawn.skills.GetSkill(SkillDefOf.Construction).TotallyDisabled && attempts < 30);
            GenSpawn.Spawn(pawn,At(x,0),map);
            pawn.workSettings.EnableAndInitialize();
            pawn.workSettings.SetPriority(WorkTypeDefOf.Construction,1);
            pawn.skills.GetSkill(SkillDefOf.Construction).Level=level;
            Check(pawn.skills.GetSkill(SkillDefOf.Construction).Level==level && pawn.workSettings.WorkIsActive(WorkTypeDefOf.Construction),"human builder has requested active construction skill");
            return pawn;
        }
        var low=Human(-3,5);
        var high=Human(-6,15);
        var qb=AccessTools.TypeByName("QualityBuilder.QualityBuilder");
        var finish=AccessTools.TypeByName("QualityBuilder._WorkGiver_ConstructFinishFrames");
        var worker=new WorkGiver_ConstructFinishFrames();
        worker.def=DefDatabase<WorkGiverDef>.AllDefsListForReading.First(d=>d.giverClass==worker.GetType());
        var frame=(Frame)ThingMaker.MakeThing(ThingDefOf.Bed.frameDef,ThingDefOf.WoodLog);
        frame.SetFactionDirect(Faction.OfPlayer);
        GenSpawn.Spawn(frame,At(7,0),map);
        var wood=ThingMaker.MakeThing(ThingDefOf.WoodLog);
        wood.stackCount=100;
        frame.resourceContainer.TryAdd(wood);
        map.regionAndRoomUpdater.RebuildAllRegionsAndRooms();
        map.reachability.ClearCache();
        if(qb!=null) qb.GetMethod("setSkilled").Invoke(null,[frame,(QualityCategory?)QualityCategory.Excellent,true]);
        Report($"drone skill={drone.skills.GetSkill(SkillDefOf.Construction).Level} faction={drone.Faction} spawned={drone.Spawned} mech={drone.RaceProps.IsMechanoid} active={drone.workSettings.WorkIsActive(WorkTypeDefOf.Construction)} designated={qb?.GetMethod("hasDesignation").Invoke(null,[frame])}");
        Job JobFor(Pawn p)=>worker.JobOnThing(p,frame,false);
        foreach(var pawn in new[]{drone,high,low})
        {
            var skill=qb?.GetMethod("getPawnConstructionSkill").Invoke(null,[pawn]);
            var can=qb?.GetMethod("pawnCanConstruct").Invoke(null,[pawn]);
            var enough=finish?.GetMethod("isPawnGoodEnoughToBuild").Invoke(null,[pawn]);
            Report($"pawn={pawn.def.defName} skill={pawn.skills.GetSkill(SkillDefOf.Construction).Level} QBskill={skill} QBcan={can} QBenough={enough} job={JobFor(pawn)?.def.defName}");
        }
        Check(JobFor(drone)?.def==JobDefOf.FinishFrame,"level 20 drone receives non-forced quality construction job");
        if(qb!=null)
        {
            Check((bool)qb.GetMethod("hasDesignation").Invoke(null,[frame]),"quality designation is active");
            Check((bool)qb.GetMethod("pawnCanConstruct").Invoke(null,[low]) && (bool)qb.GetMethod("pawnCanConstruct").Invoke(null,[high]),"human builders remain eligible for skill comparison");
            Check(JobFor(low)==null && JobFor(high)==null,"lower-skilled human builders excluded with level 20 drone");
            drone.workSettings.SetPriority(WorkTypeDefOf.Construction,0);
            Check(!(bool)qb.GetMethod("pawnCanConstruct").Invoke(null,[drone]),"construction-disabled drone remains ineligible");
            drone.workSettings.SetPriority(WorkTypeDefOf.Construction,1);
        }
    }
}
