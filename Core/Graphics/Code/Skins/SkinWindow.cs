using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace ProjectRimFactory.Skins;

// All machines with their current pictures on the left, the looks of the selected one on the right.
// The map changes at once.
internal sealed class SkinWindow : Window
{
    private const string Mod = "RimFactory Evolved";
    private const float Header = 48, Gap = 8, AllHeight = 84, Heading = 30, Picture = 88, CardHeight = 194;
    private const float Panel = 332, OptionPicture = 112, OptionHeight = 192;
    private const int Columns = 6;
    internal static readonly Color Note = new(.74f, .76f, .78f), Chosen = new(.94f, .78f, .42f),
        Back = new(.15f, .18f, .2f), Raised = new(.23f, .26f, .3f), Edge = new(.27f, .31f, .35f), Used = new(.5f, .54f, .58f);

    private readonly SkinPreviews previews = new();
    private readonly QuickSearchWidget search = new();
    private Dictionary<SkinPack, HashSet<MachineLookDef>> covered;
    // For the card of all machines. The first ones are of different groups.
    private readonly List<MachineLookDef> samples = Samples(SkinCatalog.Machines);
    private Dictionary<SkinPack, List<MachineLookDef>> packSamples;
    private List<IGrouping<LookGroup, MachineLookDef>> groups;
    // Null for all machines.
    private MachineLookDef selected;
    private Vector2 scroll, panelScroll;
    private float panelHeight, nextWatch;
    // The own choices that the player removed last.
    private Dictionary<string, string> returned;

    public override Vector2 InitialSize => new(Mathf.Min(UI.screenWidth - 16, 1220), Mathf.Min(UI.screenHeight - 16, 800));

    // Opens the window with this machine, or with all machines.
    internal static void Open(MachineLookDef machine = null)
    {
        Find.WindowStack.TryRemove(typeof(SkinWindow), false);
        Find.WindowStack.Add(new SkinWindow(machine));
    }

    private SkinWindow(MachineLookDef machine)
    {
        doCloseX = true;
        draggable = true;
        // The map stays visible around this window.
        preventCameraMotion = false;
        SkinManager.Watch();
        Measure();
        Filter();
        selected = machine;
        if (machine != null) scroll.y = Top(machine) - Heading;
    }

    // The place of a machine in the list without a search.
    private float Top(MachineLookDef machine)
    {
        float y = AllHeight + Gap;
        foreach (var group in groups)
        {
            y += Heading;
            int i = group.ToList().IndexOf(machine);
            if (i >= 0) return y + i / Columns * (CardHeight + Gap);
            y += Rows(group) * (CardHeight + Gap);
        }
        return 0;
    }

    private void Measure()
    {
        covered = SkinManager.Packs.ToDictionary(p => p, p => SkinCatalog.Machines.Where(p.Has).ToHashSet());
        packSamples = covered.ToDictionary(c => c.Key, c => Samples(c.Value).Take(4).ToList());
    }

    public override void WindowUpdate()
    {
        base.WindowUpdate();
        if (Time.realtimeSinceStartup < nextWatch) return;
        nextWatch = Time.realtimeSinceStartup + 1;
        if (!SkinManager.Watch()) return;
        previews.Clear();
        Measure();
    }

    private static List<MachineLookDef> Samples(IEnumerable<MachineLookDef> machines) =>
        machines.Where(m => !m.shared && m.Picture != "").GroupBy(m => m.group).OrderBy(g => g.Key)
            .SelectMany(g => g.Select((m, i) => (Machine: m, Place: i))).OrderBy(m => m.Place).Select(m => m.Machine).ToList();

    private void Filter()
    {
        groups = SkinCatalog.Machines.Where(m => search.filter.Matches(m.Title))
            .OrderBy(m => m.shared).GroupBy(m => m.group).OrderBy(g => g.Key).ToList();
        search.noResultsMatched = groups.Count == 0;
        scroll = Vector2.zero;
    }

    public override void PreClose()
    {
        base.PreClose();
        previews.Clear();
        SkinManager.Save();
    }

