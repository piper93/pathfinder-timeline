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
    public override string ToString() { return name; }
}

internal sealed class CampaignForm : Form
{
    private readonly ComboBox campaigns = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
    private readonly Label folder = new Label { AutoSize = true };
    private readonly Label details = new Label { AutoSize = true, ForeColor = Color.FromArgb(55, 66, 79) };
    private readonly Label feedback = new Label { AutoSize = true, MaximumSize = new Size(570, 0) };
    private readonly Button create = new Button { Text = "New campaign", AutoSize = true };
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
        ClientSize = new Size(640, 310);
        MinimumSize = new Size(590, 320);
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(20), AutoScroll = true, ColumnCount = 1, RowCount = 7 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (int i = 0; i < layout.RowCount; i++) layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        var title = new Label { Text = "Campaigns", Font = new Font(Font.FontFamily, 19, FontStyle.Bold), AutoSize = true };
        var browse = new Button { Text = "Choose archive folder", AutoSize = true };
        create.Enabled = false;
        layout.Controls.Add(title);
        layout.Controls.Add(browse);
        layout.Controls.Add(folder);
        layout.Controls.Add(campaigns);
        layout.Controls.Add(details);
        layout.Controls.Add(create);
        layout.Controls.Add(feedback);
        Controls.Add(layout);
        browse.Click += delegate { ChooseFolder(); };
        campaigns.SelectedIndexChanged += delegate { ShowSelection(); };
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
        details.Text = campaign == null ? "" : campaign.id + "  |  " + campaign.status;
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
        AcceptButton = save;
        CancelButton = cancel;
    }

    private static void AddRow(TableLayoutPanel layout, int row, string label, Control field)
    {
        layout.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left }, 0, row);
        layout.Controls.Add(field, 1, row);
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
