using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

public sealed partial class CompatibilityProbe
{
    private void QualityFlight()
    {
        foreach(var research in new[]{"PRF_BasicDrones","PRF_ImprovedDrones","PRF_AdvancedDrones"})
        {
            var project=DefDatabase<ResearchProjectDef>.GetNamed(research);
            if(!project.IsFinished) Find.ResearchManager.FinishProject(project,false);
        }
        var station=Place("ConstructionDroneStation",0,0);
        var work=(Dictionary<WorkTypeDef,bool>)station.GetType().GetProperty("GetWorkSettings").GetValue(station);
        Check(work.ContainsKey(WorkTypeDefOf.Construction),"construction station from Drones add-on is loaded");
        foreach(var key in work.Keys.ToArray()) work[key]=key==WorkTypeDefOf.Construction;
        var frame=(Frame)ThingMaker.MakeThing(ThingDefOf.Bed.frameDef,ThingDefOf.WoodLog);
        frame.SetFactionDirect(Faction.OfPlayer);
        GenSpawn.Spawn(frame,At(5,0),map);
        var wood=ThingMaker.MakeThing(ThingDefOf.WoodLog);
        wood.stackCount=45;
        frame.resourceContainer.TryAdd(wood);
        map.regionAndRoomUpdater.RebuildAllRegionsAndRooms();
        map.reachability.ClearCache();
        var qb=AccessTools.TypeByName("QualityBuilder.QualityBuilder");
        if(qb!=null)
        {
            qb.GetMethod("setSkilled").Invoke(null,[frame,(QualityCategory?)QualityCategory.Excellent,true]);
            Check((bool)qb.GetMethod("hasDesignation").Invoke(null,[frame]),"excellent-quality designation is active");
        }
        var fuel=station.TryGetComp<CompRefuelable>();
        Report($"initial station fuel={fuel.Fuel} power={station.TryGetComp<CompPowerTrader>().PowerOn}");
        bool sawFinish=false;
        bool level20=false;
        int elapsed=0;
        for(; elapsed<3600 && !frame.Destroyed; elapsed++)
        {
            Advance(1);
            foreach(var drone in map.mapPawns.AllPawnsSpawned.Where(p=>p.def.defName=="PRFDrone"))
            {
                if(drone.CurJobDef==JobDefOf.FinishFrame && drone.CurJob.targetA.Thing==frame)
                {
                    if(!sawFinish) Report($"autonomous job +{elapsed+1} id={drone.ThingID} skill={drone.skills.GetSkill(SkillDefOf.Construction).Level}");
                    sawFinish=true;
                    level20|=drone.skills.GetSkill(SkillDefOf.Construction).Level==20;
                }
            }
        }
        var bed=At(5,0).GetFirstThing(map,ThingDefOf.Bed);
        Report($"autonomy +{elapsed} sawFinish={sawFinish} skill20={level20} frameDestroyed={frame.Destroyed} bed={bed!=null} stationFuel={fuel.Fuel}");
        Check(sawFinish && level20 && frame.Destroyed && bed!=null,"level 20 drone independently takes and finishes quality construction");
    }
}