    public override void DoWindowContents(Rect inRect)
    {
        Text.Font = GameFont.Medium;
        Widgets.Label(new Rect(0, 0, inRect.width * .5f, 36), "RFE.Looks.Title".Translate());
        Text.Font = GameFont.Small;
        search.OnGUI(new Rect(inRect.width - 250, 4, 210, 28), Filter, Filter);
        float x = inRect.width - 262;
        if (Button(ref x, "RFE.Looks.Create")) Find.WindowStack.Add(new NewPackWindow(selected));
        if (Button(ref x, "RFE.Looks.Find")) Find.WindowStack.Add(new FindPacksWindow());
        var body = new Rect(0, Header, inRect.width, inRect.height - Header);
        Machines(new Rect(0, body.y, body.width - Panel - 16, body.height));
        Looks(new Rect(body.width - Panel, body.y, Panel, body.height));
        Text.Anchor = TextAnchor.UpperLeft;
        Text.Font = GameFont.Small;
        GUI.color = Color.white;
    }

    private static bool Button(ref float right, string key)
    {
        string text = key.Translate();
        float width = Text.CalcSize(text).x + 28;
        right -= width + 10;
        return Widgets.ButtonText(new Rect(right, 0, width, 34), text);
    }

    private void Machines(Rect rect)
    {
        float width = rect.width - 20, card = (width - Gap * (Columns - 1)) / Columns;
        bool all = !search.filter.Active;
        float height = (all ? AllHeight + Gap : 0) + groups.Sum(g => Heading + Rows(g) * (CardHeight + Gap));
        Widgets.BeginScrollView(rect, ref scroll, new Rect(0, 0, width, height));
        float y = 0;
        if (all)
        {
            AllMachines(new Rect(0, 0, width, AllHeight));
            y += AllHeight + Gap;
        }
        foreach (var group in groups)
        {
            if (Visible(y, Heading))
            {
                GUI.color = Note;
                Text.Anchor = TextAnchor.MiddleLeft;
                Widgets.Label(new Rect(0, y, width, Heading), $"RFE.Looks.Group.{group.Key}".Translate());
            }
            y += Heading;
            int i = 0;
            foreach (var machine in group)
            {
                var place = new Rect(i % Columns * (card + Gap), y + i / Columns * (CardHeight + Gap), card, CardHeight);
                if (Visible(place.y, CardHeight)) Machine(place, machine);
                i++;
            }
            y += Rows(group) * (CardHeight + Gap);
        }
        Widgets.EndScrollView();
        if (groups.Count > 0) return;
        GUI.color = Note;
        Text.Anchor = TextAnchor.UpperCenter;
        Widgets.Label(new Rect(rect.x, rect.y + 40, rect.width, 30), "RFE.Looks.NoMatch".Translate());

        bool Visible(float top, float size) => top < scroll.y + rect.height && top + size > scroll.y;
    }

    private static int Rows(IEnumerable<MachineLookDef> group) => (group.Count() + Columns - 1) / Columns;

    private void AllMachines(Rect rect)
    {
        if (Card(rect, selected == null)) Select(null);
        Text.Anchor = TextAnchor.UpperLeft;
        Widgets.Label(new Rect(rect.x + 14, rect.y + 17, rect.width * .4f, 26), "RFE.Looks.All".Translate());
        GUI.color = Note;
        Widgets.Label(new Rect(rect.x + 14, rect.y + 43, rect.width * .4f, 26), NameOf(SkinManager.Choice(SkinManager.Default)) ?? Mod);
        GUI.color = Color.white;
        const float size = 60;
        int count = Mathf.Min(6, samples.Count);
        for (int i = 0; i < count; i++)
            Draw(new Rect(rect.xMax - 14 - (count - i) * (size + 10) + 10, rect.y + 12, size, size), samples[i],
                m => previews.Get(m, SkinManager.CommonPackFor(m)));
    }

