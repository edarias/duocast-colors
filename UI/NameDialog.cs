namespace DuoCastColors.UI;

/// <summary>Asks for a favorite's name.</summary>
internal sealed class NameDialog : Form
{
    private readonly TextBox _box = new()
    {
        BackColor = Theme.CardHover, ForeColor = Theme.Text, BorderStyle = BorderStyle.FixedSingle,
        Font = Theme.Regular(11f), MaxLength = 30,
    };

    public string Value => _box.Text.Trim();

    public NameDialog(string suggestion, Color accent)
    {
        Text = "Save as favorite";
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        BackColor = Theme.Background;
        ForeColor = Theme.Text;
        Font = Theme.Regular(10f);
        ClientSize = new Size(340, 150);
        KeyPreview = true;

        var label = new Label { Text = "Name for this look", AutoSize = true, ForeColor = Theme.TextDim, Location = new Point(20, 18) };
        _box.Text = suggestion;
        _box.SetBounds(20, 44, 300, 30);

        var ok = new PillButton { Text = "Save", Style = PillStyle.Primary, Accent = accent };
        ok.SetBounds(214, 96, 106, 34);
        var cancel = new PillButton { Text = "Cancel" };
        cancel.SetBounds(98, 96, 106, 34);

        ok.Click += (_, _) => { if (Value.Length > 0) { DialogResult = DialogResult.OK; Close(); } };
        cancel.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };
        KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter && Value.Length > 0) { DialogResult = DialogResult.OK; Close(); }
            if (e.KeyCode == Keys.Escape) { DialogResult = DialogResult.Cancel; Close(); }
        };

        Controls.AddRange([label, _box, cancel, ok]);
        Shown += (_, _) => { _box.Focus(); _box.SelectAll(); };
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Theme.ApplyDarkTitleBar(this);
    }
}
