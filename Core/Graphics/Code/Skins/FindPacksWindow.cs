using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using RimWorld;
using Steamworks;
using UnityEngine;
using Verse;
using Verse.Steam;

namespace ProjectRimFactory.Skins;

// Published packs with pictures. Steam installs a pack, but the game loads a new mod only after a restart.
internal sealed class FindPacksWindow : Window
{
    private const float Gap = 12, CardHeight = 300, PictureHeight = 112, Pad = 14;
    private readonly Task<List<PackCatalog.Entry>> catalog = PackCatalog.Load();
    private readonly Dictionary<PackCatalog.Entry, Task<byte[]>> downloads = new();
    private readonly Dictionary<PackCatalog.Entry, Texture2D> pictures = new();
    private readonly HashSet<ulong> subscribed = new();
    private Vector2 scroll;

    public override Vector2 InitialSize => new(Mathf.Min(UI.screenWidth - 16, 980), Mathf.Min(UI.screenHeight - 16, 700));

    public FindPacksWindow()
    {
        doCloseX = true;
        absorbInputAroundWindow = true;
    }

    public override void PostClose()
    {
        base.PostClose();
        foreach (var picture in pictures.Values)
            if (picture != null) UnityEngine.Object.Destroy(picture);
    }

    public override void DoWindowContents(Rect inRect)
    {
        Text.Font = GameFont.Medium;
        Widgets.Label(new Rect(0, 0, inRect.width - 40, 36), "RFE.Looks.FindTitle".Translate());
        Text.Font = GameFont.Small;
        var body = new Rect(0, 48, inRect.width, inRect.height - 48 - 50);
        if (!catalog.IsCompleted) Message(body, "RFE.Looks.Loading".Translate());
        else if (!catalog.IsCompletedSuccessfully) Message(body, "RFE.Looks.LoadFailed".Translate());
        else if (catalog.Result.Count == 0) Message(body, "RFE.Looks.Empty".Translate());
        else Packs(body, catalog.Result);
        string add = "RFE.Looks.AddYours".Translate();
        float width = Text.CalcSize(add).x + 28;
        if (Widgets.ButtonText(new Rect(inRect.width - width, inRect.height - 38, width, 38), add)) SteamUtility.OpenUrl(PackCatalog.Page);
        if (subscribed.Count == 0) return;
        GUI.color = SkinWindow.Chosen;
        Widgets.Label(new Rect(0, inRect.height - 42, inRect.width - width - 14, 44), "RFE.Looks.AfterInstall".Translate());
        GUI.color = Color.white;
    }

    private static void Message(Rect rect, string text)
    {
        Text.Anchor = TextAnchor.MiddleCenter;
        GUI.color = SkinWindow.Note;
        Widgets.Label(rect, text);
        GUI.color = Color.white;
        Text.Anchor = TextAnchor.UpperLeft;
    }

    private void Packs(Rect rect, List<PackCatalog.Entry> packs)
    {
        float width = rect.width - 20, card = (width - Gap) / 2;
        Widgets.BeginScrollView(rect, ref scroll, new Rect(0, 0, width, (packs.Count + 1) / 2 * (CardHeight + Gap)));
        for (int i = 0; i < packs.Count; i++)
        {
            var place = new Rect(i % 2 * (card + Gap), i / 2 * (CardHeight + Gap), card, CardHeight);
            if (place.y < scroll.y + rect.height && place.yMax > scroll.y) Pack(place, packs[i]);
        }
        Widgets.EndScrollView();
    }

    private void Pack(Rect rect, PackCatalog.Entry pack)
    {
        Widgets.DrawBoxSolidWithOutline(rect, SkinWindow.Back, SkinWindow.Edge);
        var inner = rect.ContractedBy(Pad);
        var frame = new Rect(inner.x, inner.y, inner.width, PictureHeight);
        Widgets.DrawBoxSolid(frame, new Color(.36f, .355f, .35f));
        if (Picture(pack) is { } picture) GUI.DrawTexture(frame, picture, ScaleMode.ScaleToFit);
        float y = frame.yMax + 8;
        string machines = "RFE.Looks.Machines".Translate(pack.Machines);
        float size = Text.CalcSize(machines).x;
        Widgets.Label(new Rect(inner.x, y, inner.width - size - 10, 24), pack.Name.Truncate(inner.width - size - 10));
        GUI.color = SkinWindow.Note;
        Widgets.Label(new Rect(inner.xMax - size, y, size, 24), machines);
        Widgets.Label(new Rect(inner.x, y + 24, inner.width, 24), "RFE.Looks.By".Translate(pack.Author).ToString().Truncate(inner.width));
        GUI.color = Color.white;
        Widgets.Label(new Rect(inner.x, y + 48, inner.width, 46), pack.Description);
        var button = new Rect(inner.x, inner.yMax - 36, inner.width * .5f, 36);
        bool installed = ModLister.GetModWithIdentifier(pack.PackageId, true) != null;
        bool waits = subscribed.Contains(pack.Steam) || pack.Steam != 0 && WorkshopItems.HasItem(new PublishedFileId_t(pack.Steam));
        if (installed || waits)
        {
            Text.Anchor = TextAnchor.MiddleLeft;
            GUI.color = SkinWindow.Chosen;
            Widgets.Label(button, (installed ? "RFE.Looks.Installed" : "RFE.Looks.Subscribed").Translate());
            GUI.color = Color.white;
            Text.Anchor = TextAnchor.UpperLeft;
        }
        else if (pack.Steam != 0 && SteamManager.Initialized && Widgets.ButtonText(button, "RFE.Looks.Install".Translate()))
        {
            SteamUGC.SubscribeItem(new PublishedFileId_t(pack.Steam));
            subscribed.Add(pack.Steam);
        }
        if (Widgets.ButtonText(new Rect(inner.xMax - inner.width * .42f, button.y, inner.width * .42f, 36), "RFE.Looks.OpenPage".Translate()))
            SteamUtility.OpenUrl(pack.Page != "" ? pack.Page : $"https://steamcommunity.com/sharedfiles/filedetails/?id={pack.Steam}");
    }

    private Texture2D Picture(PackCatalog.Entry pack)
    {
        if (pictures.TryGetValue(pack, out var picture)) return picture;
        if (!downloads.TryGetValue(pack, out var download)) downloads[pack] = download = PackCatalog.Picture(pack);
        if (!download.IsCompleted) return null;
        if (download.IsCompletedSuccessfully)
        {
            picture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                if (picture.LoadImage(download.Result)) return pictures[pack] = picture;
            }
            catch (Exception e) { Log.Warning($"[RimFactory] The picture of {pack.Name} cannot be shown. {e.Message}"); }
            UnityEngine.Object.Destroy(picture);
        }
        return pictures[pack] = null;
    }
}