    private void Machine(Rect rect, MachineLookDef machine)
    {
        if (Card(rect, selected == machine)) Select(machine);
        Draw(new Rect(rect.x + (rect.width - Picture) / 2, rect.y + 8, Picture, Picture), machine, Current);
        Text.Anchor = TextAnchor.UpperCenter;
        Widgets.Label(new Rect(rect.x + 3, rect.y + Picture + 12, rect.width - 6, 68), machine.Title);
        string own = NameOf(SkinManager.Choice(machine.defName));
        if (own != null)
        {
            Text.Font = GameFont.Tiny;
            GUI.color = SkinManager.Faulty.Contains(machine.defName) ? ColorLibrary.RedReadable : Chosen;
            Widgets.Label(new Rect(rect.x + 3, rect.yMax - 22, rect.width - 6, 20), own.Truncate(rect.width - 6));
            GUI.color = Color.white;
            Text.Font = GameFont.Small;
        }
        if (machine.Present.Count > 1)
            TooltipHandler.TipRegion(rect, () => string.Join("\n", machine.Present.Select(d => d.LabelCap.ToString())), machine.shortHash);
    }

    // The picture in use. Its texture already holds the pixels of the chosen pack.
    internal static Texture Current(MachineLookDef machine) =>
        machine.Picture == "" ? BaseContent.ClearTex : ContentFinder<Texture2D>.Get(machine.Picture);

    private void Looks(Rect rect)
    {
        Widgets.DrawBoxSolidWithOutline(rect, new Color(.12f, .145f, .17f), Edge);
        var view = new Rect(0, 0, rect.width - 40, panelHeight);
        Widgets.BeginScrollView(rect.ContractedBy(10), ref panelScroll, view);
        float y = 0;
        Text.Anchor = TextAnchor.UpperLeft;
        Paragraph(ref y, view.width, selected?.Title ?? "RFE.Looks.All".Translate(), Color.white);
        if (selected == null) Paragraph(ref y, view.width, "RFE.Looks.AllNote".Translate(), Note);
        if (selected != null && SkinManager.Faulty.Contains(selected.defName))
            Paragraph(ref y, view.width, "RFE.Looks.Faulty".Translate(), ColorLibrary.RedReadable);
        bool lacks = selected != null && SkinManager.Packs.Any(p => p.Id == SkinManager.Choice(SkinManager.Default) && !p.Has(selected));
        if (selected != null)
        {
            y += 4;
            CommonLook(ref y, view.width);
            if (lacks) Paragraph(ref y, view.width, "RFE.Looks.NotInCommon".Translate(), Note);
            y += 8;
            Paragraph(ref y, view.width, "RFE.Looks.Own".Translate(), Note);
        }
        y += 6;
        float width = (view.width - Gap) / 2;
        int i = 0;
        foreach (var option in Options())
        {
            Option(new Rect(i % 2 * (width + Gap), y + i / 2 * (OptionHeight + Gap), width, OptionHeight), option);
            i++;
        }
        y += (i + 1) / 2 * (OptionHeight + Gap);
        Text.Anchor = TextAnchor.UpperLeft;
        if (SkinManager.Packs.Count == 0) Paragraph(ref y, view.width, "RFE.Looks.None".Translate(), Note);
        else if (selected != null && !lacks && !covered.Values.Any(c => c.Contains(selected)))
            Paragraph(ref y, view.width, "RFE.Looks.NoPack".Translate(), Note);
        if (selected == null) OwnLooks(ref y, view.width);
        panelHeight = y;
        Widgets.EndScrollView();
    }

