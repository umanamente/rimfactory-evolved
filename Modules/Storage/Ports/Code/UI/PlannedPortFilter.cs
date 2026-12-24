using RimWorld;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Storage.UI.Ports;

// Unfinished ports have no live slot group. Edit only their own output filter.
internal sealed class PlannedPortFilter : Window
{
    private readonly PortEndpoint port;
    private readonly ThingFilterUI.UIState state = new();

    internal PlannedPortFilter(PortEndpoint port)
    {
        this.port = port;
        doCloseX = closeOnClickedOutside = forcePause = true;
        absorbInputAroundWindow = true;
    }

    public override Vector2 InitialSize => new(380, 540);

    public override void DoWindowContents(Rect rect)
    {
        Widgets.Label(new Rect(0, 0, rect.width - 36, 32), PortWindow.T("Filter"));
        var parent = PortConstruction.Definition(port.Owner).building.fixedStorageSettings;
        ThingFilterUI.DoThingFilterConfigWindow(new Rect(0, 36, rect.width, rect.height - 36),
            state, port.Filter.filter, parent?.filter, 8);
    }
}
