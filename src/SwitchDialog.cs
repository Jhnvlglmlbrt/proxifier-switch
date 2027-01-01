using System;
using System.Drawing;
using System.Windows.Forms;

// Native message boxes localize their buttons to the system language.
// Use the build's language instead, with Cancel as the safe default.
internal sealed class SwitchDialog : Form {
    internal SwitchDialog(string title, string message, bool confirm) {
        Text = "Proxifier Switch";
        AutoScaleMode = AutoScaleMode.None;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MinimizeBox = MaximizeBox = ShowInTaskbar = ShowIcon = false;
        BackColor = Color.FromArgb(246,248,252);
        var heading = new Label {
            Text = title, Bounds = new Rectangle(24,16,424,38), UseMnemonic = false,
            ForeColor = Color.FromArgb(156,48,42),
            Font = new Font("Segoe UI",22,FontStyle.Bold,GraphicsUnit.Pixel),
            TextAlign = ContentAlignment.MiddleLeft
        };
        var body = new Label {
            Text = message, Location = new Point(24,64), UseMnemonic = false,
            MaximumSize = new Size(424,0), AutoSize = true,
            Font = new Font("Segoe UI",15,FontStyle.Regular,GraphicsUnit.Pixel),
            ForeColor = Color.FromArgb(25,36,55)
        };
        Controls.Add(heading);
        Controls.Add(body);
        int y = Math.Max(130, 92 + body.GetPreferredSize(new Size(424,0)).Height);
        ClientSize = new Size(472, y+64);
        var cancel = MakeButton(confirm ? Ui.Cancel : Ui.Dismiss, 312, y, DialogResult.Cancel);
        CancelButton = AcceptButton = cancel;
        if(confirm) MakeButton(Ui.Force, 164, y, DialogResult.Yes);
        using(var g=CreateGraphics()) Scale(new SizeF(g.DpiX/96f,g.DpiY/96f));
        ActiveControl = cancel;
    }
    Button MakeButton(string label, int x, int y, DialogResult result) {
        var b = new Button {
            Text = label, Bounds = new Rectangle(x,y,136,40), DialogResult = result,
            Font = new Font("Segoe UI",15,FontStyle.Bold,GraphicsUnit.Pixel),
            ForeColor = Color.White, FlatStyle = FlatStyle.Flat,
            BackColor = result==DialogResult.Yes ? Color.FromArgb(179,55,49) : Color.FromArgb(45,66,100)
        };
        b.FlatAppearance.BorderSize = 0;
        Controls.Add(b);
        return b;
    }
    internal static SwitchDialog ForConfirmation(string reason) {
        return new SwitchDialog(Ui.ForceTitle,reason+"\n\n"+Ui.ForceWarning,true);
    }
}
