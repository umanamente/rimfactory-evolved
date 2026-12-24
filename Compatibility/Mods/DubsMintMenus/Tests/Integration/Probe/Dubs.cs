using HarmonyLib;
using RimWorld;
using Verse;

public sealed partial class CompatibilityProbe
{
    private void Dubs()
    {
        var dbA=Place("PRF_RecipeDatabase",-9,0);
        var dbB=Place("PRF_RecipeDatabase",15,0);
        var a=Place("PRF_TypeOneAssembler_I",-12,0);
        var b=Place("PRF_TypeOneAssembler_I",12,0);
        var ordinary=Place("TableStonecutter",-9,-3);
        Place("TableStonecutter",15,-3);
        var granite=DefDatabase<RecipeDef>.GetNamed("Make_StoneBlocksGranite");
        var marble=DefDatabase<RecipeDef>.GetNamed("Make_StoneBlocksMarble");
        var normalMenu=AccessTools.TypeByName("ProjectRimFactory.Common.HarmonyPatches.Patch_ITab_Bills_FillTab").GetMethod("GetAllRecipes");
        var dubsMenu=AccessTools.TypeByName("DubsMintMenus.Patch_BillStack_DoListing")?.GetMethod("GetBills");
        Report($"available granite={granite.AvailableNow} marble={marble.AvailableNow} dubs={dubsMenu != null}");
        void Queue(Thing holder, RecipeDef recipe)
            => ((List<RecipeDef>)holder.GetType().GetProperty("QueuedRecipes").GetValue(holder)).Add(recipe);
        Queue(dbA,granite);
        Queue(dbB,marble);
        Advance(2200);
        bool matched=true;
        void Compare(Thing table, string phase, params RecipeDef[] required)
        {
            var vanilla=((IEnumerable<RecipeDef>)normalMenu.Invoke(null,[table])).Where(r=>r.AvailableNow && r.AvailableOnNow(table,null)).ToArray();
            if(required.Length>0) Check(required.All(vanilla.Contains),phase+" imported recipe available");
            var other=dubsMenu==null ? vanilla : ((IEnumerable<RecipeDef>)dubsMenu.Invoke(null,[table])).ToArray();
            bool same=vanilla.ToHashSet().SetEquals(other) && vanilla.Length==other.Length;
            Report($"{phase} {table.def.defName} native={string.Join(",",vanilla.Select(r=>r.defName))} Dubs={string.Join(",",other.Select(r=>r.defName))} match={same}");
            matched &= same;
        }
        Compare(a,"learned A",granite); Compare(b,"learned B",marble); Compare(ordinary,"ordinary");
        Queue(dbA,marble);
        Advance(2200);
        Compare(a,"second learned A",granite,marble); Compare(b,"unchanged B",marble);
        dbA.DeSpawn();
        Advance(100);
        Compare(a,"provider removed A"); Compare(b,"provider removed B",marble);
        Check(matched,"Dubs bill menu matches instance-specific native recipes");
    }
}