    // The machines that do not follow the common pack.
    private void OwnLooks(ref float y, float width)
    {
        var machines = SkinCatalog.Machines.Where(m => SkinManager.Choice(m.defName) != null).ToList();
        if (machines.Count > 0)
        {
            bool one = machines.Count == 1;
            y += 6;
            Paragraph(ref y, width, one ? "RFE.Looks.OneOwn".Translate() : "RFE.Looks.SeveralOwn".Translate(machines.Count), Note);
            y += 4;
            string text = one ? "RFE.Looks.ReturnOne".Translate() : "RFE.Looks.ReturnAll".Translate(machines.Count);
            float height = Text.CalcHeight(text, width - 20) + 14;
            if (Widgets.ButtonText(new Rect(0, y, width, height), text)) Return(machines);
            y += height + Gap;
            foreach (var machine in machines)
            {
                if (OwnLook(new Rect(0, y, width, 44), machine)) Return([machine]);
                y += 48;
            }
        }
        if (returned == null) return;
        string undo = "RFE.Looks.Undo".Translate();
        float button = Text.CalcSize(undo).x + 28;
        Text.Anchor = TextAnchor.MiddleLeft;
        GUI.color = Note;
        Widgets.Label(new Rect(0, y, width - button - Gap, 44), "RFE.Looks.Returned".Translate());
        GUI.color = Color.white;
        Text.Anchor = TextAnchor.UpperLeft;
        if (Widgets.ButtonText(new Rect(width - button, y + 5, button, 34), undo))
        {
            SkinManager.Choose(returned.Where(r => SkinManager.Choice(r.Key) == null).ToDictionary(r => r.Key, r => r.Value));
            returned = null;
        }
        y += 48;
    }

    private void Return(List<MachineLookDef> machines)
    {
        returned = machines.ToDictionary(m => m.defName, m => SkinManager.Choice(m.defName));
        SkinManager.Choose(machines.ToDictionary(m => m.defName, _ => (string)null));
    }

    // True if the player returns the machine to the common look.
    private static bool OwnLook(Rect rect, MachineLookDef machine)
    {
        Widgets.DrawBoxSolidWithOutline(rect, Back, Edge);
        Draw(new Rect(rect.x + 4, rect.y + 4, 36, 36), machine, Current);
        float width = rect.width - 88;
        Widgets.Label(new Rect(rect.x + 48, rect.y + 3, width, 24), machine.Title.Truncate(width));
        Text.Font = GameFont.Tiny;
        GUI.color = Chosen;
        Widgets.Label(new Rect(rect.x + 48, rect.y + 23, width, 20), NameOf(SkinManager.Choice(machine.defName)).Truncate(width));
        GUI.color = Color.white;
        Text.Font = GameFont.Small;
        var cross = new Rect(rect.xMax - 34, rect.y + 8, 28, 28);
        TooltipHandler.TipRegion(cross, () => "RFE.Looks.ReturnOne".Translate(), machine.shortHash + 2);
        return Widgets.ButtonImage(cross.ContractedBy(5), TexButton.CloseXSmall);
    }

    private readonly record struct Look(string Name, string Note, string Id, SkinPack Pack);

    private IEnumerable<Look> Options()
    {
        string choice = SkinManager.Choice(selected?.defName ?? SkinManager.Default);
        yield return new(Mod, "RFE.Looks.Original".Translate(), selected == null ? null : SkinManager.Original, null);
        foreach (var pack in SkinManager.Packs)
            if (selected == null)
                yield return new(pack.Name, "RFE.Looks.Count".Translate(covered[pack].Count, SkinCatalog.Machines.Count), pack.Id, pack);
            else if (covered[pack].Contains(selected)) yield return new(pack.Name, "", pack.Id, pack);
        // The pack was removed from the mod list or no longer has the machine.
        if (choice != null && choice != SkinManager.Original && !SkinManager.Packs.Any(p => p.Id == choice))
            yield return new(NameOf(choice), "", choice, null);
    }

    // The row of a machine without a choice of its own.
    private void CommonLook(ref float y, float width)
    {
        string text = "RFE.Looks.Default".Translate();
        const float left = 60;
        float space = width - left - 32, height = Text.CalcHeight(text, space);
        var rect = new Rect(0, y, width, Mathf.Max(58, height + 36));
        var common = SkinManager.CommonPackFor(selected);
        bool chosen = SkinManager.Choice(selected.defName) == null;
        if (Card(rect, chosen)) SkinManager.Choose(selected.defName, null);
        if (chosen) Tick(rect);
        Draw(new Rect(10, y + (rect.height - 40) / 2, 40, 40), selected, m => previews.Get(m, common));
        Widgets.Label(new Rect(left, y + 8, space, height), text);
        Text.Font = GameFont.Tiny;
        GUI.color = Note;
        Widgets.Label(new Rect(left, y + height + 10, width - left - 8, 20), (common?.Name ?? Mod).Truncate(width - left - 8));
        GUI.color = Color.white;
        Text.Font = GameFont.Small;
        y += rect.height + Gap;
    }

