using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;

internal sealed class Campaign
{
    public string id { get; set; }
    public string name { get; set; }
    public string status { get; set; }
    public string colour { get; set; }
    public override string ToString() { return name; }
}

internal sealed class CampaignForm : Form
{
    private readonly ComboBox campaigns = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
    private readonly Label folder = new Label { AutoEllipsis = true, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };
    private readonly Label details = new Label { AutoSize = true, BackColor = Color.Transparent };
    private readonly Label bannerName = new Label { AutoEllipsis = true, BackColor = Color.Transparent };
    private readonly Panel banner = new Panel { Dock = DockStyle.Fill, Height = 94 };
    private Color accent = ArchiveTheme.Blue;
    private readonly Label feedback = new Label { AutoSize = true, MaximumSize = new Size(570, 0) };
    private readonly Button review = new Button { Text = "Review changes", AutoSize = true, Enabled = false };
    private readonly Button create = new Button { Text = "New campaign", AutoSize = true };
    private readonly Button npcs = new Button { Text = "Important NPCs", AutoSize = true, Enabled = false };
    private readonly Button characters = new Button { Text = "Player Characters", AutoSize = true, Enabled = false };
    private readonly Button sessions = new Button { Text = "Session Notes", AutoSize = true, Enabled = false };
    private readonly Button timeline = new Button { Text = "Timeline", AutoSize = true, Enabled = false };
    private readonly JavaScriptSerializer json = new JavaScriptSerializer();
    private string archive;
    private static readonly string Settings = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PathfinderCampaignEditor", "archive.txt");

    internal CampaignForm()
    {
        Text = "Pathfinder Campaign Editor";
        Font = new Font("Segoe UI", 10);
        AutoScaleMode = AutoScaleMode.Font;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(760, 480);
        MinimumSize = new Size(570, 475);
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(24), AutoScroll = true, ColumnCount = 1, RowCount = 6 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (int i = 0; i < layout.RowCount; i++) layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var toolbar = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 3, RowCount = 1 };
        toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        var title = new Label { Text = "CAMPAIGNS", Font = new Font(Font.FontFamily, 19, FontStyle.Bold), AutoSize = true, Anchor = AnchorStyles.Left };
        var browse = new Button { Text = "Choose archive folder", AutoSize = true, Anchor = AnchorStyles.Right };
        toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        toolbar.Controls.Add(title, 0, 0);
        toolbar.Controls.Add(review, 1, 0);
        toolbar.Controls.Add(browse, 2, 0);

