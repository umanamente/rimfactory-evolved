using RimWorld;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Storage
{
    [StaticConstructorOnStartup]
    // ReSharper disable once ClassNeverInstantiated.Global
    public class Building_StorageUnitIOPort : Building_StorageUnitIOBase
    {
        // Use the same live stock checks and vanilla stack operations as the pusher.
        protected override bool IsAdvancedPort => false;

        // Add-ons patch the intake of this port alone, as Compact does for its wall ports. Harmony needs the method here.
        protected override void RefreshInput() => base.RefreshInput();

        public override IEnumerable<Gizmo> GetGizmos()
        {
            foreach (Gizmo g in base.GetGizmos()) yield return g;
            yield return new Command_Action()
            {
                defaultLabel = "PRFIOMode".Translate() + ": " + (IOMode == StorageIOMode.Input ? "PRFIOInput".Translate() : "PRFIOOutput".Translate()),
                action = () =>
                {
                    Find.WindowStack.Add(new FloatMenu([
                        new FloatMenuOption("PRFIOInput".Translate(),
                            () => SelectedPorts().ToList().ForEach(p => p.IOMode = StorageIOMode.Input)),
                        new FloatMenuOption("PRFIOOutput".Translate(),
                            () => SelectedPorts().ToList().ForEach(p => p.IOMode = StorageIOMode.Output))
                    ]));
                },
                icon = IOModeTex
            };
        }

        private IEnumerable<Building_StorageUnitIOPort> SelectedPorts()
        {
            var l = Find.Selector.SelectedObjects.OfType<Building_StorageUnitIOPort>().ToList();
            if (!l.Contains(this))
            {
                l.Add(this);
            }
            return l;
        }
    }

    // ReSharper disable once ClassNeverInstantiated.Global
    public class DefModExtension_StorageUnitIOPortColor : DefModExtension
    {
        // ReSharper disable once InconsistentNaming
        // ReSharper disable once UnassignedField.Global
        public Color inColor;
        // ReSharper disable once InconsistentNaming
        // ReSharper disable once UnassignedField.Global
        public Color outColor;
    }
}
