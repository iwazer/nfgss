using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using WinFormsFolderDialog = System.Windows.Forms.FolderBrowserDialog;
using WinFormsDialogResult = System.Windows.Forms.DialogResult;

namespace Nfgss;

/// <summary>
/// The settings dialog shown for /c (and when the saver is run with no args).
/// </summary>
public sealed class ConfigWindow : Window
{
    private readonly Settings _settings;

    private readonly ListBox _folderList = new() { Height = 140 };
    private readonly CheckBox _recursive = new() { Content = "サブフォルダも含める" };
    private readonly TextBox _minWidth = new() { Width = 70 };
    private readonly TextBox _minHeight = new() { Width = 70 };
    private readonly TextBox _displaySeconds = new() { Width = 70 };
    private readonly TextBox _fadeSeconds = new() { Width = 70 };
    private readonly ComboBox _fill = new() { Width = 220 };

    public ConfigWindow()
    {
        _settings = Settings.Load();

        Title = "nfgss スクリーンセーバー設定";
        SizeToContent = SizeToContent.WidthAndHeight;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;

        Content = BuildLayout();
        LoadFromSettings();
    }

    private UIElement BuildLayout()
    {
        var root = new StackPanel { Margin = new Thickness(16), Width = 460 };

        root.Children.Add(Header("画像フォルダ"));
        root.Children.Add(_folderList);

        var folderButtons = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 6, 0, 0) };
        var addBtn = new Button { Content = "追加…", Width = 90, Margin = new Thickness(0, 0, 8, 0) };
        var removeBtn = new Button { Content = "削除", Width = 90 };
        addBtn.Click += (_, _) => AddFolder();
        removeBtn.Click += (_, _) => RemoveFolder();
        folderButtons.Children.Add(addBtn);
        folderButtons.Children.Add(removeBtn);
        root.Children.Add(folderButtons);

        _recursive.Margin = new Thickness(0, 10, 0, 0);
        root.Children.Add(_recursive);

        root.Children.Add(Header("スキップする最小サイズ (px)"));
        var sizeRow = new StackPanel { Orientation = Orientation.Horizontal };
        sizeRow.Children.Add(new TextBlock { Text = "幅", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0) });
        sizeRow.Children.Add(_minWidth);
        sizeRow.Children.Add(new TextBlock { Text = "高さ", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(16, 0, 6, 0) });
        sizeRow.Children.Add(_minHeight);
        root.Children.Add(sizeRow);

        root.Children.Add(Header("タイミング (秒)"));
        var timeRow = new StackPanel { Orientation = Orientation.Horizontal };
        timeRow.Children.Add(new TextBlock { Text = "表示間隔", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0) });
        timeRow.Children.Add(_displaySeconds);
        timeRow.Children.Add(new TextBlock { Text = "フェード", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(16, 0, 6, 0) });
        timeRow.Children.Add(_fadeSeconds);
        root.Children.Add(timeRow);

        root.Children.Add(Header("画面への合わせ方"));
        _fill.Items.Add("全体を表示（余白は黒帯）");
        _fill.Items.Add("画面いっぱい（はみ出しは切り取り）");
        root.Children.Add(_fill);

        var okRow = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 20, 0, 0),
        };
        var okBtn = new Button { Content = "保存", Width = 90, Margin = new Thickness(0, 0, 8, 0), IsDefault = true };
        var cancelBtn = new Button { Content = "キャンセル", Width = 90, IsCancel = true };
        okBtn.Click += (_, _) => SaveAndClose();
        cancelBtn.Click += (_, _) => Close();
        okRow.Children.Add(okBtn);
        okRow.Children.Add(cancelBtn);
        root.Children.Add(okRow);

        return root;
    }

    private static TextBlock Header(string text) => new()
    {
        Text = text,
        FontWeight = FontWeights.Bold,
        Margin = new Thickness(0, 16, 0, 6),
    };

    private void LoadFromSettings()
    {
        foreach (var f in _settings.Folders)
            _folderList.Items.Add(f);
        _recursive.IsChecked = _settings.Recursive;
        _minWidth.Text = _settings.MinWidth.ToString(CultureInfo.InvariantCulture);
        _minHeight.Text = _settings.MinHeight.ToString(CultureInfo.InvariantCulture);
        _displaySeconds.Text = _settings.DisplaySeconds.ToString(CultureInfo.InvariantCulture);
        _fadeSeconds.Text = _settings.FadeSeconds.ToString(CultureInfo.InvariantCulture);
        _fill.SelectedIndex = _settings.Fill == FillMode.Fill ? 1 : 0;
    }

    private void AddFolder()
    {
        using var dlg = new WinFormsFolderDialog { Description = "画像フォルダを選択" };
        if (dlg.ShowDialog() == WinFormsDialogResult.OK && !string.IsNullOrWhiteSpace(dlg.SelectedPath))
        {
            if (!_folderList.Items.Contains(dlg.SelectedPath))
                _folderList.Items.Add(dlg.SelectedPath);
        }
    }

    private void RemoveFolder()
    {
        if (_folderList.SelectedItem != null)
            _folderList.Items.Remove(_folderList.SelectedItem);
    }

    private void SaveAndClose()
    {
        _settings.Folders = _folderList.Items.Cast<string>().ToList();
        _settings.Recursive = _recursive.IsChecked == true;
        _settings.MinWidth = ParseInt(_minWidth.Text, _settings.MinWidth);
        _settings.MinHeight = ParseInt(_minHeight.Text, _settings.MinHeight);
        _settings.DisplaySeconds = ParseDouble(_displaySeconds.Text, _settings.DisplaySeconds, 1.0);
        _settings.FadeSeconds = ParseDouble(_fadeSeconds.Text, _settings.FadeSeconds, 0.0);
        _settings.Fill = _fill.SelectedIndex == 1 ? FillMode.Fill : FillMode.Fit;

        try
        {
            _settings.Save();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "設定を保存できませんでした:\n" + ex.Message, "nfgss",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        Close();
    }

    private static int ParseInt(string text, int fallback) =>
        int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) && v >= 0 ? v : fallback;

    private static double ParseDouble(string text, double fallback, double min) =>
        double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) && v >= min ? v : fallback;
}