        var picker = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 2, RowCount = 1, Margin = new Padding(0, 10, 0, 12) };
        picker.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        picker.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        campaigns.AccessibleName = "Campaign";
        campaigns.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        create.Enabled = false;
        create.Tag = "primary";
        picker.Controls.Add(campaigns, 0, 0);
        picker.Controls.Add(create, 1, 0);

        banner.Margin = new Padding(3, 0, 3, 12);
        bannerName.Font = new Font(Font.FontFamily, 19, FontStyle.Bold);
        bannerName.SetBounds(19, 14, 600, 36);
        bannerName.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        details.Location = new Point(21, 57);
        banner.Controls.Add(bannerName);
        banner.Controls.Add(details);
        banner.Resize += delegate { bannerName.Width = Math.Max(0, banner.ClientSize.Width - 38); };
        banner.Paint += delegate(object sender, PaintEventArgs args) {
            var bounds = banner.ClientRectangle;
            if (SystemInformation.HighContrast || bounds.Width == 0 || bounds.Height == 0) return;
            using (var brush = new System.Drawing.Drawing2D.LinearGradientBrush(bounds,
                ArchiveTheme.Blend(ArchiveTheme.Panel, accent, 0.38), ArchiveTheme.Field, 0f))
                args.Graphics.FillRectangle(brush, bounds);
            using (var stripe = new SolidBrush(accent)) args.Graphics.FillRectangle(stripe, 0, 0, 5, bounds.Height);
        };

        var actions = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 2, RowCount = 2 };
        actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        actions.Controls.Add(timeline, 0, 0);
        actions.Controls.Add(sessions, 1, 0);
        actions.Controls.Add(characters, 0, 1);
        actions.Controls.Add(npcs, 1, 1);

        layout.Controls.Add(toolbar);
        folder.Height = 23;
        layout.Controls.Add(folder);
        layout.Controls.Add(picker);
        layout.Controls.Add(banner);
        layout.Controls.Add(actions);
        layout.Controls.Add(feedback);
        Controls.Add(layout);
        ArchiveTheme.Apply(this);
        if (!SystemInformation.HighContrast) folder.ForeColor = ArchiveTheme.Muted;
        foreach (Button action in new[] { timeline, sessions, characters, npcs })
        {
            action.Dock = DockStyle.Fill;
            action.Height = 53;
            action.AutoSize = false;
            action.TextAlign = ContentAlignment.MiddleLeft;
            action.Font = new Font(Font.FontFamily, 11, FontStyle.Bold);
        }
        review.Click += delegate { OpenGitReview(); };
        browse.Click += delegate { ChooseFolder(); };
        campaigns.SelectedIndexChanged += delegate { ShowSelection(); };
        npcs.Click += delegate { OpenNpcs(); };
        characters.Click += delegate { OpenCharacters(); };
        sessions.Click += delegate { OpenSessions(); };
        timeline.Click += delegate { OpenTimeline(); };
        create.Click += delegate { CreateCampaign(); };
        Shown += delegate { LoadArchive(); };
    }

    private static bool IsArchive(string path)
    {
        return !String.IsNullOrEmpty(path) && File.Exists(Path.Combine(path, "index.html"))
            && File.Exists(Path.Combine(path, ".campaign-editor", "campaign-operations.mjs"));
    }

    private void LoadArchive()
    {
        try { if (File.Exists(Settings)) archive = File.ReadAllText(Settings).Trim(); }
        catch (IOException) { }
        if (!IsArchive(archive)) archive = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", ".."));
        if (!IsArchive(archive)) archive = null;
        RefreshCampaigns(null);
    }

    private void ChooseFolder()
    {
        using (var dialog = new FolderBrowserDialog { Description = "Choose the Pathfinder timeline repository", SelectedPath = archive ?? "" })
        {
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            if (!IsArchive(dialog.SelectedPath))
            {
                feedback.Text = "Choose the archive folder that contains index.html and .campaign-editor.";
                return;
            }
            archive = dialog.SelectedPath;
            RefreshCampaigns(null);
        }
    }

    private string Run(string operation, object input)
    {
        var start = new ProcessStartInfo("node.exe", ".campaign-editor/campaign-operations.mjs " + operation) {
            WorkingDirectory = archive, UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8
        };
        using (Process process = Process.Start(start))
        {
            Task<string> output = process.StandardOutput.ReadToEndAsync();
            Task<string> errors = process.StandardError.ReadToEndAsync();
            if (input != null)
            {
                byte[] bytes = Encoding.UTF8.GetBytes(json.Serialize(input));
                process.StandardInput.BaseStream.Write(bytes, 0, bytes.Length);
            }
            process.StandardInput.Close();
            process.WaitForExit();
            if (process.ExitCode != 0) throw new InvalidOperationException(errors.Result.Trim());
            return output.Result;
        }
    }

    private void RefreshCampaigns(string selected)
    {
        create.Enabled = false;
        campaigns.Items.Clear();
        review.Enabled = archive != null;
        folder.Text = archive ?? "No archive selected";
        feedback.Text = "";
        if (archive == null) return;
        try
        {
            var list = json.Deserialize<Campaign[]>(Run("list", null));
            campaigns.Items.AddRange(list);
            var index = Array.FindIndex(list, campaign => campaign.id == selected);
            if (list.Length > 0) campaigns.SelectedIndex = index < 0 ? 0 : index;
            create.Enabled = true;
            Directory.CreateDirectory(Path.GetDirectoryName(Settings));
            File.WriteAllText(Settings, archive);
        }
        catch (System.ComponentModel.Win32Exception) { feedback.Text = "Node.js is required. Make sure node.exe is available on PATH."; }
        catch (Exception error) { feedback.Text = error.Message; }
    }

    private void ShowSelection()
    {
        var campaign = campaigns.SelectedItem as Campaign;
        timeline.Enabled = campaign != null;
        sessions.Enabled = campaign != null;
        characters.Enabled = campaign != null;
        npcs.Enabled = campaign != null;
        bannerName.Text = campaign == null ? "CHOOSE A CAMPAIGN" : campaign.name.ToUpperInvariant();
        accent = ArchiveTheme.CampaignColour(campaign == null ? null : campaign.colour);
        details.Text = campaign == null ? "" : campaign.id.ToUpperInvariant() + "   ·   " + (campaign.status == "Complete" ? "Complete" : "In Progress");
        if (!SystemInformation.HighContrast) details.ForeColor = campaign == null ? ArchiveTheme.Muted : campaign.status == "Complete"
            ? Color.FromArgb(134, 219, 168) : Color.FromArgb(255, 213, 101);
        banner.Invalidate();
    }

    private void OpenGitReview()
    {
        if (archive == null) return;
        try
        {
            using (var window = new GitReviewForm(archive, () => json.Deserialize<Campaign[]>(Run("list", null))))
                window.ShowDialog(this);
        }
        catch (Exception error)
        {
            MessageBox.Show(this, error.Message, "Git review could not be opened", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void OpenNpcs()
    {
        var campaign = campaigns.SelectedItem as Campaign;
        if (campaign == null) return;
        try
        {
            using (var editor = new NpcsForm(campaign, Run))
                editor.ShowDialog(this);
        }
        catch (Exception error)
        {
            MessageBox.Show(this, error.Message, "NPCs could not be loaded", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void OpenCharacters()
    {
        var campaign = campaigns.SelectedItem as Campaign;
        if (campaign == null) return;
        try
        {
            using (var editor = new CharactersForm(campaign, Run))
                editor.ShowDialog(this);
        }
        catch (Exception error)
        {
            MessageBox.Show(this, error.Message, "Characters could not be loaded", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void OpenSessions()
    {
        var campaign = campaigns.SelectedItem as Campaign;
        if (campaign == null) return;
        try
        {
            using (var editor = new SessionsForm(campaign, Run))
                editor.ShowDialog(this);
            RefreshCampaigns(campaign.id);
        }
        catch (Exception error)
        {
            MessageBox.Show(this, error.Message, "Sessions could not be loaded", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void OpenTimeline()
    {
        var campaign = campaigns.SelectedItem as Campaign;
        if (campaign == null) return;
        try
        {
            using (var editor = new TimelineForm(campaign, Run))
                editor.ShowDialog(this);
        }
        catch (Exception error)
        {
            MessageBox.Show(this, error.Message, "Timeline could not be loaded", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void CreateCampaign()
    {
        using (var dialog = new NewCampaignForm())
        {
            while (dialog.ShowDialog(this) == DialogResult.OK)
            {
                try
                {
                    var campaign = json.Deserialize<Campaign>(Run("create", new {
                        name = dialog.CampaignName, id = dialog.ShortId, colour = dialog.HexColour, calendar = dialog.Calendar
                    }));
                    RefreshCampaigns(campaign.id);
                    feedback.Text = "Created " + campaign.name + ". Refresh the local campaign selection page to preview it.";
                    return;
                }
                catch (Exception error) { MessageBox.Show(this, error.Message, "Campaign could not be created", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
            }
        }
    }
}

internal sealed class NewCampaignForm : Form
{
    private readonly TextBox campaignName = new TextBox { Dock = DockStyle.Fill, MaxLength = 100 };
    private readonly TextBox shortId = new TextBox { Dock = DockStyle.Fill, MaxLength = 24 };
    private readonly TextBox colour = new TextBox { Text = "#792628", Width = 120, MaxLength = 7 };
    private readonly ComboBox calendar = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 190 };

    internal string CampaignName { get { return campaignName.Text.Trim(); } }
    internal string ShortId { get { return shortId.Text.Trim().ToLowerInvariant(); } }
    internal string HexColour { get { return colour.Text.Trim(); } }
    internal string Calendar { get { return calendar.SelectedIndex == 1 ? "IC" : "AR"; } }

    internal NewCampaignForm()
    {
        Text = "New campaign";
        Font = new Font("Segoe UI", 10);
        AutoScaleMode = AutoScaleMode.Font;
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        ClientSize = new Size(455, 240);
        calendar.Items.AddRange(new object[] { "Absalom Reckoning (AR)", "Imperial Calendar (IC)" });
        calendar.SelectedIndex = 0;
        var swatch = new Panel { Width = 28, Height = 25 };
        Action updateSwatch = delegate {
            swatch.BackColor = System.Text.RegularExpressions.Regex.IsMatch(HexColour, "^#[0-9a-fA-F]{6}$")
                ? ColorTranslator.FromHtml(HexColour) : SystemColors.Control;
        };
        colour.TextChanged += delegate { updateSwatch(); };
        updateSwatch();
        var colourRow = new FlowLayoutPanel { AutoSize = true };
        colourRow.Controls.AddRange(new Control[] { colour, swatch });
        var save = new Button { Text = "Create campaign", AutoSize = true, DialogResult = DialogResult.OK };
        var cancel = new Button { Text = "Cancel", AutoSize = true, DialogResult = DialogResult.Cancel };
        var buttons = new FlowLayoutPanel { AutoSize = true };
        buttons.Controls.AddRange(new Control[] { save, cancel });
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(16), ColumnCount = 2, RowCount = 6 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        AddRow(layout, 0, "Campaign name", campaignName);
        AddRow(layout, 1, "Short ID", shortId);
        AddRow(layout, 2, "Hex colour", colourRow);
        AddRow(layout, 3, "Calendar", calendar);
        layout.Controls.Add(new Label { Text = "Status starts as In Progress", AutoSize = true }, 1, 4);
        layout.Controls.Add(buttons, 1, 5);
        Controls.Add(layout);
        ArchiveTheme.Apply(this);
        AcceptButton = save;
        CancelButton = cancel;
    }

    private static void AddRow(TableLayoutPanel layout, int row, string label, Control field)
    {
        layout.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left }, 0, row);
        layout.Controls.Add(field, 1, row);
    }
}

internal sealed class TimelineEntry
{
    public string key { get; set; }
    public string revision { get; set; }
    public string name { get; set; }
    public int? year { get; set; }
    public int? month { get; set; }
    public int? day { get; set; }
    public bool historical { get; set; }
    public bool publicDuringPlay { get; set; }

    internal string PlainText
    {
        get
        {
            var breaks = System.Text.RegularExpressions.Regex.Replace(name ?? "", "<br\\s*/?>", "\n", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            return System.Net.WebUtility.HtmlDecode(System.Text.RegularExpressions.Regex.Replace(breaks, "<[^>]+>", ""));
        }
    }

    internal string FormatDate(TimelineData timeline)
    {
        if (!year.HasValue) return "?";
        string value = year.Value + " " + timeline.calendar;
        if (month.HasValue) value = timeline.months[month.Value - 1] + " " + value;
        if (day.HasValue) value = day.Value + " " + value;
        return value;
    }
}

internal sealed class TimelineData
{
    public string calendar { get; set; }
    public string[] months { get; set; }
    public TimelineEntry[] events { get; set; }
}

internal sealed class TimelineForm : Form
{
    private readonly Campaign campaign;
    private readonly Func<string, object, string> run;
    private readonly JavaScriptSerializer json = new JavaScriptSerializer();
    private readonly Label latest = new Label { Dock = DockStyle.Fill, AutoSize = true };
    private readonly ListView list = new ListView { Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true, MultiSelect = false };
    private readonly TextBox preview = new TextBox { Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical };
    private readonly Button edit = new Button { Text = "Edit selected entry", AutoSize = true, Enabled = false };
    private TimelineData data;
    private TimelineEntry lastPlayed;

    internal TimelineForm(Campaign campaign, Func<string, object, string> run)
    {
        this.campaign = campaign;
        this.run = run;
        Text = campaign.name + " — Timeline";
        Font = new Font("Segoe UI", 10);
        AutoScaleMode = AutoScaleMode.Font;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(880, 560);
        MinimumSize = new Size(640, 420);
        list.Columns.Add("Date", 150);
        list.Columns.Add("Visibility", 160);
        list.Columns.Add("Timeline entry", 520);
        list.SelectedIndexChanged += delegate {
            edit.Enabled = list.SelectedItems.Count > 0;
            preview.Text = list.SelectedItems.Count == 0 ? "" : ((TimelineEntry)list.SelectedItems[0].Tag).PlainText;
        };
        var add = new Button { Text = "Add timeline entry", AutoSize = true };
        add.Click += delegate { OpenEntry(null); };
        edit.Click += delegate { EditSelection(); };
        list.DoubleClick += delegate { EditSelection(); };
        list.KeyDown += delegate(object sender, KeyEventArgs args) {
            if (args.KeyCode != Keys.Enter) return;
            args.Handled = args.SuppressKeyPress = true;
            EditSelection();
        };
        var buttons = new FlowLayoutPanel { AutoSize = true };
        buttons.Controls.AddRange(new Control[] { add, edit });
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(16), ColumnCount = 1, RowCount = 4 };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 105));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.Controls.Add(latest);
        layout.Controls.Add(list);
        layout.Controls.Add(preview);
        layout.Controls.Add(buttons);
        Controls.Add(layout);
        ArchiveTheme.Apply(this);
        RefreshTimeline();
    }

    private void RefreshTimeline()
    {
        data = json.Deserialize<TimelineData>(run("timeline", new { id = campaign.id }));
        lastPlayed = Array.FindLast(data.events, entry => !entry.historical);
        latest.Text = lastPlayed == null ? "No played entries yet · " + data.calendar : "Latest played date: " + lastPlayed.FormatDate(data);
        list.BeginUpdate();
        list.Items.Clear();
        foreach (var entry in data.events)
        {
            string visibility = !entry.historical ? "Played" : entry.publicDuringPlay ? "Historical" : "Historical · completion only";
            var item = new ListViewItem(new[] { entry.FormatDate(data), visibility, entry.PlainText.Replace("\n", " ") }) { Tag = entry };
            list.Items.Add(item);
        }
        list.EndUpdate();
    }

    private void EditSelection()
    {
        if (list.SelectedItems.Count > 0) OpenEntry((TimelineEntry)list.SelectedItems[0].Tag);
    }

    private void OpenEntry(TimelineEntry entry)
    {
        using (var dialog = new TimelineEntryForm(data, lastPlayed, entry, campaign.id, run))
        {
            if (dialog.ShowDialog(this) == DialogResult.OK) RefreshTimeline();
        }
    }
}

internal sealed class TimelineEntryForm : Form
{
    private readonly TextBox year = new TextBox { Width = 90, MaxLength = 6 };
    private readonly ComboBox month = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 115 };
    private readonly ComboBox day = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 65 };
    private readonly CheckBox historical = new CheckBox { Text = "Historical entry", AutoSize = true };
    private readonly CheckBox hidden = new CheckBox { Text = "Hide until complete", AutoSize = true, Enabled = false };
    private readonly TextBox text = new TextBox { Dock = DockStyle.Fill, Multiline = true, ScrollBars = ScrollBars.Vertical, AcceptsReturn = true };

    internal TimelineEntryForm(TimelineData timeline, TimelineEntry lastPlayed, TimelineEntry existing, string campaignId, Func<string, object, string> run)
    {
        Text = existing == null ? "Add timeline entry" : "Edit timeline entry";
        Font = new Font("Segoe UI", 10);
        AutoScaleMode = AutoScaleMode.Font;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(560, 360);
        MinimumSize = new Size(500, 350);
        var date = existing ?? lastPlayed;
        if (date != null && date.year.HasValue) year.Text = date.year.Value.ToString();
        month.Items.Add("No month");
        month.Items.AddRange(timeline.months);
        day.Items.Add("No day");
        for (int number = 1; number <= 31; number++) day.Items.Add(number);
        month.SelectedIndex = existing != null ? existing.month ?? 0 : lastPlayed == null ? 1 : lastPlayed.month ?? 1;
        day.SelectedIndex = existing != null ? existing.day ?? 0 : lastPlayed == null ? 1 : lastPlayed.day ?? 1;
        day.Enabled = month.SelectedIndex > 0;
        month.SelectedIndexChanged += delegate {
            day.Enabled = month.SelectedIndex > 0;
            if (!day.Enabled) day.SelectedIndex = 0;
        };
        historical.CheckedChanged += delegate {
            hidden.Enabled = historical.Checked;
            if (!historical.Checked) hidden.Checked = false;
        };
        var fields = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill };
        fields.Controls.AddRange(new Control[] {
            new Label { Text = "Day", AutoSize = true }, day,
            new Label { Text = "Month", AutoSize = true }, month,
            new Label { Text = "Year (" + timeline.calendar + ")", AutoSize = true }, year
        });
        if (existing != null)
        {
            historical.Checked = existing.historical;
            hidden.Checked = existing.historical && !existing.publicDuringPlay;
            text.Text = existing.PlainText.Replace("\n", "\r\n").Replace("\r\r\n", "\r\n");
        }
        string originalText = text.Text;
        var visibility = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill };
        visibility.Controls.AddRange(new Control[] { historical, hidden });
        var save = new Button { Text = "Save entry", AutoSize = true };
        var cancel = new Button { Text = "Cancel", AutoSize = true, DialogResult = DialogResult.Cancel };
        save.Click += delegate {
            try
            {
                int parsedYear;
                int? selectedYear = null;
                if (!String.IsNullOrWhiteSpace(year.Text))
                {
                    if (!Int32.TryParse(year.Text, out parsedYear)) throw new InvalidOperationException("Enter a valid year.");
                    selectedYear = parsedYear;
                }
                run("add-timeline", new {
                    id = campaignId, year = selectedYear, month = month.SelectedIndex == 0 ? (int?)null : month.SelectedIndex,
                    day = day.SelectedIndex == 0 ? (int?)null : day.SelectedIndex, historical = historical.Checked,
                    hidden = hidden.Checked, text = text.Text, key = existing == null ? null : existing.key,
                    revision = existing == null ? null : existing.revision, keepText = existing != null && text.Text == originalText
                });
                DialogResult = DialogResult.OK;
            }
            catch (Exception error)
            {
                MessageBox.Show(this, error.Message, "Entry could not be saved", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        };
        var buttons = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill };
        buttons.Controls.AddRange(new Control[] { save, cancel });
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(14), ColumnCount = 1, RowCount = 5 };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.Controls.Add(fields);
        layout.Controls.Add(visibility);
        layout.Controls.Add(new Label { Text = "Entry text", AutoSize = true });
        layout.Controls.Add(text);
        layout.Controls.Add(buttons);
        Controls.Add(layout);
        ArchiveTheme.Apply(this);
        CancelButton = cancel;
    }
}

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new CampaignForm());
    }
}
