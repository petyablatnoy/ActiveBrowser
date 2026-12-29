using BrowserRouter.App.Localization;
using BrowserRouter.Core.Config;

namespace BrowserRouter.App.Tray;

public sealed class RestoreTrayForm : Form
{
    private readonly Label _description;
    private readonly Button _restoreTray;

    public RestoreTrayForm(RouterConfig config, UiText uiText, Action onRestoreTray)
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

        _description = new Label
        {
            Dock = DockStyle.Fill,
            AutoSize = false,
            TextAlign = ContentAlignment.MiddleLeft
        };

        _restoreTray = new Button
        {
            Text = uiText["RestoreTrayButton"],
            Dock = DockStyle.Fill
        };
        _restoreTray.Click += (_, _) =>
        {
            onRestoreTray();
            Close();
        };

        var close = new Button
        {
            Text = uiText["Close"],
            Dock = DockStyle.Right,
            Width = 110
        };
        close.Click += (_, _) => Close();

        layout.Controls.Add(_description, 0, 0);
        layout.Controls.Add(_restoreTray, 0, 1);
        layout.Controls.Add(close, 0, 2);
        Controls.Add(layout);

        RefreshState(config, uiText);
    }

    public void RefreshState(RouterConfig config, UiText uiText)
    {
        _description.Text = $"{uiText["RestoreIntro"]}{Environment.NewLine}{Environment.NewLine}" +
                            (config.ShowTrayIcon ? uiText["RestoreTrayVisible"] : uiText["RestoreTrayHidden"]);
        _restoreTray.Enabled = !config.ShowTrayIcon;
    }
}
