using ProjectRimFactory.Common;
using ProjectRimFactory.Common.HarmonyPatches;
using RimWorld;
using System.Collections.Generic;
using System.Linq;
using ProjectRimFactory.SAL3.Tools;
using Verse;
using Verse.AI;

namespace ProjectRimFactory
{
    public partial class PRFGameComponent : GameComponent
    {
        internal TickWorkQueue DeferredSearch { get; } = new();
        internal PauseCacheQueue PauseCaches { get; } = new();

        public override void GameComponentUpdate()
        {
            Storage.PortCoolingDisplay.TrimMasks();
            if (PauseCaches.Count == 0 || Current.ProgramState != ProgramState.Playing
                || Find.TickManager.CurTimeSpeed != TimeSpeed.Paused || LongEventHandler.ShouldWaitForEvent
                || Scribe.mode != LoadSaveMode.Inactive || Find.CurrentMap == null) return;

            PauseCaches.Run(PauseCacheQueue.FrameBudget,
                static exception => Log.Error($"Project RimFactory paused cache update: {exception}"));
        }

        public override void GameComponentTick()
        {
            DeferredSearch.Run(Find.TickManager.TicksGame,
                exception => Log.Error($"Project RimFactory deferred search: {exception}"));
        }

        public static Pawn PRF_StaticPawn;
        public static Job PRF_StaticJob;

        public static void GenStaticPawn()
        {
            PRF_StaticPawn = PawnGenerator.GeneratePawn(PRFDefOf.PRFSlavePawn, Faction.OfPlayer);
            PRF_StaticPawn.Name = new NameTriple("...", "PRF_Static", "...");
        }

        public PRFGameComponent(Game game)
        {
            //Back Compatibility Setup

            var data = (List<BackCompatibilityConverter>)ReflectionUtility.BackCompatibilityConversionChain.GetValue(null);
            data.Add(new Common.BackCompatibility.PRF_BackCompatibilityConverter());
            ReflectionUtility.BackCompatibilityConversionChain.SetValue(null, data);

            PRFDefOf.PRFDrone.race.mechEnabledWorkTypes.AddRange(DefDatabase<WorkTypeDef>.AllDefs);

        }
        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref ShowQuantumSummary, "rfeShowQuantumSummary", true);
            Scribe_Collections.Look(ref editions, "specialSculptures", LookMode.Deep);
            editions ??= [];

            Scribe_Deep.Look(ref PRF_StaticPawn, "PRF_StaticPawn");
            Scribe_Deep.Look(ref PRF_StaticJob, "PRF_StaticJob");

        }







        public override void LoadedGame()
        {
            base.LoadedGame();
#if DEBUG
            //List all queue's for debug use
            foreach (IAssemblerQueue queue in AssemblerQueue)
            {
                Debug.Message(Debug.Flag.AssemblerQueue, "" + queue + "  - " + AssemblerQueue[AssemblerQueue.IndexOf(queue)].Map);
                Building building = queue as Building;
                Debug.Message(Debug.Flag.AssemblerQueue, "" + building.Map + " " + building.Position + "  --- ");
                foreach (Thing thing in AssemblerQueue[AssemblerQueue.IndexOf(queue)].Map.thingGrid.ThingsAt(building.Position))
                {
                    Debug.Message(Debug.Flag.AssemblerQueue, " " + thing + " is at " + building.Position);
                }
            }
#endif
            UpdateThingDescriptions.Update();
            if (ProjectRimFactory_ModSettings.PRF_LiteMode) PRF_CustomizeDefs.ToggleLiteMode();
            TraderMinifyCheck();

        }



        public override void StartedNewGame()
        {
            base.StartedNewGame();
            UpdateThingDescriptions.Update();
            if (ProjectRimFactory_ModSettings.PRF_LiteMode) PRF_CustomizeDefs.ToggleLiteMode();
            TraderMinifyCheck();
        }

        /// <summary>
        /// Removes ThingDef's that can't be minified from the PRF_Factory_Supplier
        /// </summary>
        private void TraderMinifyCheck()
        {
            var stockGenerators = PRFDefOf.PRF_Factory_Supplier.stockGenerators;

            for (var i = stockGenerators.Count - 1; i >= 0; i--)
            {
                if (stockGenerators[i] is StockGenerator_SingleDef stockDev)
                {
                    var thingDef = (ThingDef)ReflectionUtility.StockGeneratorSingleDefThingDef.GetValue(stockDev);
                    
                    if (!thingDef.Minifiable && thingDef.category == ThingCategory.Building)
                    {
                        stockGenerators.RemoveAt(i);
                    }
                }
            }
        }
    }
}
