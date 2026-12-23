using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

internal sealed class ArchiveGit
{
    internal sealed class Change
    {
        internal string Status;
        internal string Path;
        internal string OriginalPath;
    }

    internal sealed class Target
    {
        internal string Remote;
        internal string Branch;
        internal bool HasUpstream;
        public override string ToString() { return Remote + "/" + Branch; }
    }

    private sealed class Result
    {
        internal int Code;
        internal string Output;
        internal string Errors;
    }

    private readonly string archive;

    internal ArchiveGit(string archive)
    {
        this.archive = Path.GetFullPath(archive).TrimEnd(Path.DirectorySeparatorChar);
        var root = Path.GetFullPath(Require(Run("rev-parse", "--show-toplevel")).Trim()).TrimEnd(Path.DirectorySeparatorChar);
        if (!String.Equals(root, this.archive, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Choose the root of the archive Git checkout.");
    }

    internal string Branch
    {
        get {
            var result = Run("symbolic-ref", "--quiet", "--short", "HEAD");
            return result.Code == 0 ? result.Output.Trim() : null;
        }
    }

    internal Target PushTarget(string branch)
    {
        if (branch == null) return null;
        var remote = Run("config", "--get", "branch." + branch + ".remote");
        var merge = Run("config", "--get", "branch." + branch + ".merge");
        const string heads = "refs/heads/";
        if (remote.Code == 0 && merge.Code == 0)
        {
            string reference = merge.Output.Trim();
            if (!reference.StartsWith(heads, StringComparison.Ordinal) || remote.Output.Trim() == ".") return null;
            return new Target { Remote = remote.Output.Trim(), Branch = reference.Substring(heads.Length), HasUpstream = true };
        }
        var remotes = Require(Run("remote")).Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
        return Array.IndexOf(remotes, "origin") >= 0 ? new Target { Remote = "origin", Branch = branch } : null;
    }

    internal string Snapshot()
    {
        return Require(Run("status", "--porcelain=v1", "-z", "--untracked-files=all"));
    }

    internal static List<Change> ParseChanges(string snapshot)
    {
        var result = new List<Change>();
        var lines = snapshot.Split(new[] { '\0' }, StringSplitOptions.RemoveEmptyEntries);
        for (int index = 0; index < lines.Length; index++)
        {
            var line = lines[index];
            var change = new Change { Status = line.Substring(0, 2), Path = line.Substring(3) };
            if (change.Status.IndexOfAny(new[] { 'R', 'C' }) >= 0 && index + 1 < lines.Length)
                change.OriginalPath = lines[++index];
            result.Add(change);
        }
        return result;
    }

    internal string Diff(Change change)
    {
        if (change.Status == "??")
        {
            var untracked = Run("diff", "--no-index", "--no-ext-diff", "--no-textconv", "--", "/dev/null", "./" + change.Path);
            return untracked.Code == 1 ? untracked.Output : Require(untracked);
        }

        bool hasHead = Run("rev-parse", "--verify", "HEAD").Code == 0;
        var arguments = new List<string> { "diff", "--no-ext-diff", "--no-textconv" };
        if (hasHead) arguments.Add("HEAD");
        else arguments.Add("--cached");
        arguments.Add("--");
        arguments.Add(change.Path);
        if (change.OriginalPath != null) arguments.Add(change.OriginalPath);
        var diff = Require(Run(arguments.ToArray()));
        if (!hasHead) diff += Require(Run("diff", "--no-ext-diff", "--no-textconv", "--", change.Path));
        return diff;
    }

    internal string CommitAll(string branch, string snapshot, string message)
    {
        if (String.IsNullOrWhiteSpace(message)) throw new InvalidOperationException("Enter a commit message.");
        if (Branch != branch || branch == null || Snapshot() != snapshot)
            throw new InvalidOperationException("The branch or file list changed. Refresh and review the changes again.");
        if (ParseChanges(snapshot).Exists(change => Regex.IsMatch(change.Status, "^(DD|AU|UD|UA|DU|AA|UU)$")))
            throw new InvalidOperationException("Resolve the merge conflicts before committing.");
        Require(Run("add", "-A", "--", "."));
        return Require(Run("commit", "-m", message.Trim()));
    }

    internal DiscordNotice[] Announcements(string before, string after, Func<Campaign[]> catalogue)
    {
        try
        {
            var oldData = Run("show", before + ":js/session-data.js");
            var newData = Run("show", after + ":js/session-data.js");
            if (oldData.Code != 0 || newData.Code != 0 || oldData.Output == newData.Output) return new DiscordNotice[0];
            // The editor loads the working catalogue. Only trust it for a matching revision.
            if (Run("diff", "--quiet", after, "--", "js/campaign-catalogue.js",
                "data/campaign-editor/managed-campaigns.js", "data/campaign-editor/completed-campaigns.js").Code != 0)
                return new DiscordNotice[0];
            return DiscordNotice.Announcements(oldData.Output, newData.Output, catalogue());
        }
        catch (Exception)
        {
            // Missing or unreadable archive data must never block a normal push.
            return new DiscordNotice[0];
        }
    }

    internal string Push(string branch, Target target)
    {
        var current = PushTarget(Branch);
        if (Branch != branch || current == null || current.Remote != target.Remote || current.Branch != target.Branch || current.HasUpstream != target.HasUpstream)
            throw new InvalidOperationException("The branch or push destination changed. Refresh and review it again.");
        var arguments = new List<string> { "push", "--porcelain" };
        if (!target.HasUpstream) arguments.Add("--set-upstream");
        arguments.Add("--");
        arguments.Add(target.Remote);
        arguments.Add("refs/heads/" + branch + ":refs/heads/" + target.Branch);
        var result = Run(arguments.ToArray());
        Require(result);
        return BranchUpdate(result.Output, branch, target.Branch);
    }

    internal static string BranchUpdate(string output, string branch, string destination)
    {
        // Only count an update to this branch, ignoring up-to-date refs and followed tags.
        foreach (string line in output.Split('\n'))
        {
            string[] fields = line.Split('\t');
            if (fields.Length >= 3 && fields[1] == "refs/heads/" + branch + ":refs/heads/" + destination)
                return fields[0] == " " || fields[0] == "*" || fields[0] == "+" ? fields[2].Trim() : null;
        }
        return null;
    }

    private static string Require(Result result)
    {
        if (result.Code == 0) return result.Output;
        string message = (result.Errors + "\n" + result.Output).Trim();
        throw new InvalidOperationException(String.IsNullOrWhiteSpace(message) ? "Git exited with code " + result.Code + "." : message);
    }

    private Result Run(params string[] arguments)
    {
        string command = "--no-pager --literal-pathspecs -c core.quotepath=false";
        foreach (string argument in arguments) command += " " + Quote(argument);
        var start = new ProcessStartInfo("git.exe", command) {
            WorkingDirectory = archive, UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8
        };
        start.EnvironmentVariables["GIT_TERMINAL_PROMPT"] = "0";
        using (Process process = Process.Start(start))
        {
            Task<string> output = process.StandardOutput.ReadToEndAsync();
            Task<string> errors = process.StandardError.ReadToEndAsync();
            process.StandardInput.Close();
            process.WaitForExit();
            return new Result { Code = process.ExitCode, Output = output.Result, Errors = errors.Result };
        }
    }

    private static string Quote(string argument)
    {
        return "\"" + Regex.Replace(argument, "(\\\\*)(\"|$)", match =>
            match.Groups[1].Value + match.Groups[1].Value + (match.Groups[2].Value == "\"" ? "\\\"" : "")) + "\"";
    }
}
