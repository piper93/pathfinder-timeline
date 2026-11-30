using System;
using System.Drawing;
using System.Web.Script.Serialization;
using System.Windows.Forms;

internal sealed class NpcProfile
{
    public string file { get; set; }
    public string revision { get; set; }
    public string id { get; set; }
    public string name { get; set; }
    public string descriptor { get; set; }
    public string icon { get; set; }
    public string relationship { get; set; }
    public string description { get; set; }
    public bool hidden { get; set; }
    public int[] orders { get; set; }
}

internal sealed class NpcProfiles
{
    public NpcProfile[] existing { get; set; }
    public NpcProfile[] pending { get; set; }
}

internal sealed class NpcsForm : Form
{
    private readonly Campaign campaign;
    private readonly Func<string, object, string> run;
    private readonly ListView existing = ProfileList("Name", "Visibility", "Relationship");
    private readonly ListView pending = ProfileList("Name", "Referenced in sessions");
    private readonly Button edit = new Button { Text = "Edit selected profile", AutoSize = true, Enabled = false };
    private readonly Button createPending = new Button { Text = "Create from selected reference", AutoSize = true, Enabled = false };

    internal NpcsForm(Campaign campaign, Func<string, object, string> run)
    {
        this.campaign = campaign;
        this.run = run;
        Text = campaign.name + " — Important NPCs";
        Font = new Font("Segoe UI", 10);
        AutoScaleMode = AutoScaleMode.Font;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(720, 610);
        MinimumSize = new Size(530, 450);
        existing.SelectedIndexChanged += delegate { edit.Enabled = existing.SelectedItems.Count > 0; };
        pending.SelectedIndexChanged += delegate { createPending.Enabled = pending.SelectedItems.Count > 0; };
        BindOpen(existing, edit);
        BindOpen(pending, createPending);
        var add = new Button { Text = "Create NPC from scratch", AutoSize = true };
        add.Click += delegate { OpenProfile(null); };
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(16), ColumnCount = 1, RowCount = 7 };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.Controls.Add(new Label { Text = "Existing profiles", AutoSize = true });
        layout.Controls.Add(existing);
        layout.Controls.Add(edit);
        layout.Controls.Add(new Label { Text = "Marked important · no profile yet", AutoSize = true });
        layout.Controls.Add(pending);
        layout.Controls.Add(createPending);
        layout.Controls.Add(add);
        Controls.Add(layout);
        ArchiveTheme.Apply(this);
        RefreshProfiles();
    }

    private static ListView ProfileList(params string[] columns)
    {
        var list = new ListView { Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true, MultiSelect = false };
        for (int index = 0; index < columns.Length; index++)
            list.Columns.Add(columns[index], index == 0 ? 245 : 175);
        return list;
    }

    private void BindOpen(ListView list, Button button)
    {
        Action open = delegate {
            if (list.SelectedItems.Count > 0) OpenProfile((NpcProfile)list.SelectedItems[0].Tag);
        };
        button.Click += delegate { open(); };
        list.DoubleClick += delegate { open(); };
        list.KeyDown += delegate(object sender, KeyEventArgs args) {
            if (args.KeyCode != Keys.Enter) return;
            args.Handled = args.SuppressKeyPress = true;
            open();
        };
    }

    private void RefreshProfiles()
    {
        var profiles = new JavaScriptSerializer().Deserialize<NpcProfiles>(run("npcs", new { id = campaign.id }));
        existing.Items.Clear();
        pending.Items.Clear();
        foreach (var profile in profiles.existing)
            existing.Items.Add(new ListViewItem(new[] { profile.name, profile.hidden ? "Hidden" : "Visible", profile.relationship ?? "" }) { Tag = profile });
        foreach (var profile in profiles.pending)
            pending.Items.Add(new ListViewItem(new[] { profile.name, String.Join(", ", Array.ConvertAll(profile.orders, order => order.ToString("D2"))) }) { Tag = profile });
        edit.Enabled = false;
        createPending.Enabled = false;
    }

    private void OpenProfile(NpcProfile profile)
    {
        try
        {
            using (var editor = new NpcForm(campaign, profile, run))
                if (editor.ShowDialog(this) == DialogResult.OK) RefreshProfiles();
        }
        catch (Exception error)
        {
            MessageBox.Show(this, error.Message, "NPC could not be opened", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}

internal sealed class NpcForm : Form
{
    internal NpcForm(Campaign campaign, NpcProfile existing, Func<string, object, string> run)
    {
        Text = existing == null || existing.file == null ? "Create important NPC" : "Edit " + existing.name;
        Font = new Font("Segoe UI", 10);
        AutoScaleMode = AutoScaleMode.Font;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(670, 470);
        MinimumSize = new Size(540, 420);
        var name = new TextBox { Dock = DockStyle.Fill, Text = existing == null ? "" : existing.name };
        var icon = new TextBox { Dock = DockStyle.Fill, Text = existing == null ? "" : existing.icon ?? "" };
        var descriptor = new TextBox { Dock = DockStyle.Fill, Text = existing == null ? "" : existing.descriptor ?? "" };
        var description = new TextBox {
            Dock = DockStyle.Fill, Multiline = true, ScrollBars = ScrollBars.Vertical, AcceptsReturn = true,
            Text = existing == null ? "" : System.Text.RegularExpressions.Regex.Replace(existing.description ?? "", "\r?\n", "\r\n")
        };
        var relationship = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 150 };
        relationship.Items.AddRange(new object[] { "Ally", "Neutral", "Enemy" });
        var storedRelationship = existing == null || existing.file == null ? "Neutral" : existing.relationship;
        relationship.SelectedIndex = storedRelationship == null ? -1 : relationship.Items.IndexOf(storedRelationship);
        var hidden = new CheckBox { Text = "Hide from players", AutoSize = true, Checked = existing != null && existing.hidden };
        var save = new Button { Text = "Save NPC", AutoSize = true };
        var cancel = new Button { Text = "Cancel", AutoSize = true, DialogResult = DialogResult.Cancel };
        var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true };
        actions.Controls.AddRange(new Control[] { save, cancel });
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(16), ColumnCount = 2, RowCount = 7 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 180));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (int row = 0; row < 7; row++)
            layout.RowStyles.Add(new RowStyle(row == 4 ? SizeType.Percent : SizeType.AutoSize, row == 4 ? 100 : 0));
        AddRow(layout, 0, "Name", name);
        AddRow(layout, 1, "Icon (e.g. gavel)", icon);
        AddRow(layout, 2, "Short description", descriptor);
        AddRow(layout, 3, "Relationship", relationship);
        AddRow(layout, 4, "Long description (Markdown)", description);
        layout.Controls.Add(hidden, 1, 5);
        layout.Controls.Add(actions, 1, 6);
        Controls.Add(layout);
        ArchiveTheme.Apply(this);
        CancelButton = cancel;
        save.Click += delegate {
            try
            {
                run("save-npc", new {
                    campaign = campaign.id, file = existing == null ? null : existing.file,
                    revision = existing == null ? null : existing.revision, id = existing == null ? null : existing.id,
                    name = name.Text, descriptor = descriptor.Text, icon = icon.Text, description = description.Text,
                    relationship = relationship.SelectedItem as string, hidden = hidden.Checked
                });
                DialogResult = DialogResult.OK;
            }
            catch (Exception error)
            {
                MessageBox.Show(this, error.Message, "NPC could not be saved", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        };
    }

    private static void AddRow(TableLayoutPanel layout, int row, string label, Control field)
    {
        layout.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Top | AnchorStyles.Left }, 0, row);
        layout.Controls.Add(field, 1, row);
    }
}
