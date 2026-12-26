using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using RimWorld;
using Steamworks;
using UnityEngine;
using Verse;
using Verse.Steam;
using static ModReports.ReportUi;

namespace ModReports;

internal sealed class ReportWindow : Window
{
    private enum State { Writing, Working, Sent, Saved, Failed }
    internal const int MaxText = 4000;
    private const int MaxPictureWidth = 1920;
    // The first frames stay empty, so the picture shows the colony and not this window.
    private const int PictureFrame = 2, FirstFrame = 5;

    private readonly CancellationTokenSource cancel = new();
    private readonly string pictureFile = Path.Combine(ReportData.Folder, "screen.png");
    private readonly string steamName = SteamManager.Initialized ? SteamFriends.GetPersonaName() : null;
    private readonly FileInfo save = ReportData.LastSave;
    private readonly bool hasError = ReportData.FirstOwnError() != null;
    private readonly bool inColony = Current.ProgramState == ProgramState.Playing;
    private int frame;
    private State state;
    private string what = "", contact = "", message = "";
    private bool withPicture, withSave, withSteam;
    private readonly Task<bool> accepted;
    private Task<Action> work;

    internal ReportWindow()
    {
        var token = cancel.Token;
        accepted = Task.Run(() => ReportServer.Accepts(token));
        withPicture = inColony;
        frame = inColony ? 0 : FirstFrame;
        doCloseX = forcePause = absorbInputAroundWindow = true;
        // Enter starts a new line in the text.
        closeOnAccept = false;
        Hide(frame < FirstFrame);
    }

    /// <summary>Closes the settings and opens the report over the colony.</summary>
    internal static void Open()
    {
        foreach (var window in Find.WindowStack.Windows.ToList())
            if (window is Dialog_ModSettings or Dialog_Options) window.Close(false);
        if (Current.ProgramState == ProgramState.Playing) Find.MainTabsRoot.EscapeCurrentTab(false);
        Find.WindowStack.Add(new ReportWindow());
    }

    public override Vector2 InitialSize => new(Math.Min(680f, UI.screenWidth - 20f), Math.Min(600f, UI.screenHeight - 20f));

    private void Hide(bool hidden) => (doWindowBackground, drawShadow, doCloseX) = (!hidden, !hidden, !hidden);

    public override void WindowUpdate()
    {
        base.WindowUpdate();
        if (frame >= FirstFrame) return;
        if (++frame == PictureFrame)
        {
            Directory.CreateDirectory(ReportData.Folder);
            File.Delete(pictureFile);
            ScreenCapture.CaptureScreenshot(pictureFile);
        }
        if (frame == FirstFrame) Hide(false);
    }

    public override void PostClose()
    {
        base.PostClose();
        cancel.Cancel();
        if (File.Exists(pictureFile)) File.Delete(pictureFile);
    }

    public override void DoWindowContents(Rect inRect)
    {
        if (frame < FirstFrame) return;
        if (work is { IsCompleted: true })
        {
            var done = work;
            work = null;
            if (done.IsCompletedSuccessfully) done.Result();
            else Fail(done.Exception?.InnerException);
        }
        Label(new Rect(0, 0, inRect.width - 30, 34), Tr("Title"), Paper, GameFont.Medium);
        var body = new Rect(0, 42, inRect.width, inRect.height - 42);
        if (state is State.Writing or State.Working) DrawForm(body);
        else DrawResult(body);
    }

    private void DrawForm(Rect r)
    {
        const float row = 28, buttons = 40;
        bool busy = state == State.Working;
        float y = r.y;
        Label(new Rect(r.x, y, r.width, 24), Tr("What"), Paper);
        y += 26;
        float below = 34 + row * 3 + 64 + buttons * 2 + 20;
        var area = new Rect(r.x, y, r.width, Math.Max(60, r.yMax - y - below));
        string typed = Widgets.TextArea(area, what, busy);
        if (!busy) what = typed.Length > MaxText ? typed[..MaxText] : typed;
        y = area.yMax + 6;
        Label(new Rect(r.x, y, r.width * .5f, 28), Tr("Contact"), Dim);
        string name = Widgets.TextField(new Rect(r.x + r.width * .5f, y, r.width * .5f, 28), contact, 100);
        if (!busy) contact = name;
        y += 34;
        if (steamName != null) Option(new Rect(r.x, y, r.width, row), Tr("Steam", steamName), ref withSteam, busy);
        y += row;
        if (inColony) Option(new Rect(r.x, y, r.width, row), Tr("Picture"), ref withPicture, busy);
        y += row;
        if (save != null) Option(new Rect(r.x, y, r.width, row), Tr("Save", Path.GetFileNameWithoutExtension(save.Name)), ref withSave, busy);
        y += row;
        Label(new Rect(r.x, y, r.width, 64), Tr("Content"), Dim, GameFont.Tiny, TextAnchor.UpperLeft, true);

        bool ready = !busy && (what.Trim().Length > 0 || hasError);
        y = r.yMax - buttons * 2 - 8;
        bool accepts = accepted is { IsCompletedSuccessfully: true, Result: true };
        string label = busy ? "Working" : !accepted.IsCompleted ? "Checking" : accepts ? "Send" : "Unavailable";
        bool other = accepted.IsCompleted && !accepts;
        if (Button(new Rect(r.x, y, r.width, buttons), Tr(label), ready && accepts, ready && accepts)) Start(null);
        y += buttons + 8;
        float third = (r.width - 16) / 3;
        if (Button(new Rect(r.x, y, third, buttons), Tr("GitHub"), ready && other, ready)) Start(OpenGitHub);
        if (Button(new Rect(r.x + third + 8, y, third, buttons), Tr("Discussions"), ready && other, ready)) Start(OpenDiscussions);
        if (Button(new Rect(r.x + (third + 8) * 2, y, third, buttons), Tr("Files"), false, !busy)) Start(ShowFiles);
    }

