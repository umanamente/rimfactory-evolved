using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Common
{
    public partial class ProjectRimFactory_ModComponent : Mod
    {
        public ProjectRimFactory_ModComponent(ModContentPack content) : base(content)
        {
            try
            {
                ProjectRimFactory_ModSettings.LoadXml(content);
                this.Settings = GetSettings<ProjectRimFactory_ModSettings>();
                this.HarmonyInstance = new Harmony("com.spdskatr.projectrimfactory");
                ReportSetup.Connect(content, HarmonyInstance.Id);
                RegisterPatches(this.HarmonyInstance);
                HarmonyPatches.RevivedDependencies.Refresh();
                Log.Message($"Project RimFactory Core {typeof(ProjectRimFactory_ModComponent).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>().InformationalVersion} - Harmony patches successful");
                availableSpecialSculptures = SpecialSculpture.LoadAvailableSpecialSculptures(content);
                
                ConditionalPatchHelper.InitHarmony(this.HarmonyInstance);
                ConditionalPatchHelper.PatchReachabilityCanReach.PatchHandler(ProjectRimFactory_ModSettings.PRF_Patch_Reachability_CanReach);
            }
            catch (Exception ex)
            {
                Log.Error("Project RimFactory Core :: Caught exception: " + ex);
            }

            try
            {
                LoadModSupport();
            }
            catch (Exception ex)
            {
                Log.Error("Project RimFactory Core :: LoadModSupport Caught exception: " + ex);
            }

        }




        


        private static void RegisterPatches(Harmony harmony)
        {
            // Construction patches share Harmony's default priority. Preserve their historical
            // registration order even when the compiler discovers namespaces in a different order.
            // Keep other patch classes in their original discovery positions.
            Type[] construction =
            [
                typeof(Wagons.FinishUpgrade), typeof(Wagons.RetryQuote),
                typeof(Storage.StorageConstruction), typeof(ConstructionTransition),
                typeof(AutoMachineTool.SplitterRetrySelection)
            ];
            var ordered = new Queue<Type>(construction);
            foreach (var type in AccessTools.GetTypesFromAssembly(Assembly.GetExecutingAssembly()))
            {
                if (!type.HasHarmonyAttribute()) continue;
                harmony.CreateClassProcessor(construction.Contains(type) ? ordered.Dequeue() : type).Patch();
            }
        }

        private void LoadModSupport()
        {
            LoadLightsOutSupport();
            LoadDubsSupport();
            LoadNiceBillTabSupport();
            LoadAdaptiveSupport();
            LoadIsoRimSupport();
            LoadVSIESupport();
            if (ModLister.HasActiveModWithName("RimFridge: Now with Shelves!"))
            {
                LoadRimFridgeSupport();
            }
            if (ModLister.HasActiveModWithName("Simple Utilities: Fridge"))
            {
                LoadSimpleFridgeSupport();
            }
            if (ModLister.HasActiveModWithName("ResearchPal - Forked"))
            {
                LoadResearchPalSupport();
            }
            else if (ModLister.HasActiveModWithName("ResearchPowl"))
            {
                LoadResearchPowlSupport();
            }else if (ModLister.HasActiveModWithName("Research Tree (Continued)"))
            {
                LoadResearchTreeSupport();
            }
            
            if (ModLister.HasActiveModWithName("SeedsPlease"))
            {
                LoadSeedsSupport();
            }
            if (ModLister.HasActiveModWithName("SeedsPlease: Lite"))
            {
                LoadSeedsLiteSupport();
            }
            if (ModLister.HasActiveModWithName("Vanilla Expanded Framework"))
            {
                LoadCropSupport();
            }
            if (ModLister.GetActiveModWithIdentifier("hatti.qualitybuilder", ignorePostfix: true) != null ||
                ModLister.HasActiveModWithName("QualityBuilder"))
            {
                LoadQualitySupport();
            }
            if (ModLister.HasActiveModWithName("Save Our Ship 2"))
            {
                LoadSOS2Support();
            }



        }


        public Harmony HarmonyInstance { get; private set; }

        public ProjectRimFactory_ModSettings Settings { get; private set; }

        public override void DoSettingsWindowContents(Rect inRect)
        {
            Settings.DoWindowContents(inRect);
        }

        public override string SettingsCategory()
        {
            return "ProjectRimFactoryModName".Translate();
        }

        public override void WriteSettings()
        {
            this.Settings.Apply();
            Settings.Write();
            if (this.Settings.RequireReboot)
            {
                Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation("PRF.Settings.RequireReboot".Translate(), () => GenCommandLine.Restart()));
            }
        }

    }
}
