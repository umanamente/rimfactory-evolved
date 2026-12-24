using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Port = ProjectRimFactory.Storage.UI.Ports.PortEndpoint;
using Store = Verse.Thing;
using Mode = ProjectRimFactory.Storage.StorageIOMode;

namespace ProjectRimFactory.Storage.UI.Ports;

internal sealed class PortCommand : Command
{
    private readonly Thing owner;
    private readonly bool port;
    private Rect anchor;

    public PortCommand(Thing building, Texture2D texture = null)
    {
        owner = building;
        port = owner is Building_StorageUnitIOBase || owner.TryGetComp<CompPortConstruction>()?.Port != null;
        defaultLabel = PortWindow.T(port ? "Port" : "Store");
        defaultDesc = PortWindow.T(port ? "PortTip" : "StoreTip");
        icon = texture ?? PortWindow.StoreIcon;
        iconDrawScale = .92f;
    }

    // The standard bidirectional port also emits its original mode action
    // after the base commands. Fold it into this command without executing it.
    public override bool GroupsWith(Gizmo other) =>
        other is PortCommand command ? port == command.port
            : port && other is Command_Action action && action.icon == icon;

    public override bool InheritInteractionsFrom(Gizmo other) => false;

    protected override GizmoResult GizmoOnGUIInt(Rect butRect, GizmoRenderParms parms)
    {
        anchor = butRect;
        return base.GizmoOnGUIInt(butRect, parms);
    }

    public override void ProcessInput(Event ev)
    {
        if (Find.WindowStack.WindowOfType<PortWindow>() is { } open)
        {
            open.Close();
            return;
        }
        if (!owner.Spawned || owner.Faction != Faction.OfPlayer || !Find.Selector.IsSelected(owner))
            return;
        base.ProcessInput(ev);
        Find.WindowStack.Add(new PortWindow(owner, anchor));
    }
}

[StaticConstructorOnStartup]
internal sealed partial class PortWindow : Window
{
    private enum Page
    {
        Main, Storage, Overview
    }
    private enum Field
    {
        None, Search, Minimum, Maximum
    }

    internal static readonly Texture2D StoreIcon = ContentFinder<Texture2D>.Get("PRFUi/StorageCommand");
    internal static readonly Texture2D PortIcon = ContentFinder<Texture2D>.Get("PRFUi/IoIcon");
    internal static string T(string key) => ("RFE_Ports_" + key).Translate();
    private readonly Map map;
    private readonly Rect anchor;
    private readonly bool highlightCommand;
    private readonly List<Port> batch;
    private readonly List<Store> stores;
    private readonly Store overview;
    private readonly Dictionary<string, (Rect area, Action action)> hits = [];
    private readonly int selectionSize;
    private Page page;
    private Field activeField;
    private Type previousTab;
    private readonly Dictionary<Store, int> duplicateNames = [];
    private bool expanded;
    private int offset;
    private Vector2 storeScroll;
    private Rect fieldRect;
    private string search = "", buffer = "";
    private bool invalidNumber;
    private static Vector2 Cursor => Verse.UI.MousePositionOnUIInverted;
    private Rect panel => windowRect;
    private string Name(Store store) => store != null && duplicateNames.TryGetValue(store, out int n)
        ? "#" + n + "  " + StorageName(store) : StorageName(store);
    private static string StorageName(Store store) => (store as IRenameable)?.RenamableLabel ?? PortConstruction.Definition(store)?.LabelCap.ToString() ?? T("NoLink");
    private static bool Live(Thing b, Map map) => b is { Spawned: true } && b.Map == map && b.Faction == Faction.OfPlayer;
    private bool Available(Store store) => PortConstruction.Available(store, map);
    private int Changes(Store target) => batch.Count(p => p.Accepts(target) && p.Target != target);
    private string CountOf(int value) => value + " " + T("OutOf") + " " + batch.Count;
    private bool Editable(Port p) => p.SupportsLimits && p.IOMode == Mode.Output;

