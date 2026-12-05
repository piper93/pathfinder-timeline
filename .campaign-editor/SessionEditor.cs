using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using System.Windows.Forms;

internal sealed class Session
{
    public string file { get; set; }
    public string title { get; set; }
    public string realDate { get; set; }
    public string markdown { get; set; }
    public string revision { get; set; }
    public string[] relatedNpcIds { get; set; }
    public int order { get; set; }
    public bool finalSession { get; set; }
}

internal sealed class SessionsForm : Form
{
    private readonly Campaign campaign;
    private readonly Func<string, object, string> run;
    private readonly JavaScriptSerializer json = new JavaScriptSerializer();
    private readonly ListView list = new ListView { Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true, MultiSelect = false };
    private readonly Button edit = new Button { Text = "Edit selected session", AutoSize = true, Enabled = false };
    private int nextOrder;

    internal SessionsForm(Campaign campaign, Func<string, object, string> run)
    {
        this.campaign = campaign;
        this.run = run;
        Text = campaign.name + " — Session Notes";
        Font = new Font("Segoe UI", 10);
        AutoScaleMode = AutoScaleMode.Font;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(720, 480);
        MinimumSize = new Size(540, 350);
        list.Columns.Add("Session", 90);
        list.Columns.Add("Play date", 120);
        list.Columns.Add("Title", 460);
        list.SelectedIndexChanged += delegate { edit.Enabled = list.SelectedItems.Count > 0; };
        list.DoubleClick += delegate { EditSelection(); };
        list.KeyDown += delegate(object sender, KeyEventArgs args) {
            if (args.KeyCode != Keys.Enter) return;
            args.Handled = args.SuppressKeyPress = true;
            EditSelection();
        };
        var add = new Button { Text = "Add session", AutoSize = true };
        add.Click += delegate { OpenSession(null); };
        edit.Click += delegate { EditSelection(); };
        var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true };
        actions.Controls.AddRange(new Control[] { add, edit });
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(16), ColumnCount = 1, RowCount = 2 };
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.Controls.Add(list);
        layout.Controls.Add(actions);
        Controls.Add(layout);
        ArchiveTheme.Apply(this);
        RefreshSessions();
    }

    private void RefreshSessions()
    {
        var sessions = json.Deserialize<Session[]>(run("sessions", new { id = campaign.id }));
        list.BeginUpdate();
        list.Items.Clear();
        nextOrder = 1;
        foreach (var session in sessions)
        {
            list.Items.Add(new ListViewItem(new[] { session.order.ToString("D2"), session.realDate ?? "", session.title }) { Tag = session });
            nextOrder = Math.Max(nextOrder, session.order + 1);
        }
        list.EndUpdate();
        edit.Enabled = false;
    }

    private void EditSelection()
    {
        if (list.SelectedItems.Count > 0) OpenSession((Session)list.SelectedItems[0].Tag);
    }

    private void OpenSession(Session session)
    {
        try
        {
            using (var editor = new SessionForm(campaign, session, nextOrder, run))
                if (editor.ShowDialog(this) == DialogResult.OK) RefreshSessions();
        }
        catch (Exception error)
        {
            MessageBox.Show(this, error.Message, "Session could not be opened", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}

internal sealed class SessionForm : Form
{
    private sealed class Person
    {
        internal readonly string Name;
        internal readonly string Id;
        internal Person(string name, string id) { Name = name; Id = id; }
        public override string ToString() { return Name; }
    }

    private readonly TextBox markdown = new TextBox {
        Multiline = true, AcceptsReturn = true, ScrollBars = ScrollBars.Vertical, Dock = DockStyle.Fill
    };
    private readonly DateTimePicker playDate = new DateTimePicker {
        Format = DateTimePickerFormat.Custom, CustomFormat = "dd MMM yyyy", ShowCheckBox = true, Width = 155
    };
    private readonly CheckedListBox people = new CheckedListBox { CheckOnClick = true, Dock = DockStyle.Fill, IntegralHeight = false };
    private readonly HashSet<string> checkedIds;
    private readonly Timer refresh = new Timer { Interval = 350 };

    internal SessionForm(Campaign campaign, Session existing, int nextOrder, Func<string, object, string> run)
    {
        Text = existing == null ? "Add session" : "Edit session " + existing.order.ToString("D2");
        Font = new Font("Segoe UI", 10);
        AutoScaleMode = AutoScaleMode.Font;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(1000, 650);
        MinimumSize = new Size(750, 490);
        checkedIds = new HashSet<string>(existing == null ? new string[0] : existing.relatedNpcIds);
        DateTime storedDate;
        bool hasDate = existing != null && DateTime.TryParseExact(existing.realDate, "yyyy-MM-dd",
            CultureInfo.InvariantCulture, DateTimeStyles.None, out storedDate);
        if (hasDate) playDate.Value = DateTime.ParseExact(existing.realDate, "yyyy-MM-dd", CultureInfo.InvariantCulture);
        playDate.Checked = hasDate;

        var prompt = "# Session " + nextOrder.ToString("D2") + " — Title\r\n\r\n"
            + "## Session Recap\r\n\r\n\r\n## Key Events\r\n\r\n\r\n"
            + "## People Encountered\r\n\r\n\r\n## Places Visited\r\n";
        markdown.Text = existing == null ? prompt : Regex.Replace(existing.markdown, "\r?\n", "\r\n");
        markdown.Font = new Font("Consolas", 10);
        refresh.Tick += delegate { refresh.Stop(); RefreshPeople(); };
        markdown.TextChanged += delegate { refresh.Stop(); refresh.Start(); };
        RefreshPeople();

        var header = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill };
        header.Controls.AddRange(new Control[] { new Label { Text = "Play date (required)", AutoSize = true, Padding = new Padding(0, 5, 0, 0) }, playDate });
        var npcs = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
        npcs.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        npcs.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        npcs.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        npcs.Controls.Add(new Label { Text = "Important NPCs", AutoSize = true, Font = new Font(Font, FontStyle.Bold) });
        npcs.Controls.Add(new Label { Text = "Check people to link when their profiles are available.", AutoSize = true, MaximumSize = new Size(230, 0) });
        npcs.Controls.Add(people);
        var foundryPath = new TextBox { Dock = DockStyle.Fill, ReadOnly = true, AccessibleName = "Optional Foundry text export" };
        var chooseLog = new Button { Text = "Choose Foundry log…", AutoSize = true };
        var clearLog = new Button { Text = "Clear", AutoSize = true, Enabled = false };
        var foundry = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 3, RowCount = 1 };
        foundry.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        foundry.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        foundry.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        foundry.Controls.Add(foundryPath);
        foundry.Controls.Add(chooseLog);
        foundry.Controls.Add(clearLog);
        chooseLog.Click += delegate {
            using (var picker = new OpenFileDialog { Filter = "Foundry text export (*.txt)|*.txt", CheckFileExists = true })
            {
                if (picker.ShowDialog(this) != DialogResult.OK) return;
                foundryPath.Text = picker.FileName;
                clearLog.Enabled = true;
            }
        };
        clearLog.Click += delegate { foundryPath.Clear(); clearLog.Enabled = false; };
        var save = new Button { Text = "Save session", AutoSize = true };
        var cancel = new Button { Text = "Cancel", AutoSize = true, DialogResult = DialogResult.Cancel };
        var finalSession = new CheckBox { Text = "Final session of campaign", AutoSize = true,
            Checked = existing != null && existing.finalSession, Enabled = campaign.status != "Complete" };
        var buttons = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill };
        buttons.Controls.AddRange(new Control[] { finalSession, save, cancel });
        save.Click += delegate {
            try
            {
                refresh.Stop();
                RefreshPeople();
                if (!playDate.Checked) throw new InvalidOperationException("Choose the real-world play date.");
                var related = new List<string>();
                foreach (Person person in people.CheckedItems) related.Add(person.Id);
                bool completing = finalSession.Enabled && finalSession.Checked;
                if (completing && MessageBox.Show(this,
                    "Mark this campaign Complete? Completion-only history will become visible on the local site.",
                    "Complete campaign", MessageBoxButtons.YesNo, MessageBoxIcon.Question,
                    MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
                run("save-session", new {
                    id = campaign.id, file = existing == null ? null : existing.file,
                    revision = existing == null ? null : existing.revision,
                    realDate = playDate.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                    markdown = markdown.Text, relatedNpcIds = related, finalSession = completing, foundryLog = foundryPath.Text
                });
                if (completing) campaign.status = "Complete";
                DialogResult = DialogResult.OK;
            }
            catch (Exception error)
            {
                MessageBox.Show(this, error.Message, "Session could not be saved", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        };
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(16), ColumnCount = 2, RowCount = 5 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 245));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.Controls.Add(header, 0, 0);
        layout.SetColumnSpan(header, 2);
        layout.Controls.Add(new Label { Text = "Session Markdown · optional in-world date line goes below the title", AutoSize = true }, 0, 1);
        layout.Controls.Add(markdown, 0, 2);
        layout.Controls.Add(npcs, 1, 2);
        if (existing == null)
        {
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.Controls.Add(foundry, 0, 3);
            layout.SetColumnSpan(foundry, 2);
        }
        layout.Controls.Add(buttons, 0, existing == null ? 4 : 3);
        Controls.Add(layout);
        ArchiveTheme.Apply(this);
        CancelButton = cancel;
        FormClosed += delegate { refresh.Dispose(); };
    }

    private void RefreshPeople()
    {
        var visible = new HashSet<string>();
        for (int i = 0; i < people.Items.Count; i++)
        {
            var person = (Person)people.Items[i];
            if (people.GetItemChecked(i)) checkedIds.Add(person.Id);
            else checkedIds.Remove(person.Id);
        }
        people.BeginUpdate();
        people.Items.Clear();
        var section = Regex.Match(markdown.Text.Replace("\r\n", "\n"),
            @"^## People Encountered[ \t]*\n([\s\S]*?)(?=^#{1,2} |\z)", RegexOptions.Multiline | RegexOptions.IgnoreCase);
        foreach (Match bullet in Regex.Matches(section.Groups[1].Value, @"^[ \t]*[-*+][ \t]+([^\n]+)", RegexOptions.Multiline))
        {
            string name = Regex.Split(bullet.Groups[1].Value, @"\s+[–—-]\s+")[0];
            name = Regex.Replace(name, @"\s+\(important\)\s*$", "", RegexOptions.IgnoreCase).Replace("*", "").Trim();
            string id = Regex.Replace(name.Normalize(NormalizationForm.FormKD).ToLowerInvariant(), "[^a-z0-9]+", "-").Trim('-');
            if (id.Length > 0 && visible.Add(id)) people.Items.Add(new Person(name, id), checkedIds.Contains(id));
        }
        foreach (string id in checkedIds)
            if (visible.Add(id)) people.Items.Add(new Person(id + " (existing reference)", id), true);
        people.EndUpdate();
    }
}
