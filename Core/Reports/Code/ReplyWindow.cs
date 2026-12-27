using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using Verse;
using static ModReports.ReportUi;

namespace ModReports;

/// <summary>Shows the state of a report and what the developer wrote. The player may answer.</summary>
internal sealed class ReplyWindow : Window
{
    private readonly ReportInbox.Entry entry;
    private readonly ReportStatus news;
    private readonly string text;
    private string answer = "", status = "";
    private bool sent;
    private Vector2 scroll;
    private Task work;

    internal ReplyWindow(ReportInbox.Entry entry, ReportStatus news)
    {
        this.entry = entry;
        this.news = news;
        text = string.Join("\n\n", news.Messages.Select(m => m.Text).Prepend(State(news)).Where(part => part.Length > 0));
        doCloseX = absorbInputAroundWindow = true;
        closeOnAccept = false;
    }

    // A state that a later server adds has no text here.
    private static string State(ReportStatus news) => news.State == "fixed" && news.Version != null
        ? Tr("State_fixedIn", news.Version)
        : (ReportMod.Current.Keys + "State_" + news.State).CanTranslate() ? Tr("State_" + news.State) : "";

    public override Vector2 InitialSize => new(Math.Min(620f, UI.screenWidth - 20f), Math.Min(500f, UI.screenHeight - 20f));

    public override void PostClose()
    {
        base.PostClose();
        ReportInbox.MarkRead(entry, news);
    }

    public override void DoWindowContents(Rect inRect)
    {
        const float button = 40;
        if (work is { IsCompleted: true })
        {
            sent = work.IsCompletedSuccessfully;
            status = Tr(sent ? "AnswerSent" : "AnswerFailed");
            work = null;
        }
        Label(new Rect(0, 0, inRect.width - 30, 34), Tr("Reply", entry.Id), Paper, GameFont.Medium);
        var shown = new Rect(0, 42, inRect.width, (inRect.height - 42) * .45f);
        Box(shown, Ink);
        Widgets.LabelScrollable(shown.ContractedBy(8), text, ref scroll);
        float y = shown.yMax + 8;
        Label(new Rect(0, y, inRect.width, 24), status.Length > 0 ? status : Tr("Answer"), status.Length > 0 && !sent ? Amber : Paper);
        y += 26;
        bool busy = work != null;
        if (!sent)
        {
            string typed = Widgets.TextArea(new Rect(0, y, inRect.width, inRect.height - button - 8 - y), answer, busy);
            if (!busy) answer = typed.Length > ReportWindow.MaxText ? typed[..ReportWindow.MaxText] : typed;
        }
        float half = (inRect.width - 8) / 2;
        var left = new Rect(0, inRect.height - button, half, button);
        bool ready = !busy && !sent && answer.Trim().Length > 0;
        if (Button(left, Tr(busy ? "Working" : "SendAnswer"), ready, ready))
        {
            string message = answer.Trim();
            work = Task.Run(() => ReportServer.Answer(entry, message, CancellationToken.None));
        }
        if (Button(new Rect(half + 8, left.y, half, button), "CloseButton".Translate())) Close();
    }
}
