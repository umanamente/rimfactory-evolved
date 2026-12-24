using ProjectRimFactory.Common;
using ProjectRimFactory.SAL3.Tools;
using ProjectRimFactory.Wagons;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace ProjectRimFactory.Drones
{
    
    public class Pawn_Drone : Pawn
    {
        public Building_DroneStation BaseStation;
        public Wagon WagonStation;
        internal DroneFlight Flight;
        internal DroneCargo Cargo;
        internal DroneGrowerRequest GrowerSearch { get; set; }
        internal bool WorkSettingsInitialized { get; set; }
        
        private ModExtension_Skills skillSettings;

        // don't do anythin exciting when killed - just disappear:
        //   (this keeps weird side effects from happening, such as
        //    forever increasing the list of dead drones)
        public override void Kill(DamageInfo? dinfo, Hediff exactCulprit = null)
        {
            // don't call base.Kill
            Destroy();
        }

        // or destroyed
        public override void Destroy(DestroyMode mode = DestroyMode.Vanish)
        {
            if (Spawned) DeSpawn();

            // The drone will not be deep-saved once it has returned or been destroyed.
            if (Current.Game != null && Find.BattleLog is { } battleLog && battleLog.AnyEntryConcerns(this))
                battleLog.Notify_PawnDiscarded(this, silentlyRemoveReferences: true);
            // don't call base.Destroy();
            // DO set mapIndexOrState to -2 to make "thing.Destroyed" true (needed for Work Tab Compatibility)
            ReflectionUtility.MapIndexOrState.SetValue(this, (sbyte)-2);
        }

        public override void SpawnSetup(Map map, bool respawningAfterLoad)
        {
            //Kill all invalid spawns
            if (BaseStation == null && WagonStation == null)
            {
                Kill(null);
                return;
            }

            Flight = default;
            if (!respawningAfterLoad) Flight.Observe(Find.TickManager.TicksGame, 0, 0, false, 0f);
            base.SpawnSetup(map, respawningAfterLoad);
            skills = new Pawn_SkillTracker(this);
            if (BaseStation != null)
            {
                skillSettings = BaseStation.ModExtensionDroneSkills;
                BaseStation.GetDroneSkillsRecord = DroneSkills.UpdateSkills(skills, BaseStation.GetDroneSkillsRecord, skillSettings, true);
            }
            else
            {
                DroneSkills.UpdateSkills(skills, new List<SkillRecord>(), null, true);
                workSettings ??= new Pawn_WorkSettings(this);
                workSettings.EnableAndInitialize();
                workSettings.DisableAll();
                WorkSettingsInitialized = true;
            }

            story = new Pawn_StoryTracker(this)
            {
                bodyType = BodyTypeDefOf.Thin,
                Childhood = DroneBackstories.childhood,
                Adulthood = DroneBackstories.adulthood
            };
            drafter = new Pawn_DraftController(this);
            relations = new Pawn_RelationsTracker(this);
            Name = new NameSingle("PRFDroneName".Translate());

            // Reapplying an area can interrupt a saved haul and trigger a new job search.
            // A drone loaded before its station would then treat its base as missing.
            if (BaseStation != null && respawningAfterLoad && !BaseStation.Spawned)
                LongEventHandler.ExecuteWhenFinished(ApplyStationArea);
            else
                ApplyStationArea();
        }

        private void ApplyStationArea()
        {
            if (Spawned && BaseStation is { Spawned: true } &&
                playerSettings.AreaRestrictionInPawnCurrentMap != BaseStation.DroneAllowedArea)
                playerSettings.AreaRestrictionInPawnCurrentMap = BaseStation.DroneAllowedArea;
        }

        public override void TickLong()
        {
            base.TickLong();
            if (!Spawned || BaseStation == null) return;
            BaseStation.GetDroneSkillsRecord = DroneSkills.UpdateSkills(skills, BaseStation.GetDroneSkillsRecord, skillSettings, true);
        }
        
        // TODO We could experiment with increasing MinTickIntervalRate per default for drones

        public override void DeSpawn(DestroyMode mode = DestroyMode.Vanish)
        {
            WagonStation?.DroneLost(this);
            Cargo = null;
            GrowerSearch?.Cancel();
            GrowerSearch = null;
            base.DeSpawn(mode);
            BaseStation?.Notify_DroneMayBeLost(this);
        }

        public override void Notify_Downed()
        {
            base.Notify_Downed();
            Kill(null);
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_References.Look(ref BaseStation, "station");
            Scribe_References.Look(ref WagonStation, "wagonStation");
        }

        internal static Pawn_Drone CreateForWagon(Wagon wagon)
        {
            var drone = (Pawn_Drone)ThingMaker.MakeThing(PRFDefOf.PRFDroneKind.race);
            drone.kindDef = PRFDefOf.PRFDroneKind;
            drone.SetFactionDirect(wagon.Faction);
            PawnComponentsUtility.CreateInitialComponents(drone);
            drone.gender = Gender.None;
            drone.ageTracker.AgeBiologicalTicks = 0;
            drone.ageTracker.AgeChronologicalTicks = 0;
            PawnTechHediffsGenerator.GenerateTechHediffsFor(drone);
            drone.Faction.Notify_PawnJoined(drone);
            drone.relations = new Pawn_RelationsTracker(drone);
            if (ModsConfig.IdeologyActive && wagon.Faction.ideos?.PrimaryIdeo is { } ideology)
            {
                drone.ideo = new Pawn_IdeoTracker(drone);
                drone.ideo.SetIdeo(ideology);
            }
            drone.WagonStation = wagon;
            return drone;
        }
    }
}
