using RimWorld;
using ProjectRimFactory.AnimalStation;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.AutoMachineTool
{
    public class SlaughterSettings : IExposable
    {
        public SlaughterSettings()
        {
            doSlaughter = false;
            hasBonds = false;
            pregnancy = false;
            trained = false;

            keepNoneAdultCount = 10;
            keepNoneYoungCount = 10;

            keepMaleAdultCount = 10;
            keepMaleYoungCount = 10;
            keepFemaleAdultCount = 10;
            keepFemaleYoungCount = 10;
        }

        public ThingDef def;
        public bool doSlaughter;
        public bool hasBonds;
        public bool pregnancy;
        public bool trained;


        public int keepNoneYoungCount;
        public int keepNoneAdultCount;

        public int keepMaleAdultCount;
        public int keepMaleYoungCount;
        public int keepFemaleAdultCount;
        public int keepFemaleYoungCount;

        public void ExposeData()
        {
            Scribe_Values.Look<bool>(ref doSlaughter, "doSlaughter", false);
            Scribe_Values.Look<bool>(ref hasBonds, "hasBonds", false);
            Scribe_Values.Look<bool>(ref pregnancy, "pregnancy", false);
            Scribe_Values.Look<bool>(ref trained, "trained", false);

            Scribe_Values.Look<int>(ref keepMaleAdultCount, "keepMaleAdultCount", 10);
            Scribe_Values.Look<int>(ref keepMaleYoungCount, "keepMaleYoungCount", 10);
            Scribe_Values.Look<int>(ref keepFemaleAdultCount, "keepFemaleAdultCount", 10);
            Scribe_Values.Look<int>(ref keepFemaleYoungCount, "keepFemaleYoungCount", 10);

            Scribe_Values.Look<int>(ref keepNoneYoungCount, "keepNoneYoungCount", 10);
            Scribe_Values.Look<int>(ref keepNoneAdultCount, "keepNoneAdultCount", 10);

            Scribe_Defs.Look<ThingDef>(ref def, "def");
        }

        internal SlaughterSettings Snapshot() => (SlaughterSettings)MemberwiseClone();

        public int KeepCount(Gender gender, bool adult)
        {
            switch (gender)
            {
                case Gender.Male when adult:
                    return keepMaleAdultCount;
                case Gender.Male:
                    return keepMaleYoungCount;
                case Gender.Female when adult:
                    return keepFemaleAdultCount;
                case Gender.Female:
                    return keepFemaleYoungCount;
                default:
                {
                    return adult ? keepNoneAdultCount : keepNoneYoungCount;
                }
            }
        }
    }

    interface ISlaughterhouse
    {
        Dictionary<ThingDef, SlaughterSettings> Settings { get; }
    }

    public class ITab_Slaughterhouse : ITab
    {

        ISlaughterhouse slaughterhouse => SelThing as ISlaughterhouse;

        public Dictionary<ThingDef, SlaughterSettings> Settings => slaughterhouse.Settings;

        public ITab_Slaughterhouse()
        {
            labelKey = "PRFSlaughterhouseTab";
        }

        //Needs to be in sync with winSize.x
        private static readonly float[] ColumnWidth = { .22f, .224f,
            .053f, .053f, .053f, .053f,
            .086f, .086f, .086f, .086f };

        private Func<float, Rect> CutLeftFunc(Rect rect)
        {
            var curX = 0f;
            return (pct) =>
            {
                var r = new Rect(curX, rect.y, rect.width * pct, rect.height);
                curX += rect.width * pct;
                return r;
            };
        }

        private static readonly TipSignal SlaughterTip = new("PRF.AutoMachineTool.Slaughterhouse.Setting.DoSlaughterTip".Translate());
        private static readonly TipSignal HasBondsTip = new("PRF.AutoMachineTool.Slaughterhouse.Setting.BondsTip".Translate());
        private static readonly TipSignal PregnancyTip = new("PRF.AutoMachineTool.Slaughterhouse.Setting.PregnancyTip".Translate());
        private static readonly TipSignal TrainedTip = new("PRF.AutoMachineTool.Slaughterhouse.Setting.TrainedTip".Translate());

        private static readonly TipSignal KeepMaleChildCountTip = new("PRF.AutoMachineTool.Slaughterhouse.Setting.KeepCountTip".Translate("PRF.AutoMachineTool.Male".Translate(), "PRF.AutoMachineTool.Young".Translate()));
        private static readonly TipSignal KeepFemaleChildCountTip = new("PRF.AutoMachineTool.Slaughterhouse.Setting.KeepCountTip".Translate("PRF.AutoMachineTool.Female".Translate(), "PRF.AutoMachineTool.Young".Translate()));
        private static readonly TipSignal KeepMaleAdultCountTip = new("PRF.AutoMachineTool.Slaughterhouse.Setting.KeepCountTip".Translate("PRF.AutoMachineTool.Male".Translate(), "PRF.AutoMachineTool.Adult".Translate()));
        private static readonly TipSignal KeepFemaleAdultCountTip = new("PRF.AutoMachineTool.Slaughterhouse.Setting.KeepCountTip".Translate("PRF.AutoMachineTool.Female".Translate(), "PRF.AutoMachineTool.Adult".Translate()));

        private static readonly TipSignal KeepNoneAdultCountTip = new("PRF.AutoMachineTool.Slaughterhouse.Setting.KeepCountTip".Translate("PRF.AutoMachineTool.None".Translate(), "PRF.AutoMachineTool.Adult".Translate()));
        private static readonly TipSignal KeepNoneChildCountTip = new("PRF.AutoMachineTool.Slaughterhouse.Setting.KeepCountTip".Translate("PRF.AutoMachineTool.None".Translate(), "PRF.AutoMachineTool.Young".Translate()));

        private Vector2 scrollPosition;
        private static Vector2 sscrollPosition;
        private readonly string description = "PRF.AutoMachineTool.Slaughterhouse.Setting.Description".Translate();

        private static IEnumerable<Pawn> Animals => Find.CurrentMap.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer)
            .Where(p => p.RaceProps.Animal && p.RaceProps.IsFlesh && p.SpawnedOrAnyParentSpawned);


        private Vector2 winSize = new Vector2(718, 400f);

        private void DrawEffect(Rect rect, SlaughterEffect effects)
        {
            if (effects == SlaughterEffect.None) return;
            bool armored = SelThing is Building_ArmoredSlaughterhouse;
            bool uncertain = (effects & SlaughterEffect.Unknown) != 0;
            bool explosion = (effects & (SlaughterEffect.Blast | SlaughterEffect.ChanceBlast)) != 0;
            bool gas = (effects & SlaughterEffect.Gas) != 0;
            string key = uncertain ? "Unknown" :
                (effects & SlaughterEffect.Blast) != 0 ? "Blast" : explosion ? "ChanceBlast" :
                gas ? "Gas" : (effects & SlaughterEffect.Splits) != 0 ? "Splits" :
                (effects & SlaughterEffect.NoBody) != 0 ? "NoBody" : "Drops";
            var color = uncertain || (!armored && (explosion || gas)) || (effects & SlaughterEffect.NoBody) != 0
                ? new Color(1f, .71f, .36f) : new Color(.57f, .86f, .79f);
            Widgets.Label(rect, ("RFE.Slaughter." + key).Translate().Colorize(color));
            if (!Mouse.IsOver(rect)) return;
            var tips = new List<string>();
            void Add(string suffix) => tips.Add(("RFE.Slaughter." + suffix).Translate());
            if (uncertain) Add("UnknownTip");
            if (explosion) Add(armored ? "Contained" : "Exposed");
            if (gas) Add(armored ? "GasInside" : "GasOutside");
            if ((effects & SlaughterEffect.Drops) != 0) Add("DropsTip");
            if ((effects & SlaughterEffect.Splits) != 0) Add("SplitsTip");
            if ((effects & SlaughterEffect.NoBody) != 0) Add("NoBodyTip");
            TooltipHandler.TipRegion(rect, string.Join("\n", tips));
        }

        protected override void UpdateSize()
        {
            winSize.y = 20 + 40 + 20 + 20 + 24 + Animals.Select(p => p.def).Distinct().Count() * 36;

            //Limit max hight to 400
            winSize.y = Mathf.Min(winSize.y, 400f);

            size = winSize;
            base.UpdateSize();
        }

        protected override void FillTab()
        {
            var list = new Listing_Standard();
            var inRect = new Rect(0f, 0f, winSize.x, winSize.y).ContractedBy(10f);
            list.Begin(inRect);

            //Get the Variable from the Static - This is needed as you cant pass a static by ref (& by ref is requere in this case)
            scrollPosition = sscrollPosition;

            //Add header Discription for this settings Section
            var rect = list.GetRect(40f);
            Widgets.Label(rect, description);

            //Need to fix that as step one
            var maxPossibleY = (winSize.y + (int)list.CurHeight) + 20;
            maxPossibleY = Mathf.Min(maxPossibleY, inRect.height);

            var outRect = new Rect(0f, list.CurHeight, winSize.x, maxPossibleY).ContractedBy(10f);
            // Log.Message("ITab_Settings_Additional_y + (int)list.CurHeight: " + (ITab_Settings_Additional_y + (int)list.CurHeight) + " - parrent_rect.height: " + parrent_rect.height + " - list.CurHeight" + list.CurHeight);

            var headerRect = list.GetRect(24f);
            headerRect.width -= 30f;

            var cutLeftHeader = CutLeftFunc(headerRect);

            var colIndex = 0;
            var col = cutLeftHeader(ColumnWidth[colIndex++]);
            Widgets.Label(col, "PRF.AutoMachineTool.RaceName".Translate());

            col = cutLeftHeader(ColumnWidth[colIndex++]);
            Widgets.Label(col, "RFE.Slaughter.Effect".Translate());

            col = cutLeftHeader(ColumnWidth[colIndex++]);
            GUI.DrawTexture(col.LeftPartPixels(24f), RS.SlaughterIcon);
            TooltipHandler.TipRegion(col, SlaughterTip);

            col = cutLeftHeader(ColumnWidth[colIndex++]);
            GUI.DrawTexture(col.LeftPartPixels(24f), RS.BondIcon);
            TooltipHandler.TipRegion(col, HasBondsTip);

            col = cutLeftHeader(ColumnWidth[colIndex++]);
            GUI.DrawTexture(col.LeftPartPixels(24f), RS.PregnantIcon);
            TooltipHandler.TipRegion(col, PregnancyTip);

            col = cutLeftHeader(ColumnWidth[colIndex++]);
            GUI.DrawTexture(col.LeftPartPixels(24f), RS.TrainedIcon);
            TooltipHandler.TipRegion(col, TrainedTip);

            col = cutLeftHeader(ColumnWidth[colIndex++]);
            GUI.DrawTexture(col.LeftPartPixels(24f), RS.MaleIcon);
            GUI.DrawTexture(col.LeftPartPixels(48f).RightPartPixels(24f), RS.YoungIcon);
            TooltipHandler.TipRegion(col, KeepMaleChildCountTip);

            col = cutLeftHeader(ColumnWidth[colIndex++]);
            GUI.DrawTexture(col.LeftPartPixels(24f), RS.FemaleIcon);
            GUI.DrawTexture(col.LeftPartPixels(48f).RightPartPixels(24f), RS.YoungIcon);
            TooltipHandler.TipRegion(col, KeepFemaleChildCountTip);

            col = cutLeftHeader(ColumnWidth[colIndex++]);
            GUI.DrawTexture(col.LeftPartPixels(24f), RS.MaleIcon);
            GUI.DrawTexture(col.LeftPartPixels(48f).RightPartPixels(24f), RS.AdultIcon);
            TooltipHandler.TipRegion(col, KeepMaleAdultCountTip);

            col = cutLeftHeader(ColumnWidth[colIndex++]);
            GUI.DrawTexture(col.LeftPartPixels(24f), RS.FemaleIcon);
            GUI.DrawTexture(col.LeftPartPixels(48f).RightPartPixels(24f), RS.AdultIcon);
            TooltipHandler.TipRegion(col, KeepFemaleAdultCountTip);

            var scrollOutRect = list.GetRect(outRect.height - list.CurHeight);

            // A temporary condition on just one animal can make this species risky.
            var groups = Animals.GroupBy(p => p.def).ToList();
            var scrollViewRect = new Rect(scrollOutRect.x, 0, scrollOutRect.width - 30f, groups.Count * 36f);

            var innerlist = new Listing_Standard();
            Widgets.BeginScrollView(scrollOutRect, ref scrollPosition, scrollViewRect);
            innerlist.Begin(scrollViewRect);

            groups.ForEach(group =>
            {
                var d = group.Key;
                innerlist.GapLine();
                var rowRect = innerlist.GetRect(24f);

                SlaughterSettings s = null;
                Settings.TryGetValue(d, out s);
                if (s == null)
                {
                    s = new SlaughterSettings();
                    s.def = d;
                    Settings[d] = s;
                }
                var cutLeft = CutLeftFunc(rowRect);

                colIndex = 0;
                col = cutLeft(ColumnWidth[colIndex++]);
                Widgets.Label(col, s.def.label.Truncate(col.width - 4));
                TooltipHandler.TipRegion(col, s.def.LabelCap);

                var effects = SlaughterEffect.None;
                foreach (var animal in group) effects |= SlaughterEffects.Predict(animal);
                col = cutLeft(ColumnWidth[colIndex++]);
                DrawEffect(col, effects);

                col = cutLeft(ColumnWidth[colIndex++]);
                bool enabled = s.doSlaughter;
                Widgets.Checkbox(col.position, ref s.doSlaughter);
                if (!enabled && s.doSlaughter && (effects & SlaughterEffect.Unknown) != 0)
                    (SelThing as Building_Slaughterhouse)?.WarnUnknown(d);
                TooltipHandler.TipRegion(col, SlaughterTip);

                col = cutLeft(ColumnWidth[colIndex++]);
                Widgets.Checkbox(col.position, ref s.hasBonds, disabled: !s.doSlaughter);
                TooltipHandler.TipRegion(col, HasBondsTip);

                col = cutLeft(ColumnWidth[colIndex++]);
                Widgets.Checkbox(col.position, ref s.pregnancy, disabled: !s.doSlaughter);
                TooltipHandler.TipRegion(col, PregnancyTip);

                col = cutLeft(ColumnWidth[colIndex++]);
                Widgets.Checkbox(col.position, ref s.trained, disabled: !s.doSlaughter);
                TooltipHandler.TipRegion(col, TrainedTip);

                if (s.def.race.hasGenders)
                {
                    col = cutLeft(ColumnWidth[colIndex++]);
                    var buf1 = s.keepMaleYoungCount.ToString();
                    Widgets.TextFieldNumeric(col, ref s.keepMaleYoungCount, ref buf1, 0, 1000);
                    TooltipHandler.TipRegion(col, KeepMaleChildCountTip);

                    col = cutLeft(ColumnWidth[colIndex++]);
                    var buf2 = s.keepFemaleYoungCount.ToString();
                    Widgets.TextFieldNumeric(col, ref s.keepFemaleYoungCount, ref buf2, 0, 1000);
                    TooltipHandler.TipRegion(col, KeepFemaleChildCountTip);

                    col = cutLeft(ColumnWidth[colIndex++]);
                    var buf3 = s.keepMaleAdultCount.ToString();
                    Widgets.TextFieldNumeric(col, ref s.keepMaleAdultCount, ref buf3, 0, 1000);
                    TooltipHandler.TipRegion(col, KeepMaleAdultCountTip);

                    col = cutLeft(ColumnWidth[colIndex++]);
                    var buf4 = s.keepFemaleAdultCount.ToString();
                    Widgets.TextFieldNumeric(col, ref s.keepFemaleAdultCount, ref buf4, 0, 1000);
                    TooltipHandler.TipRegion(col, KeepFemaleAdultCountTip);
                }
                else
                {
                    col = cutLeft(ColumnWidth[colIndex++] * 2);
                    var buf1 = s.keepNoneYoungCount.ToString();
                    Widgets.TextFieldNumeric(col, ref s.keepNoneYoungCount, ref buf1, 0, 1000);
                    TooltipHandler.TipRegion(col, KeepNoneChildCountTip);


                    col = cutLeft(ColumnWidth[colIndex++] * 2);
                    var buf3 = s.keepNoneAdultCount.ToString();
                    Widgets.TextFieldNumeric(col, ref s.keepNoneAdultCount, ref buf3, 0, 1000);
                    TooltipHandler.TipRegion(col, KeepNoneAdultCountTip);

                    colIndex += 2;
                }

            });
            Widgets.EndScrollView();
            innerlist.End();
            //Update the static variable to keep the data
            sscrollPosition = scrollPosition;
            list.End();

        }
    }
}
