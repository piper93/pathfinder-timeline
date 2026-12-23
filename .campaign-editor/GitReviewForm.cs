using System;
using System.Drawing;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows.Forms;

internal sealed class GitReviewForm : Form
{
    private readonly ArchiveGit git;
    private readonly ListView files = new ListView { Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true, MultiSelect = false };
    private readonly TextBox diff = new TextBox { Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, WordWrap = false, ScrollBars = ScrollBars.Both };
    private readonly TextBox message = new TextBox { Dock = DockStyle.Fill, AccessibleName = "Commit message" };
    private readonly Label destination = new Label { AutoSize = true };
    private readonly Label feedback = new Label { Dock = DockStyle.Fill, AutoEllipsis = true };
    private readonly Button commit = new Button { Text = "Commit all changes", AutoSize = true, Tag = "primary" };
    private readonly Button push = new Button { Text = "Push commits", AutoSize = true };
    private readonly FlowLayoutPanel notify = new FlowLayoutPanel { AutoSize = true, Margin = Padding.Empty };
    private readonly Button refresh = new Button { Text = "Refresh", AutoSize = true };
    private string branch;
    private string snapshot = "";
    private ArchiveGit.Target target;
    private bool busy;
    private readonly Func<Campaign[]> catalogue;

    internal GitReviewForm(string archive, Func<Campaign[]> catalogue)
    {
        git = new ArchiveGit(archive);
        this.catalogue = catalogue;
        Text = "Review archive changes";
        Font = new Font("Segoe UI", 10);
        AutoScaleMode = AutoScaleMode.Font;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(1080, 670);
        MinimumSize = new Size(750, 480);
        files.Columns.Add("Git status", 85);
        files.Columns.Add("Path", 280);
        files.SelectedIndexChanged += delegate { ShowDiff(); };
        diff.Font = new Font("Consolas", 10);
        refresh.Click += delegate { RefreshChanges(); };
        commit.Click += async delegate { await Commit(); };
        push.Click += async delegate { await Push(); };
        message.TextChanged += delegate { UpdateButtons(); };

        var content = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34));
        content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 66));
        content.Controls.Add(files, 0, 0);
        content.Controls.Add(diff, 1, 0);
        var buttons = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill };
        buttons.Controls.AddRange(new Control[] { refresh, commit, push, notify });

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(16), ColumnCount = 1, RowCount = 7 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 25));
        layout.Controls.Add(new Label { Text = "REVIEW CHANGES", Font = new Font(Font, FontStyle.Bold), AutoSize = true });
        layout.Controls.Add(destination);
        layout.Controls.Add(content);
        layout.Controls.Add(new Label { Text = "Commit message", AutoSize = true });
        layout.Controls.Add(message);
        layout.Controls.Add(buttons);
        layout.Controls.Add(feedback);
        Controls.Add(layout);
        ArchiveTheme.Apply(this);
        RefreshChanges();
    }

    protected override void OnFormClosing(FormClosingEventArgs args)
    {
        if (busy) args.Cancel = true;
        base.OnFormClosing(args);
    }

    private void RefreshChanges()
    {
        while (notify.Controls.Count > 0) notify.Controls[0].Dispose();
        notify.Visible = false;

        try
        {
            branch = git.Branch;
            target = git.PushTarget(branch);
            snapshot = git.Snapshot();
            if (target != null)
            {
                foreach (var notice in git.Announcements("refs/remotes/" + target, "HEAD", catalogue))
                    notify.Controls.Add(new CheckBox { AutoSize = true, UseMnemonic = false,
                        Text = "Notify Discord for " + notice.Name, Tag = notice });
            }
            notify.Visible = notify.Controls.Count > 0;
            destination.Text = branch == null ? "Detached HEAD · switch to a branch to commit or push"
                : "Branch: " + branch + "   |   Push destination: " + (target == null ? "None configured" : target.ToString());
            files.Items.Clear();
            foreach (var change in ArchiveGit.ParseChanges(snapshot))
            {
                string path = change.OriginalPath == null ? change.Path : change.OriginalPath + " → " + change.Path;
                var row = new ListViewItem(new[] { change.Status == "??" ? "New" : change.Status.Trim(), path }) { Tag = change };
                files.Items.Add(row);
            }
            if (files.Items.Count > 0) files.Items[0].Selected = true;
            else diff.Text = "No uncommitted changes.";
            feedback.Text = "";
        }
        catch (Exception error)
        {
            branch = null;
            target = null;
            feedback.Text = error.Message;
        }
        UpdateButtons();
    }

    private void ShowDiff()
    {
        if (files.SelectedItems.Count == 0) { diff.Clear(); return; }
        try
        {
            var text = git.Diff((ArchiveGit.Change)files.SelectedItems[0].Tag);
            diff.Text = String.IsNullOrWhiteSpace(text) ? "Git has no text diff for this file." : text.Replace("\r\n", "\n").Replace("\n", "\r\n");
            diff.SelectionStart = 0;
        }
        catch (Exception error) { diff.Text = error.Message; }
    }

    private void UpdateButtons()
    {
        commit.Enabled = !busy && branch != null && snapshot.Length > 0 && !String.IsNullOrWhiteSpace(message.Text);
        push.Enabled = !busy && target != null;
        notify.Enabled = push.Enabled;
        refresh.Enabled = !busy;
        files.Enabled = !busy;
        message.Enabled = !busy;
    }

    private async Task Commit()
    {
        string confirmation = "Stage and commit all " + files.Items.Count + " listed changes on " + branch
            + "? This includes staged, unstaged and new files.";
        if (MessageBox.Show(this, confirmation, "Commit all changes", MessageBoxButtons.YesNo,
            MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
        string selectedBranch = branch;
        string reviewed = snapshot;
        string commitMessage = message.Text;
        await RunAction(() => git.CommitAll(selectedBranch, reviewed, commitMessage), "Committing…", true);
    }

    private async Task Push()
    {
        var selectedBranch = branch;
        var selectedTarget = target;
        if (selectedTarget == null) return;
        var selected = new Dictionary<DiscordNotice, string>();
        string preview = "";
        foreach (CheckBox option in notify.Controls)
        {
            if (!option.Checked) continue;
            var notice = (DiscordNotice)option.Tag;
            string webhook = Environment.GetEnvironmentVariable(notice.Variable, EnvironmentVariableTarget.User);
            if (!DiscordNotice.Valid(webhook) || selected.ContainsValue(webhook))
            {
                MessageBox.Show(this, "Set " + notice.Variable + " in Windows user variables to a separate Discord webhook for "
                    + notice.Name + ", or untick its notification.", "Discord setup");
                return;
            }
            selected.Add(notice, webhook);
            preview += "\n\nDiscord for " + notice.Name + " (" + notice.Variable + ")\n" + notice.Content;
        }
        string confirmation = "Push commits from " + selectedBranch + " to " + selectedTarget + "?"
            + "\n\nGitHub Pages updates only if this branch is used by your Pages deployment."
            + preview;
        if (MessageBox.Show(this, confirmation, "Push to remote", MessageBoxButtons.YesNo,
            MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
        await RunAction(() => {
            string update = git.Push(selectedBranch, selectedTarget);
            if (update == null) return "No branch update.";
            if (selected.Count == 0) return "Push successful.";
            // A stale tracking ref can include a session someone else already pushed.
            var range = System.Text.RegularExpressions.Regex.Match(update, @"^([0-9a-f]+)\.\.([0-9a-f]+)$");
            var actual = range.Success ? git.Announcements(range.Groups[1].Value, range.Groups[2].Value, catalogue)
                : new DiscordNotice[0];
            var results = new List<string>();
            foreach (var entry in selected)
            {
                var notice = entry.Key;
                bool confirmed = actual.Any(a => a.CampaignId == notice.CampaignId && a.Content == notice.Content);
                results.Add(notice.Name + (confirmed
                    ? (DiscordNotice.Send(entry.Value, notice.Content) ? " notified" : " delivery unconfirmed")
                    : " skipped (session or status changed)"));
            }
            return "Push successful. Discord — " + String.Join(", ", results);
        }, "Pushing…", false);
    }

    private async Task RunAction(Func<string> action, string pending, bool clearMessage)
    {
        busy = true;
        feedback.Text = pending;
        UpdateButtons();
        try
        {
            string result = await Task.Run(action);
            if (clearMessage) message.Clear();
            RefreshChanges();
            feedback.Text = String.IsNullOrWhiteSpace(result) ? "Done." : result.Split('\n')[0].Trim();
        }
        catch (Exception error)
        {
            RefreshChanges();
            MessageBox.Show(this, error.Message, "Git operation failed", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally
        {
            busy = false;
            UpdateButtons();
        }
    }
}