    private static void Option(Rect r, string label, ref bool value, bool busy)
    {
        if (Check(new Rect(r.x, r.y + 3, 22, 22), value) && !busy) value = !value;
        Label(new Rect(r.x + 32, r.y, r.width - 32, r.height), label, Paper);
        if (!busy && Widgets.ButtonInvisible(new Rect(r.x + 32, r.y, r.width - 32, r.height))) value = !value;
    }

    private void DrawResult(Rect r)
    {
        Label(new Rect(r.x, r.y + 20, r.width, r.height - 140), message, state == State.Failed ? Amber : Paper, GameFont.Small, TextAnchor.UpperLeft, true);
        const float height = 40;
        float half = (r.width - 8) / 2;
        if (state == State.Failed)
        {
            if (Button(new Rect(r.x, r.yMax - height * 2 - 8, half, height), Tr("Again"), true)) state = State.Writing;
            if (Button(new Rect(r.x + half + 8, r.yMax - height * 2 - 8, half, height), Tr("GitHub"))) Start(OpenGitHub);
        }
        if (Button(new Rect(r.x, r.yMax - height, r.width, height), "CloseButton".Translate(), state != State.Failed)) Close();
    }

    /// <summary>Collects the report now and packs it in the background. Then runs the next step here, or sends the report if there is none.</summary>
    private void Start(Action<ReportData> next)
    {
        var data = ReportData.Collect(what, contact, withSteam, withPicture ? Picture() : null, withSave);
        state = State.Working;
        var token = cancel.Token;
        work = Task.Run(async () =>
        {
            bool complete = data.Pack();
            if (next != null) return () => next(data);
            var receipt = await ReportServer.Send(data, token).ConfigureAwait(false);
            return (Action)(() =>
            {
                ReportInbox.Add(receipt.Id, receipt.Key);
                Finish(State.Sent, Tr("Sent", receipt.Id) + "\n\n" + Tr("SentHint") +
                    (!receipt.Files ? "\n\n" + Tr("NoFiles") : complete ? "" : "\n\n" + Tr("SaveTooLarge")));
            });
        }, token);
    }

    private void Finish(State result, string text) => (state, message) = (result, text);

    private void Fail(Exception e)
    {
        Finish(State.Failed, Tr(e switch
        {
            ReportServer.LimitException => "Limit",
            IOException or UnauthorizedAccessException => "NotCreated",
            _ => "Failed"
        }));
        if (e != null) Log.Message($"{ReportMod.Current.Prefix}The report was not finished. {e.GetType().Name}: {e.Message}");
    }

    private void OpenGitHub(ReportData data)
    {
        Application.OpenURL(ReportData.Folder);
        Application.OpenURL(ReportText.IssueAddress(ReportMod.Current.Issues, ReportMod.Current.Archive, data.What, data.Facts, data.FirstError));
        Finish(State.Saved, Tr("GitHubSteps"));
    }

    private void OpenDiscussions(ReportData data)
    {
        GUIUtility.systemCopyBuffer = ReportText.Discussion(data.What, data.Facts, data.FirstError);
        SteamUtility.OpenUrl(ReportMod.Current.Discussions);
        Finish(State.Saved, Tr("DiscussionSteps"));
    }

    private void ShowFiles(ReportData data)
    {
        Application.OpenURL(ReportData.Folder);
        Finish(State.Saved, Tr("FileSaved", ReportData.Archive));
    }

    private byte[] Picture()
    {
        if (!File.Exists(pictureFile)) return null;
        var full = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        RenderTexture small = null;
        Texture2D result = null;
        var active = RenderTexture.active;
        try
        {
            if (!full.LoadImage(File.ReadAllBytes(pictureFile))) return null;
            if (full.width <= MaxPictureWidth) return full.EncodeToJPG(85);
            int height = full.height * MaxPictureWidth / full.width;
            small = RenderTexture.GetTemporary(MaxPictureWidth, height, 0);
            UnityEngine.Graphics.Blit(full, small);
            RenderTexture.active = small;
            result = new Texture2D(MaxPictureWidth, height, TextureFormat.RGB24, false);
            result.ReadPixels(new Rect(0, 0, MaxPictureWidth, height), 0, 0);
            result.Apply();
            return result.EncodeToJPG(85);
        }
        catch (Exception e)
        {
            Log.Warning($"{ReportMod.Current.Prefix}The report has no picture. {e.Message}");
            return null;
        }
        finally
        {
            RenderTexture.active = active;
            if (small != null) RenderTexture.ReleaseTemporary(small);
            UnityEngine.Object.Destroy(full);
            if (result != null) UnityEngine.Object.Destroy(result);
        }
    }
}
