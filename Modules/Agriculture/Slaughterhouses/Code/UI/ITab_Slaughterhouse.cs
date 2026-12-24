using RimWorld;
using ProjectRimFactory.AnimalStation;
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

        /// <summary>Follow the auto-slaughter window of the game instead of <see cref="Settings"/>.</summary>
        bool UseColonyRules { get; set; }
    }

    public class ITab_Slaughterhouse : ITab
    {
        private const float Width = 920f, MaxHeight = 400f, Margin = 10f, ScrollBar = 16f;
        private const float TabsHeight = 34f, NoteHeight = 46f, HeaderHeight = 44f, RowHeight = 36f;
        private const float NameWidth = 168f, EffectWidth = 142f;
        private const float NoticeSeconds = 5f;

        private static readonly Color ColonyFill = new Color32(0x13, 0x2c, 0x42, 0xff);
        private static readonly Color ColonyBorder = new Color32(0x5f, 0x9f, 0xca, 0xff);
        private static readonly Color OwnBorder = new Color32(0x6b, 0x73, 0x79, 0xff);
        private static readonly Color IdleTab = new Color32(0x1f, 0x23, 0x27, 0xff);
        private static readonly Color RowLine = new(1f, 1f, 1f, .2f);
        private static readonly Color Muted = new(.73f, .76f, .78f);
        private static readonly Color Warning = new(1f, .71f, .36f);
        private static readonly Color Safe = new(.57f, .86f, .79f);
        private static readonly Color Notice = new(1f, .83f, .36f);

        private static readonly TipSignal SlaughterTip = new("PRF.AutoMachineTool.Slaughterhouse.Setting.DoSlaughterTip".Translate());
        private static readonly TipSignal HasBondsTip = new("PRF.AutoMachineTool.Slaughterhouse.Setting.BondsTip".Translate());
        private static readonly TipSignal PregnancyTip = new("PRF.AutoMachineTool.Slaughterhouse.Setting.PregnancyTip".Translate());
        private static readonly TipSignal TrainedTip = new("PRF.AutoMachineTool.Slaughterhouse.Setting.TrainedTip".Translate());

        private static Vector2 scrollPosition;
        private float noticeUntil;
        private readonly Dictionary<ThingDef, HerdCount> herds = new();
        private List<HerdCount> rows = [];
        private int countedFrame = -1;

        private ISlaughterhouse Slaughterhouse => SelThing as ISlaughterhouse;
        public Dictionary<ThingDef, SlaughterSettings> Settings => Slaughterhouse.Settings;
        private bool Colony => Slaughterhouse.UseColonyRules;

        public ITab_Slaughterhouse()
        {
            labelKey = "PRFSlaughterhouseTab";
        }

        private static string KeepTip(string sex, string age) => "PRF.AutoMachineTool.Slaughterhouse.Setting.KeepCountTip"
            .Translate(("PRF.AutoMachineTool." + sex).Translate(), ("PRF.AutoMachineTool." + age).Translate());

        private void Count()
        {
            if (countedFrame == Time.frameCount) return;
            countedFrame = Time.frameCount;
            herds.Clear();
            var configs = Colony ? SelThing.Map.autoSlaughterManager.configs : null;
            foreach (var animal in SelThing.Map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer))
            {
                if (!animal.RaceProps.Animal || !animal.RaceProps.IsFlesh) continue;
                if (!herds.TryGetValue(animal.def, out var herd)) herds.Add(animal.def, herd = new HerdCount(animal.def));
                // A temporary condition on just one animal can make this species risky.
                herd.Effects |= SlaughterEffects.Predict(animal);
                if (configs == null) herd.Add(animal);
                else if (Rules(configs, animal.def) is { } rules) herd.Add(animal, rules);
            }
            rows = herds.Values.OrderBy(h => h.Kind.label).ToList();
        }

        private static AutoSlaughterConfig Rules(List<AutoSlaughterConfig> configs, ThingDef kind)
        {
            foreach (var config in configs)
                if (config.animal == kind) return config;
            return null;
        }

        protected override void UpdateSize()
        {
            Count();
            float height = 2 * Margin + TabsHeight + NoteHeight + HeaderHeight + rows.Count * RowHeight;
            size = new Vector2(Width, Mathf.Min(height, MaxHeight));
            base.UpdateSize();
        }

        public override void OnOpen()
        {
            base.OnOpen();
            noticeUntil = 0;
        }

        protected override void FillTab()
        {
            Count();
            var window = new Rect(0, 0, size.x, size.y);
            // The game has already drawn its own background, which suits the machine's rules.
            if (Colony) Widgets.DrawBoxSolidWithOutline(window, ColonyFill, ColonyBorder);

            float tabWidth = (Width - 32f) / 2f;
            DrawModeTab(new Rect(0, 0, tabWidth, TabsHeight), true, "RFE.Slaughter.ColonyRules");
            DrawModeTab(new Rect(tabWidth, 0, tabWidth, TabsHeight), false, "RFE.Slaughter.OwnRules");
            // The fill above covers the cross of the window.
            if (Widgets.CloseButtonFor(window)) CloseTab();

            var content = new Rect(Margin, TabsHeight + 6f, Width - 2 * Margin, size.y - TabsHeight - Margin - 6f);
            DrawNote(new Rect(content.x, content.y, content.width, NoteHeight - 6f));
            var table = new Rect(content.x, content.y + NoteHeight - 6f, content.width - ScrollBar, HeaderHeight);
            DrawHeader(table);

            var view = new Rect(0, 0, table.width, rows.Count * RowHeight);
            Widgets.BeginScrollView(new Rect(content.x, table.yMax, content.width, content.yMax - table.yMax), ref scrollPosition, view);
            for (int i = 0; i < rows.Count; i++)
            {
                var row = new Rect(0, i * RowHeight, view.width, RowHeight);
                GUI.color = RowLine;
                Widgets.DrawLineHorizontal(row.x, row.y, row.width);
                GUI.color = Color.white;
                DrawRow(row, rows[i]);
            }
            Widgets.EndScrollView();
            GUI.color = Color.white;
            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.UpperLeft;
        }

        private void DrawModeTab(Rect rect, bool colony, string key)
        {
            bool active = Colony == colony;
            var fill = !active ? IdleTab : colony ? ColonyFill : Widgets.WindowBGFillColor;
            Widgets.DrawBoxSolidWithOutline(rect, fill, colony && active ? ColonyBorder : OwnBorder);
            // An open tab continues into the panel below it.
            if (active) Widgets.DrawBoxSolid(new Rect(rect.x + 1, rect.yMax - 1, rect.width - 2, 1), fill);
            else Widgets.DrawHighlightIfMouseover(rect);

            string label = key.Translate();
            float width = Mathf.Min(Text.CalcSize(label).x + 32f, rect.width - 12f);
            var radio = new Vector2(rect.center.x - width / 2f, rect.center.y - 12f);
            bool picked = Widgets.RadioButton(radio, active);
            Text.Anchor = TextAnchor.MiddleLeft;
            GUI.color = active ? Color.white : Muted;
            Widgets.Label(new Rect(radio.x + 32f, rect.y, width - 32f, rect.height), label.Truncate(width - 32f));
            GUI.color = Color.white;
            Text.Anchor = TextAnchor.UpperLeft;
            if (!picked && !Widgets.ButtonInvisible(rect) || active) return;
            Slaughterhouse.UseColonyRules = colony;
            noticeUntil = 0;
            countedFrame = -1;
        }

        private void DrawNote(Rect rect)
        {
            string note = "RFE.Slaughter.OwnNote".Translate();
            bool notice = false;
            if (Colony)
            {
                string edit = "RFE.Slaughter.EditColony".Translate();
                notice = Time.realtimeSinceStartup < noticeUntil;
                note = notice ? "RFE.Slaughter.ViewOnly".Translate(edit) : "RFE.Slaughter.ColonyNote".Translate();
                float width = Text.CalcSize(edit).x + 32f;
                var button = new Rect(rect.xMax - width, rect.y + 3f, width, 32f);
                if (notice) Widgets.DrawBoxSolid(button.ExpandedBy(3f), Notice);
                if (Widgets.ButtonText(button, edit))
                {
                    noticeUntil = 0;
                    Find.WindowStack.Add(new Dialog_AutoSlaughter(SelThing.Map));
                }
                rect.width -= width + 14f;
            }
            Text.Anchor = TextAnchor.MiddleLeft;
            GUI.color = notice ? Notice : Muted;
            Widgets.Label(rect, note);
            GUI.color = Color.white;
            Text.Anchor = TextAnchor.UpperLeft;
        }

        // The cells of a line from left to right. Both modes share the first two and the last four.
        private struct Cells(Rect row, bool colony)
        {
            private float x = row.x;
            internal readonly float Total = colony ? 100f : 66f, Check = colony ? 58f : 48f;
            internal float Count => (row.width - NameWidth - EffectWidth - (colony ? 100f + 2 * 58f : 66f + 36f + 3 * 48f)) / 4f;

            internal Rect Next(float width)
            {
                var cell = new Rect(x, row.y, width, row.height);
                x += width;
                return cell;
            }
        }

        private void DrawHeader(Rect rect)
        {
            var cells = new Cells(rect, Colony);
            string limits = (Colony ? "RFE.Slaughter.NowMax" : "RFE.Slaughter.NowKeep").Translate();
            Caption(cells.Next(NameWidth), "PRF.AutoMachineTool.RaceName".Translate(), null);
            Caption(cells.Next(EffectWidth), "RFE.Slaughter.Effect".Translate(), null);
            Caption(cells.Next(cells.Total), "RFE.Slaughter.Total".Translate(), Colony ? limits : "RFE.Slaughter.Now".Translate());
            if (!Colony) Icon(cells.Next(36f), RS.SlaughterIcon, SlaughterTip);
            Icon(cells.Next(cells.Check), RS.BondIcon, HasBondsTip);
            Icon(cells.Next(cells.Check), RS.PregnantIcon, PregnancyTip);
            if (!Colony) Icon(cells.Next(cells.Check), RS.TrainedIcon, TrainedTip);
            Group(RS.MaleIcon, RS.YoungIcon);
            Group(RS.FemaleIcon, RS.YoungIcon);
            Group(RS.MaleIcon, RS.AdultIcon);
            Group(RS.FemaleIcon, RS.AdultIcon);

            void Group(Texture2D sex, Texture2D age)
            {
                var cell = cells.Next(cells.Count);
                GUI.DrawTexture(new Rect(cell.x, cell.y + 2f, 22f, 22f), sex);
                GUI.DrawTexture(new Rect(cell.x + 24f, cell.y + 2f, 22f, 22f), age);
                Small(cell, limits);
            }

            static void Icon(Rect cell, Texture2D icon, TipSignal tip)
            {
                GUI.DrawTexture(new Rect(cell.x, cell.y + 8f, 24f, 24f), icon);
                TooltipHandler.TipRegion(cell, tip);
            }

            static void Caption(Rect cell, string text, string below)
            {
                Widgets.Label(new Rect(cell.x, below == null ? cell.y + 14f : cell.y + 1f, cell.width, 24f), text.Truncate(cell.width - 4f));
                if (below != null) Small(cell, below);
            }

            static void Small(Rect cell, string text)
            {
                Text.Font = GameFont.Tiny;
                GUI.color = Muted;
                Widgets.Label(new Rect(cell.x, cell.y + 24f, cell.width, 18f), text.Truncate(cell.width - 2f));
                GUI.color = Color.white;
                Text.Font = GameFont.Small;
            }
        }

        private void DrawRow(Rect row, HerdCount herd)
        {
            var cells = new Cells(row, Colony);
            var name = cells.Next(NameWidth);
            Widgets.DefIcon(new Rect(name.x, name.y + 3f, 30f, 30f), herd.Kind);
            Text.Anchor = TextAnchor.MiddleLeft;
            var label = new Rect(name.x + 36f, name.y, name.width - 40f, name.height);
            Widgets.Label(label, herd.Kind.label.Truncate(label.width));
            TooltipHandler.TipRegion(name, herd.Kind.LabelCap);
            DrawEffect(cells.Next(EffectWidth), herd.Effects);
            if (Colony) DrawColonyRules(cells, herd);
            else DrawOwnRules(cells, herd);
            Text.Anchor = TextAnchor.UpperLeft;
        }

        private void DrawColonyRules(Cells cells, HerdCount herd)
        {
            var rules = Rules(SelThing.Map.autoSlaughterManager.configs, herd.Kind);
            if (rules == null) return;
            var total = cells.Next(cells.Total);
            Limit(total, herd.Total, rules.maxTotal);
            Mark(cells.Next(cells.Check), rules.allowSlaughterBonded, herd.Bonded, HasBondsTip);
            Mark(cells.Next(cells.Check), rules.allowSlaughterPregnant, herd.Pregnant, PregnancyTip);
            // The game limits kinds without sexes only by their total.
            bool sexes = herd.Kind.race.hasGenders;
            var last = cells.Next(cells.Count);
            if (sexes) Limit(last, herd.MaleYoung, rules.maxMalesYoung);
            last = cells.Next(cells.Count);
            if (sexes) Limit(last, herd.FemaleYoung, rules.maxFemalesYoung);
            last = cells.Next(cells.Count);
            if (sexes) Limit(last, herd.MaleAdult, rules.maxMales);
            last = cells.Next(cells.Count);
            if (sexes) Limit(last, herd.FemaleAdult, rules.maxFemales);

            // The marks look like the check boxes of the other mode, so explain where to change them.
            var values = new Rect(total.x, total.y, last.xMax - total.x, total.height);
            if (Widgets.ButtonInvisible(values, doMouseoverSound: false))
                noticeUntil = Time.realtimeSinceStartup + NoticeSeconds;

            static void Mark(Rect cell, bool allowed, int now, TipSignal tip)
            {
                Widgets.CheckboxDraw(cell.x, cell.y + 6f, allowed, false);
                Protected(cell, now);
                TooltipHandler.TipRegion(cell, tip);
            }

            static void Limit(Rect cell, int now, int max)
            {
                bool limited = max != AutoSlaughterConfig.NoLimit;
                Number(cell, now, limited && now > max);
                Widgets.Label(new Rect(cell.x + 40f, cell.y, cell.width - 40f, cell.height), limited ? max.ToString() : "∞");
            }
        }

        private void DrawOwnRules(Cells cells, HerdCount herd)
        {
            var kind = herd.Kind;
            if (!Settings.TryGetValue(kind, out var s) || s == null) Settings[kind] = s = new SlaughterSettings { def = kind };
            Widgets.Label(cells.Next(cells.Total), herd.Total.ToString());

            var cell = cells.Next(36f);
            bool enabled = s.doSlaughter;
            Widgets.Checkbox(new Vector2(cell.x, cell.y + 6f), ref s.doSlaughter);
            if (!enabled && s.doSlaughter && (herd.Effects & SlaughterEffect.Unknown) != 0)
                (SelThing as Building_Slaughterhouse)?.WarnUnknown(kind);
            TooltipHandler.TipRegion(cell, SlaughterTip);
            Allow(ref s.hasBonds, herd.Bonded, HasBondsTip);
            Allow(ref s.pregnancy, herd.Pregnant, PregnancyTip);
            Allow(ref s.trained, herd.Trained, TrainedTip);

            if (kind.race.hasGenders)
            {
                Keep(1, herd.MaleYoung, ref s.keepMaleYoungCount, "Male", "Young");
                Keep(1, herd.FemaleYoung, ref s.keepFemaleYoungCount, "Female", "Young");
                Keep(1, herd.MaleAdult, ref s.keepMaleAdultCount, "Male", "Adult");
                Keep(1, herd.FemaleAdult, ref s.keepFemaleAdultCount, "Female", "Adult");
            }
            else
            {
                Keep(2, herd.NoneYoung, ref s.keepNoneYoungCount, "None", "Young");
                Keep(2, herd.NoneAdult, ref s.keepNoneAdultCount, "None", "Adult");
            }

            void Allow(ref bool value, int now, TipSignal tip)
            {
                var box = cells.Next(cells.Check);
                Widgets.Checkbox(new Vector2(box.x, box.y + 6f), ref value, disabled: !s.doSlaughter);
                Protected(box, now);
                TooltipHandler.TipRegion(box, tip);
            }

            void Keep(int span, int now, ref int keep, string sex, string age)
            {
                var box = cells.Next(cells.Count * span);
                Number(box, now, s.doSlaughter && now > keep);
                string buffer = keep.ToString();
                Widgets.TextFieldNumeric(new Rect(box.x + 40f, box.y + 5f, box.width - 46f, 26f), ref keep, ref buffer, 0, 1000);
                TooltipHandler.TipRegion(box, () => KeepTip(sex, age), Gen.HashCombineInt(kind.shortHash, (sex + age).GetHashCode()));
            }
        }

        private static void Protected(Rect cell, int now)
        {
            Text.Font = GameFont.Tiny;
            GUI.color = Muted;
            Widgets.Label(new Rect(cell.x + 27f, cell.y, cell.width - 27f, cell.height), now.ToString());
            GUI.color = Color.white;
            Text.Font = GameFont.Small;
        }

        private static void Number(Rect cell, int now, bool over)
        {
            Text.Anchor = TextAnchor.MiddleRight;
            if (over) GUI.color = Warning;
            Widgets.Label(new Rect(cell.x, cell.y, 26f, cell.height), now.ToString());
            GUI.color = Muted;
            Text.Anchor = TextAnchor.MiddleCenter;
            Widgets.Label(new Rect(cell.x + 27f, cell.y, 11f, cell.height), "/");
            GUI.color = Color.white;
            Text.Anchor = TextAnchor.MiddleLeft;
        }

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
                ? Warning : Safe;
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
    }
}