    public PortWindow(Thing owner, Rect source, bool highlightCommand = true)
    {
        anchor = source;
        this.highlightCommand = highlightCommand;
        map = owner.Map;
        selectionSize = Find.Selector.SelectedObjects.Count;
        overview = PortConstruction.IsStore(owner) ? owner : null;
        page = overview == null ? Page.Main : Page.Overview;
        doWindowBackground = drawShadow = preventCameraMotion = closeOnAccept = false;
        soundAppear = null;
        var ports = overview == null ? Find.Selector.SelectedObjects.OfType<Thing>() : PortConstruction.Ports(map);
        batch = ports.Where(p => Live(p, map)).Select(Port.For)
            .Where(p => p != null && (overview == null || p.Target == overview))
            .OrderByDescending(p => p.Owner.Position.z).ThenBy(p => p.Owner.Position.x).ToList();
        stores = [];
        LoadStores();
    }

    private void LoadStores()
    {
        stores.Clear();
        duplicateNames.Clear();
        if (overview != null) stores.Add(overview);
        else stores.AddRange(PortConstruction.Stores(map)
            .Where(s => Available(s) && batch.Any(p => p.Accepts(s))).OrderBy(StorageName));
        foreach (var group in stores.GroupBy(StorageName).Where(g => g.Count() > 1))
        {
            int n = 0;
            foreach (var store in group.OrderBy(s => s.thingIDNumber))
                duplicateNames[store] = ++n;
        }
    }

    // The automatically opened inventory would obscure the storage links.
    public override void PostOpen()
    {
        base.PostOpen();
        var pane = (MainTabWindow_Inspect)MainButtonDefOf.Inspect.TabWindow;
        previousTab = pane.OpenTabType;
        if (previousTab != null)
            pane.CloseOpenTab();
    }

    public override void PostClose()
    {
        EndField();
        base.PostClose();
        if (previousTab != null && Active && Find.MainTabsRoot.OpenTab == MainButtonDefOf.Inspect &&
            ((MainTabWindow_Inspect)MainButtonDefOf.Inspect.TabWindow).OpenTabType == null)
            InspectPaneUtility.OpenTab(previousTab);
    }

    protected override void SetInitialSizeAndPosition() => Layout();
    public override void Notify_ResolutionChanged()
    {
        base.Notify_ResolutionChanged();
        Layout();
    }

    private const float ShortPickerHeight = 355, FullPickerHeight = 472;

    private void Layout()
    {
        float h = page switch
        {
            Page.Main => (batch.Any(Editable) ? expanded ? 431 : 345 : 295) - (batch.Any(p => p.CanChangeDirection) ? 0 : 55),
            Page.Storage => stores.Count <= 2 ? ShortPickerHeight : FullPickerHeight,
            _ => 353 + Math.Clamp(batch.Count - 2, 0, 2) * 49
        };
        const float w = 413;
        // AlertsReadout handles mouse input before the window stack. Leave its
        // 154-pixel column clear even though the panel paints over the alerts.
        float maxX = Mathf.Max(6, Verse.UI.screenWidth - w - 160);
        float x = Mathf.Clamp(anchor.center.x - 104, 6, maxX);
        float y = Mathf.Clamp(anchor.y - h - 8, 6, Verse.UI.screenHeight - h - 6);
        // Keep the selected ports visible when the panel opens over them.
        if (batch.Any(p => new Rect(x, y, w, h).Contains(Pos(p.Owner))))
        {
            var center = batch.Average(p => Pos(p.Owner).x);
            x = Mathf.Clamp(center < (Verse.UI.screenWidth - 154) / 2f ? center + 129 : center - w - 129, 6, maxX);
        }
        // The inspect pane can cover the bottom row of controls on a blueprint.
        var inspect = MainButtonDefOf.Inspect.TabWindow.windowRect;
        if (x < inspect.xMax + 6 && y + h > inspect.yMin - 6)
        {
            if (inspect.yMin >= h + 12) y = inspect.yMin - h - 6;
            else if (page != Page.Storage || inspect.yMin - y - 6 < ShortPickerHeight)
                x = Mathf.Clamp(inspect.xMax + 6, 6, maxX);
        }
        windowRect = new Rect(Mathf.Round(x), Mathf.Round(y), w, h);
        // The inspect pane draws over the picker and consumes clicks in the overlap.
        if (page == Page.Storage && Find.WindowStack.WindowOfType<MainTabWindow_Inspect>() is { } pane &&
            windowRect.Overlaps(pane.windowRect))
            windowRect.height = Mathf.Max(ShortPickerHeight, pane.windowRect.yMin - windowRect.y - 6);
        hits.Clear();
    }

