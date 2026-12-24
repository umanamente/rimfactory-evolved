using HarmonyLib;
using ProjectRimFactory.SAL3.Things.Assemblers;
using ProjectRimFactory.SAL3.Things.Assemblers.Special;
using RimWorld;
using System.Collections.Generic;
using Verse;

namespace ProjectRimFactory.Common;

// Capture the order and discovered designs at the event. The printer always opens the current catalogue.
public sealed class MemorialLetter : StandardLetter
{
    private List<string> catalog;
    private List<string> created;
    private string collectionId = MemorialProgress.Original;

    internal static string ProgressText(MemorialProgress progress) =>
        (progress.Complete ? "RFE.Collection.Complete" : "RFE.Collection.Progress")
            .Translate(progress.Count, progress.Total, progress.Remaining);

    internal static TaggedString PrinterName => ThingDef.Named("PRF_MrTsArtMachine").LabelCap;

    private static string Message(SpecialSculpture design, MemorialProgress progress)
    {
        var next = progress.Complete ? "RFE.Collection.Collected".Translate("RFE.Collection.Tab".Translate())
            : "RFE.Collection.Collect".Translate();
        var intro = "RFE.Collection.Created".Translate(PrinterName, design.titleKey.Translate());
        return intro + "\n\n" + next + "\n\n" + MemorialTabs.Title(progress.CollectionId) +
            "\n" + ProgressText(progress);
    }

    internal static void Send(Thing sculpture, SpecialSculpture design)
    {
        var progress = Current.Game.GetComponent<PRFGameComponent>().ProgressFor(design.CollectionId);
        var letter = (MemorialLetter)LetterMaker.MakeLetter(
            "RFE.Collection.Legendary".Translate(), Message(design, progress),
            DefDatabase<LetterDef>.GetNamed("RFE_MemorialCreated"), sculpture);
        letter.catalog = progress.Catalog;
        letter.created = progress.Created;
        letter.collectionId = progress.CollectionId;
        Find.LetterStack.ReceiveLetter(letter);
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref collectionId, "rfeCollection", MemorialProgress.Original);
        Scribe_Collections.Look(ref catalog, "rfeCatalog", LookMode.Value);
        Scribe_Collections.Look(ref created, "rfeCreated", LookMode.Value);
        // Refresh older labels and tooltips in the current language, keeping the original count.
        if (Scribe.mode == LoadSaveMode.PostLoadInit && !catalog.NullOrEmpty() && !created.NullOrEmpty() &&
            ProjectRimFactory_ModComponent.availableSpecialSculptures.Find(d => d.id == created[^1]) is { } design)
        {
            Label = "RFE.Collection.Legendary".Translate();
            Text = Message(design, new MemorialProgress(catalog, created, collectionId));
        }
    }

    public override void OpenLetter()
    {
        // The text remains readable even if a future release retires this design.
        if (catalog.NullOrEmpty() || created.NullOrEmpty() ||
            !ProjectRimFactory_ModComponent.availableSpecialSculptures.Exists(d => d.id == created[^1]))
        {
            base.OpenLetter();
            return;
        }
        Find.WindowStack.Add(new MemorialWindow(new MemorialProgress(catalog, created, collectionId), this));
    }
}

[HarmonyPatch(typeof(QualityUtility), nameof(QualityUtility.SendCraftNotification))]
internal static class CraftNotification
{
    private static bool Prefix(Thing thing, Pawn worker)
    {
        if (worker == null) return true;
        // Only replace letters from the actual machine running this recipe.
        if (Building_ProgrammableAssembler.ProducingFor(worker) is Building_Assembler_Learning { SummarizeQuality: true }
            && thing.TryGetQuality(out var grade) && grade is QualityCategory.Masterwork or QualityCategory.Legendary)
            return false;

        if (SpecialSculpture.For(thing) is not { } design ||
            !thing.TryGetQuality(out var quality) || quality != QualityCategory.Legendary)
            return true;

        MemorialLetter.Send(thing, design);
        return false;
    }
}