    private static void Tick(Rect rect) => GUI.DrawTexture(new Rect(rect.xMax - 28, rect.y + 4, 24, 24), Widgets.CheckboxOnTex);

    private void Option(Rect rect, Look look)
    {
        string key = selected?.defName ?? SkinManager.Default;
        bool chosen = SkinManager.Choice(key) == look.Id;
        // The machine shows this look because all machines have it.
        bool used = selected != null && SkinManager.Choice(key) == null && SkinManager.CommonPackFor(selected) == look.Pack;
        if (Card(rect, chosen, used))
        {
            SkinManager.Choose(key, look.Id);
            if (selected == null) returned = null;
        }
        var picture = new Rect(rect.x + (rect.width - OptionPicture) / 2, rect.y + 10, OptionPicture, OptionPicture);
        if (selected != null) Draw(picture, selected, m => previews.Get(m, look.Pack));
        else Tiles(picture, look.Pack == null ? samples.GetRange(0, Mathf.Min(4, samples.Count)) : packSamples[look.Pack],
            m => previews.Get(m, look.Pack));
        if (chosen) Tick(rect);
        Text.Anchor = TextAnchor.UpperCenter;
        var name = new Rect(rect.x + 4, picture.yMax + 6, rect.width - 8, 44);
        Widgets.Label(name, look.Name);
        Text.Font = GameFont.Tiny;
        GUI.color = Note;
        Widgets.Label(new Rect(name.x, rect.yMax - 22, name.width, 20), look.Note.Truncate(name.width));
        GUI.color = Color.white;
        Text.Font = GameFont.Small;
    }

    private void Select(MachineLookDef machine)
    {
        selected = machine;
        panelScroll = Vector2.zero;
    }

    internal static bool Card(Rect rect, bool chosen, bool used = false)
    {
        Widgets.DrawBoxSolid(rect, chosen || Mouse.IsOver(rect) ? Raised : Back);
        GUI.color = chosen ? Chosen : used ? Used : Edge;
        Widgets.DrawBox(rect, chosen || used ? 2 : 1);
        GUI.color = Color.white;
        if (!Widgets.ButtonInvisible(rect)) return false;
        SoundDefOf.Click.PlayOneShotOnCamera();
        return true;
    }

    internal static void Draw(Rect rect, MachineLookDef machine, Func<MachineLookDef, Texture> picture) =>
        Tiles(rect, machine.ShownBy, picture);

    // One picture, or up to four small ones.
    private static void Tiles(Rect rect, List<MachineLookDef> machines, Func<MachineLookDef, Texture> picture)
    {
        if (machines.Count == 1)
        {
            GUI.DrawTexture(rect, picture(machines[0]), ScaleMode.ScaleToFit);
            return;
        }
        float size = (rect.width - 4) / 2;
        for (int i = 0; i < machines.Count; i++)
            GUI.DrawTexture(new Rect(rect.x + i % 2 * (size + 4), rect.y + i / 2 * (size + 4), size, size),
                picture(machines[i]), ScaleMode.ScaleToFit);
    }

    internal static void Paragraph(ref float y, float width, string text, Color color)
    {
        float height = Text.CalcHeight(text, width);
        GUI.color = color;
        Widgets.Label(new Rect(0, y, width, height), text);
        GUI.color = Color.white;
        y += height + 2;
    }

    private static string NameOf(string id) => id == null ? null : id == SkinManager.Original ? Mod
        : SkinManager.Packs.FirstOrDefault(p => p.Id == id)?.Name ?? "RFE.Looks.Missing".Translate(id);
}
