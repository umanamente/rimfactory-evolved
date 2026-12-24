using RimWorld;
using Verse;
using static RimFactoryEvolved.CoreProvider;

namespace RimFactoryEvolved.Conflict;

public sealed class ConflictMod : Mod
{
    public ConflictMod(ModContentPack content) : base(content)
    {
        static bool Active(string id) => ModLister.GetActiveModWithIdentifier(id, ignorePostfix: true) != null;
        bool revived = Active(Revived);
        bool lite = Active(Lite);
        if (!Active(Evolved) || !(revived || lite))
            return;

        string active = revived && lite ? $"{Revived}, {Lite}" : revived ? Revived : Lite;
        Log.Warning($"[{Evolved}] Conflict mode on RimWorld {VersionControl.CurrentVersionStringWithRev}. " +
                    $"Also active: {active}. Evolved gameplay is disabled.");

        // Data loading is asynchronous. Put the dialog behind the queued interface initialization.
        LongEventHandler.ExecuteWhenFinished(() => LongEventHandler.QueueLongEvent(() =>
        {
            if (Find.WindowStack != null && LanguageDatabase.activeLanguage != null)
                Find.WindowStack.Add(new ConflictWindow(revived, lite));
        }, null, false, null));
    }
}
