using ProjectRimFactory.Common;
using ProjectRimFactory.Common.HarmonyPatches;
using RimWorld;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Verse;
namespace ProjectRimFactory.Industry
{
    // ReSharper disable once ClassNeverInstantiated.Global
    public class Building_DeepQuarry : Building, IXMLThingDescription
    {
        private float GetProduceMtbHours => def.GetModExtension<DeepQuarryDefModExtension>().TickCount;
        static IEnumerable<ThingDef> cachedPossibleRockDefCandidates;
        private int productionTime; // number of ticks this has been running since last production check
        private CompFlickable flick;
        private CompPowerTrader power;
        private CompRefuelable fuel;
        private int producedChunksTotal;

        public override void SpawnSetup(Map map, bool respawningAfterLoad)
        {
            base.SpawnSetup(map, respawningAfterLoad);
            flick = GetComp<CompFlickable>();
            power = GetComp<CompPowerTrader>();
            fuel = GetComp<CompRefuelable>();
        }

        private static IEnumerable<ThingDef> PossibleRockDefCandidates
        {
            get
            {
                if (cachedPossibleRockDefCandidates != null)
                {
                    return cachedPossibleRockDefCandidates;
                }
                return cachedPossibleRockDefCandidates = from def in DefDatabase<ThingDef>.AllDefs
                                                         where def.building != null && def.building.isNaturalRock && def.building.mineableThing != null
                                                         select def;
            }
        }

        private IEnumerable<ThingDef> GetPossibleRockDefCandidatesFilterd(ThingDef thingDef)
        {
            return PossibleRockDefCandidates
                  .Where(d => !thingDef.GetModExtension<ModExtension_Miner>()?.IsExcluded(d.building.mineableThing) ?? true);
        }

        private void RunDrill(int ticks)
        {
            if (!Spawned || flick is { SwitchIsOn: false } || power is { PowerOn: false }
                || fuel is { HasFuel: false } || this.IsBrokenDown()
                || PatchStorageUtil.GetPRFMapComponent(Map).OutputBlocked(this)) return;

            if (fuel != null)
            {
                if (ticks == 1)
                {
                    // CompTick already charges continuous consumers on the normal ticker.
                    if (fuel.Props.consumeFuelOnlyWhenUsed) fuel.Notify_UsedThisTick();
                }
                else
                {
                    // Rare and long tickers never run CompRefuelable.CompTick.
                    float cost = fuel.Props.fuelConsumptionRate * ticks / GenDate.TicksPerDay;
                    if (fuel.Fuel < cost)
                        ticks = (int)Math.Ceiling(ticks * (double)fuel.Fuel / cost);
                    fuel.ConsumeFuel(cost);
                }
                if (!Spawned) return;
            }

            productionTime += ticks;
            if (productionTime < GenTicks.TickLongInterval) return;
            productionTime -= GenTicks.TickLongInterval;
            if (Rand.MTBEventOccurs(GetProduceMtbHours, GenDate.TicksPerHour, GenTicks.TickLongInterval))
                GenerateChunk();
        }

        protected override void Tick()
        {
            base.Tick();
            RunDrill(1);
        }

        public override void TickRare()
        {
            base.TickRare();
            RunDrill(GenTicks.TickRareInterval);
        }

        public override void TickLong()
        {
            base.TickLong();
            RunDrill(GenTicks.TickLongInterval);
        }

        public override void ExposeData()
        {
            Scribe_Values.Look(ref producedChunksTotal, "producedTotal");
            Scribe_Values.Look(ref productionTime, "PRF_productionTime");
            base.ExposeData();
        }

        protected virtual void GenerateChunk()
        {
            var product = GetChunkThingToPlace();
            Map.GetComponent<PRFMapComponent>().Deliver(this, product, GetComp<CompOutputAdjustable>().CurrentCell,
                placed: (item, _) => GetComp<CompChunkHauling>()?.Delivered(item));
            producedChunksTotal++;
        }

        public override void DrawGUIOverlay()
        {
            base.DrawGUIOverlay();
            MachineOverlay.DrawDelivery(this, flick?.SwitchIsOn != false && power?.PowerOn != false
                && fuel?.HasFuel == false ? MachineIssue.Fuel : MachineIssue.None);
        }

        private ThingDef getRock => GetPossibleRockDefCandidatesFilterd(this.def)
                .RandomElementByWeight(d => d.building.isResourceRock ? d.building.mineableScatterCommonality * d.building.mineableScatterLumpSizeRange.Average * d.building.mineableDropChance : 3f);

        protected virtual Thing GetChunkThingToPlace()
        {
            var rock = getRock;
            // Because we make our rocks ourselves, we have to handle bonus items and product modifications (bonuses) directly:
            var tmpList = new List<Thing>();
            def.GetModExtension<ModExtension_ModifyProduct>()?.ProcessProducts(tmpList, this as IBillGiver, this);
            if (tmpList.Count > 0) return tmpList[0]; // code framework enforces placing only a single thing
            var t = ThingMaker.MakeThing(rock.building.mineableThing);
            t.stackCount = rock.building.mineableYield;
            return t;
        }

        public override string GetInspectString()
        {
            var stringBuilder = new StringBuilder();
            var s = base.GetInspectString();
            if (!string.IsNullOrEmpty(s))
            {
                stringBuilder.AppendLine(s);
            }
            stringBuilder.Append("DeepQuarry_TotalSoFar".Translate(producedChunksTotal));
            return stringBuilder.ToString().TrimEndNewlines();
        }

        public string GetDescription(ThingDef def)
        {
            //Get Items that Building_DeepQuarry can Produce
            var rocks = GetPossibleRockDefCandidatesFilterd(def).ToList();
            var helpText = "PRF_DescriptionUpdate_CanMine".Translate();
            foreach (var rock in rocks)
            {
                helpText += $"    - {rock.LabelCap} x{rock.building.mineableYield}\r\n";
            }
            helpText += "\r\n";

            return helpText;
        }

#if DEBUG
        public override IEnumerable<Gizmo> GetGizmos()
        {
            foreach(var gizmo in base.GetGizmos())
            {
                yield return gizmo;
            }

            const int trials = 100000;

            yield return new Command_Action()
            {
                defaultLabel = $"Output simulation result log of mining {trials} times",
                defaultDesc = $"Output simulation result log of mining {trials} times",
                action = () =>
                    Log.Message("number of trials : " + trials + System.Environment.NewLine +
                        Enumerable.Range(0, trials)
                            .Select(i => GetChunkThingToPlace())
                            .GroupBy(t => Tuple.Create(t.def, t.stackCount))
                            .ToList()
                            .Select(g => new { Def = g.Key.Item1, StackCount = g.Key.Item2, Count = g.Count() })
                            .OrderByDescending(p => p.Count)
                            .Aggregate("", (t, i) => t + "def : " + i.Def.defName + " / stackCount : " + i.StackCount + " / minedCount : " + i.Count + " / mine rate(%) : " + (((float)i.Count * 100f) / (float)trials) + System.Environment.NewLine))
            };
        }
#endif
    }
}
