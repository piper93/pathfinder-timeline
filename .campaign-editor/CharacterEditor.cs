using System;
using System.Drawing;
using System.Windows.Forms;
using System.Web.Script.Serialization;

internal sealed class PlayerProfile
{
    public string file { get; set; }
    public string revision { get; set; }
    public string rosterName { get; set; }
    public string name { get; set; }
    public string tokenName { get; set; }
    public string ancestry { get; set; }
    public string characterClass { get; set; }
    public string description { get; set; }
    public string portrait { get; set; }
    public string token { get; set; }
}

internal sealed class CharactersForm : Form
{
    private readonly Campaign campaign;
    private readonly Func<string, object, string> run;
    private readonly ListView list = new ListView { Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true, MultiSelect = false };
    private readonly Button edit = new Button { Text = "Edit selected character", AutoSize = true, Enabled = false };

    internal CharactersForm(Campaign campaign, Func<string, object, string> run)
    {
        this.campaign = campaign;
        this.run = run;
        Text = campaign.name + " — Player Characters";
        Font = new Font("Segoe UI", 10);
        AutoScaleMode = AutoScaleMode.Font;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(720, 440);
        MinimumSize = new Size(550, 350);
        list.Columns.Add("Full name", 225);
        list.Columns.Add("Token name", 130);
        list.Columns.Add("Ancestry", 155);
        list.Columns.Add("Class", 155);
        list.SelectedIndexChanged += delegate { edit.Enabled = list.SelectedItems.Count > 0; };
        list.DoubleClick += delegate { EditSelection(); };
        list.KeyDown += delegate(object sender, KeyEventArgs args) {
            if (args.KeyCode != Keys.Enter) return;
            args.Handled = args.SuppressKeyPress = true;
            EditSelection();
        };
        var add = new Button { Text = "Add character", AutoSize = true };
        add.Click += delegate { OpenProfile(null); };
        edit.Click += delegate { EditSelection(); };
        var buttons = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill };
        buttons.Controls.AddRange(new Control[] { add, edit });
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(16), ColumnCount = 1, RowCount = 2 };
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.Controls.Add(list);
        layout.Controls.Add(buttons);
        Controls.Add(layout);
        ArchiveTheme.Apply(this);
        RefreshCharacters();
    }

    private void RefreshCharacters()
    {
        var profiles = new JavaScriptSerializer().Deserialize<PlayerProfile[]>(run("characters", new { id = campaign.id }));
        list.BeginUpdate();
        list.Items.Clear();
        foreach (var profile in profiles)
            list.Items.Add(new ListViewItem(new[] { profile.name, profile.tokenName, profile.ancestry ?? "", profile.characterClass ?? "" }) { Tag = profile });
        list.EndUpdate();
        edit.Enabled = false;
    }

    private void EditSelection()
    {
        if (list.SelectedItems.Count > 0) OpenProfile((PlayerProfile)list.SelectedItems[0].Tag);
    }

    private void OpenProfile(PlayerProfile profile)
    {
        try
        {
            using (var editor = new CharacterForm(campaign, profile, run))
                if (editor.ShowDialog(this) == DialogResult.OK) RefreshCharacters();
        }
        catch (Exception error)
        {
            MessageBox.Show(this, error.Message, "Character could not be opened", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}

internal sealed class CharacterForm : Form
{
    private readonly TextBox fullName = new TextBox { Dock = DockStyle.Fill };
    private readonly TextBox tokenName = new TextBox { Dock = DockStyle.Fill };
    private readonly TextBox ancestry = new TextBox { Dock = DockStyle.Fill };
    private readonly TextBox characterClass = new TextBox { Dock = DockStyle.Fill };
    private readonly TextBox description = new TextBox { Dock = DockStyle.Fill, Multiline = true, AcceptsReturn = true, ScrollBars = ScrollBars.Vertical };
    private string portraitFile;
    private string tokenFile;

    internal CharacterForm(Campaign campaign, PlayerProfile existing, Func<string, object, string> run)
    {
        Text = existing == null ? "Add player character" : "Edit " + existing.name;
        Font = new Font("Segoe UI", 10);
        AutoScaleMode = AutoScaleMode.Font;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(650, 445);
        MinimumSize = new Size(530, 420);
        if (existing != null)
        {
            fullName.Text = existing.name;
            tokenName.Text = existing.tokenName;
            ancestry.Text = existing.ancestry ?? "";
            characterClass.Text = existing.characterClass ?? "";
            description.Text = System.Text.RegularExpressions.Regex.Replace(existing.description ?? "", "\r?\n", "\r\n");
        }

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(16), ColumnCount = 2, RowCount = 8 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 170));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (int row = 0; row < 8; row++)
            layout.RowStyles.Add(new RowStyle(row == 6 ? SizeType.Percent : SizeType.AutoSize, row == 6 ? 100 : 0));

        AddRow(layout, 0, "Full name", fullName);
        AddRow(layout, 1, "Token name", tokenName);
        AddRow(layout, 2, "Ancestry", ancestry);
        AddRow(layout, 3, "Class", characterClass);
        AddRow(layout, 4, "Profile image", ImagePicker(existing == null ? null : existing.portrait, path => portraitFile = path));
        AddRow(layout, 5, "Banner token", ImagePicker(existing == null ? null : existing.token, path => tokenFile = path));
        AddRow(layout, 6, "Short description", description);
        var save = new Button { Text = "Save character", AutoSize = true };
        var cancel = new Button { Text = "Cancel", AutoSize = true, DialogResult = DialogResult.Cancel };
        var buttons = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill };
        buttons.Controls.AddRange(new Control[] { save, cancel });
        layout.Controls.Add(buttons, 1, 7);
        Controls.Add(layout);
        ArchiveTheme.Apply(this);
        CancelButton = cancel;

        save.Click += delegate {
            try
            {
                run("save-character", new {
                    campaign = campaign.id, file = existing == null ? null : existing.file,
                    revision = existing == null ? null : existing.revision,
                    rosterName = existing == null ? null : existing.rosterName,
                    name = fullName.Text, tokenName = tokenName.Text, ancestry = ancestry.Text,
                    characterClass = characterClass.Text, description = description.Text,
                    portraitFile = portraitFile, tokenFile = tokenFile
                });
                DialogResult = DialogResult.OK;
            }
            catch (Exception error)
            {
                MessageBox.Show(this, error.Message, "Character could not be saved", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        };
    }

    private Control ImagePicker(string current, Action<string> choose)
    {
        var row = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 2, RowCount = 1 };
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        row.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        var path = new TextBox { Dock = DockStyle.Fill, ReadOnly = true, Text = current ?? "" };
        var browse = new Button { Text = "Choose file…", AutoSize = true };
        browse.Click += delegate {
            using (var dialog = new OpenFileDialog { Filter = "Images (*.png;*.jpg;*.jpeg;*.webp)|*.png;*.jpg;*.jpeg;*.webp", CheckFileExists = true })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                path.Text = dialog.FileName;
                choose(dialog.FileName);
            }
        };
        row.Controls.Add(path);
        row.Controls.Add(browse);
        return row;
    }

    private static void AddRow(TableLayoutPanel layout, int row, string label, Control field)
    {
        layout.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Top | AnchorStyles.Left }, 0, row);
        layout.Controls.Add(field, 1, row);
    }
}