    private bool Active => map == Find.CurrentMap && WorldRendererUtility.DrawingMap
        && selectionSize == Find.Selector.SelectedObjects.Count
        && (overview != null ? Available(overview) && Find.Selector.SingleSelectedThing == overview
            : batch.Count > 0 && batch.All(p => Live(p.Owner, map) && Find.Selector.IsSelected(p.Owner)));

    public override void WindowUpdate()
    {
        base.WindowUpdate();
        if (!Active)
        {
            Close(false);
            return;
        }
        if (overview != null && batch.RemoveAll(p => !Live(p.Owner, map) || p.Target != overview) > 0)
        {
            offset = 0;
            Layout();
        }
        if (stores.Any(s => !Available(s)))
        {
            LoadStores();
            storeScroll = Vector2.zero;
            if (stores.Count <= 2)
            {
                search = "";
                if (activeField == Field.Search)
                    EndField();
            }
            Layout();
        }
    }

    private void Pick(Store store)
    {
        if (store != null && !Available(store))
            return;
        if (ChangePorts(new PortEdit(), store, true))
            BackToMain();
    }

    private void BackToMain()
    {
        page = Page.Main;
        offset = 0;
        storeScroll = Vector2.zero;
        search = "";
        EndField();
        Layout();
    }

    private bool ChangePorts(PortEdit edit, Store destination = null, bool relink = false)
    {
        if (!Active || (relink && destination != null && !Available(destination)))
            return false;
        var changes = batch.Select(p => (port: p,
                target: relink && p.Accepts(destination) ? destination : p.Target,
                options: edit.Resolve(p.Options, p.CanChangeDirection, p.SupportsLimits)))
            .Where(change => change.target != change.port.Target || change.options != change.port.Options)
            .ToList();
        if (changes.Any(change => !change.options.Valid))
            return false;
        foreach (var (port, target, options) in changes)
            port.Configure(target, options);
        foreach (var (port, _, _) in changes)
            port.Refresh();
        return true;
    }

    private void OpenFilter(Port port)
    {
        if (!Active || !Editable(port))
            return;
        previousTab = null;
        Close();
        if (Find.Selector.SingleSelectedThing != port.Owner)
        {
            Find.Selector.ClearSelection();
            Find.Selector.Select(port.Owner, false);
        }
        if (port.Owner is Building_StorageUnitIOBase { WaitingFor: null })
            InspectPaneUtility.OpenTab(typeof(ITab_IOPortStorage));
        else
            Find.WindowStack.Add(new PlannedPortFilter(port));
    }

    private void ChooseFilter(List<Port> ports)
    {
        if (ports.Count == 1)
            OpenFilter(ports[0]);
        else
            Find.WindowStack.Add(new FloatMenu(ports.Select(port =>
                new FloatMenuOption(port.RenamableLabel, () => OpenFilter(port))).ToList()));
    }

    private void Focus(List<Port> ports)
    {
        if (ports.Count == 0 || ports.Any(p => !Live(p.Owner, map)))
            return;
        previousTab = null;
        Close();
        Find.Selector.ClearSelection();
        foreach (var port in ports)
            Find.Selector.Select(port.Owner, false);
        Find.WindowStack.Add(new PortWindow(ports[0].Owner, anchor, false));
    }

    private void Rename()
    {
        Window dialog = overview switch
        {
            Building_ColdStorage cold => new Dialog_RenameColdStorage(cold),
            Building_MassStorageUnit mass => new Dialog_RenameMassStorageUnit(mass),
            _ => new Dialog_RenameStorageUnitIOBase((Building_StorageUnitIOBase)batch[0].Owner)
        };
        Find.WindowStack.Add(dialog);
    }
}
