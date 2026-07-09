using BrowserRouter.App.Localization;
using BrowserRouter.Core.Config;

namespace BrowserRouter.App.Tray;

public sealed class RestoreTrayForm : Form
{
    public RestoreTrayForm(RouterConfig config, UiText uiText)
    {
        Text = uiText["RestoreTitle"];
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Width = 420;
        Height = 210;

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Padding = new Padding(14)
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));

        var description = new Label
        {
            Dock = DockStyle.Fill,
            AutoSize = false,
            TextAlign = ContentAlignment.MiddleLeft,
            Text = $"{uiText["RestoreIntro"]}{Environment.NewLine}{Environment.NewLine}" +
                   (config.ShowTrayIcon ? uiText["RestoreTrayVisible"] : uiText["RestoreTrayHidden"])
        };

        var restoreTray = new Button
        {
            Text = uiText["RestoreTrayButton"],
            Dock = DockStyle.Fill,
            Enabled = !config.ShowTrayIcon
        };
        restoreTray.Click += (_, _) =>
        {
            DialogResult = DialogResult.Yes;
            Close();
        };

        var close = new Button
        {
            Text = uiText["Close"],
            Dock = DockStyle.Right,
            Width = 110
        };
        close.Click += (_, _) => Close();

        layout.Controls.Add(description, 0, 0);
        layout.Controls.Add(restoreTray, 0, 1);
        layout.Controls.Add(close, 0, 2);
        Controls.Add(layout);
    }
}
