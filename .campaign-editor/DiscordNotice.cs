using System;
using System.Net;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

internal sealed class DiscordNotice
{
    internal string CampaignId;
    internal string Name;
    internal string Content;
    internal string Variable { get { return "PF2E_DISCORD_WEBHOOK_" + CampaignId.ToUpperInvariant().Replace('-', '_'); } }

    private sealed class Session
    {
        public string id { get; set; }
        public string campaign { get; set; }
        public int order { get; set; }
    }

    private static Session[] Sessions(string module)
    {
        const string prefix = "export const SESSIONS = ";
        int start = module.IndexOf(prefix, StringComparison.Ordinal);
        if (start < 0) return null;
        string json = module.Substring(start + prefix.Length).TrimEnd().TrimEnd(';');
        return new JavaScriptSerializer { MaxJsonLength = Int32.MaxValue }.Deserialize<Session[]>(json);
    }

    internal static DiscordNotice[] Announcements(string before, string after, Campaign[] catalogue)
    {
        var previous = Sessions(before);
        var current = Sessions(after);
        if (previous == null || current == null) return new DiscordNotice[0];
        var notices = new System.Collections.Generic.List<DiscordNotice>();
        foreach (var campaign in catalogue)
        {
            if (campaign.status != "In progress" || !Regex.IsMatch(campaign.id, @"\A[a-z][a-z0-9-]*\z")) continue;
            var latest = current.Where(s => s.campaign == campaign.id).OrderByDescending(s => s.order).FirstOrDefault();
            if (latest == null || previous.Any(p => p.campaign == campaign.id &&
                (p.id == latest.id || p.order >= latest.order))) continue;
            notices.Add(new DiscordNotice { CampaignId = campaign.id, Name = campaign.name, Content = Message(latest) });
        }
        return notices.ToArray();
    }

    private static string Message(Session latest)
    {
        string timeline = "https://piper93.github.io/pathfinder-timeline/index.html?campaign=" + Uri.EscapeDataString(latest.campaign);
        string summary = timeline + "&view=sessions&session=" + Uri.EscapeDataString(latest.id);
        return "Session " + latest.order + " is ready! The site may take a few minutes to update.\n"
            + "[Campaign timeline](<" + timeline + ">) · [Read the session summary](<" + summary + ">)";
    }

    internal static bool Valid(string url)
    {
        return url != null && Regex.IsMatch(url, @"\Ahttps://discord\.com/api/webhooks/[0-9]+/[A-Za-z0-9_-]+\z");
    }

    internal static bool Send(string url, string announcement)
    {
        if (!Valid(url)) return false;
        try
        {
            // Older .NET Framework defaults can omit TLS 1.2.
            if (ServicePointManager.SecurityProtocol != 0)
                ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            var request = (HttpWebRequest)WebRequest.Create(url + "?wait=true");
            request.Method = "POST";
            request.AllowAutoRedirect = false;
            request.Timeout = request.ReadWriteTimeout = 10000;
            request.ContentType = "application/json";
            request.UserAgent = "CampaignEditor/1.0";
            var payload = new { content = announcement, allowed_mentions = new { parse = new string[0] } };
            byte[] data = Encoding.UTF8.GetBytes(new JavaScriptSerializer().Serialize(payload));
            request.ContentLength = data.Length;
            using (var stream = request.GetRequestStream()) stream.Write(data, 0, data.Length);
            using (var response = (HttpWebResponse)request.GetResponse())
                return response.StatusCode == HttpStatusCode.OK;
        }
        catch (WebException error)
        {
            if (error.Response != null) error.Response.Dispose();
            return false;
        }
        catch (Exception)
        {
            // Never expose a webhook token in error text or report a completed push as failed.
            return false;
        }
    }
}
