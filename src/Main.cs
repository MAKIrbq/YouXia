using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Input;
using System.Windows.Markup;
using System.Reflection;
using System.Diagnostics;
using System.Collections.Generic;
using System.Globalization;
using Microsoft.Win32;

[assembly: AssemblyTitle("游匣 · 游戏启动器")]
[assembly: AssemblyDescription("本地游戏库与启动菜单")]
[assembly: AssemblyVersion("2.0.0.0")]
public partial class MenuApp
{
    public Window win;
    public Library lib;
    T Ui<T>(string name)
        where T : class
    {
        return (T)win.FindName(name);
    }

    Button Btn(string name)
    {
        return Ui<Button>(name);
    }

    TextBlock Txt(string name)
    {
        return Ui<TextBlock>(name);
    }

    TextBox search;
    ListBox list;
    string mode = "All";
    bool busy;
    string[] tabs =
    {
        "All",
        "Fav",
        "Recent",
        "Hidden"
    };
    static Brush ColorOf(string s)
    {
        return (Brush)new BrushConverter().ConvertFromString(s);
    }

    static string drive = Library.Root;
    public MenuApp(Library source)
    {
        lib = source;
        lib.Upgrade();
        using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("Main.xaml"))
            win = (Window)XamlReader.Load(stream);
        win.MaxHeight = SystemParameters.WorkArea.Height;
        if (win.Width > SystemParameters.WorkArea.Width)
            win.Width = SystemParameters.WorkArea.Width;
        list = Ui<ListBox>("Games");
        search = Ui<TextBox>("Search");
        InitFilters();
        foreach (var name in tabs)
        {
            Btn(name).Click += (s, e) =>
            {
                mode = ((Button)s).Name;
                ResetFilters();
                ShowList();
            };
        }

        search.TextChanged += (s, e) => ShowList();
        Btn("Clear").Click += (s, e) =>
        {
            search.Clear();
            search.Focus();
        };
        Btn("Sort").Click += (s, e) =>
        {
            lib.Newest = !lib.Newest;
            Save();
            ShowList();
        };
        Btn("Refresh").Click += (s, e) => Refresh();
        Btn("Add").Click += (s, e) => Add();
        list.AddHandler(ButtonBase.ClickEvent, new RoutedEventHandler(OnAction));
        list.PreviewMouseDoubleClick += (s, e) =>
        {
            if (batch)
            {
                e.Handled = true;
                return;
            }

            var dep = e.OriginalSource as DependencyObject;
            while (dep != null && dep != list)
            {
                if (dep is Button || dep is ScrollBar)
                    return;
                var row = dep as ListBoxItem;
                if (row != null)
                {
                    e.Handled = true;
                    Start(row.DataContext as Game);
                    return;
                }

                if (!(dep is Visual))
                    return;
                dep = VisualTreeHelper.GetParent(dep);
            }
        };
        win.PreviewKeyDown += (s, e) =>
        {
            if (e.Key == Key.F5)
            {
                e.Handled = true;
                Refresh();
            }
            else if (e.Key == Key.F && Keyboard.Modifiers == ModifierKeys.Control)
            {
                search.Focus();
                search.SelectAll();
                e.Handled = true;
            }
            else if (e.Key == Key.Escape)
            {
                if (batch)
                    SetBatch(false);
                else if (search.Text.Length > 0)
                    search.Clear();
                else
                {
                    ResetFilters();
                    ShowList();
                }

                e.Handled = true;
            }
            else if (e.Key == Key.Enter && !e.IsRepeat && !(Keyboard.FocusedElement is Button))
            {
                if (search.IsKeyboardFocusWithin || list.IsKeyboardFocusWithin)
                {
                    if (batch || list.SelectedItems.Count > 1)
                    {
                        e.Handled = true;
                        Classify(list.SelectedItems.Cast<Game>().ToArray());
                        return;
                    }

                    var game = list.SelectedItem as Game;
                    if (game == null && list.Items.Count > 0)
                        game = list.Items[0] as Game;
                    e.Handled = true;
                    Start(game);
                }
            }
        };
        win.Loaded += (s, e) =>
        {
            if (lib.Scanned == 0)
                Refresh();
        };
        ShowList();
        Status(null);
    }

    void Status(string message)
    {
        if (message == null)
            message = drive + "   ·   " + (lib.Scanned == 0 ? "尚未扫描" : "上次刷新 " + new DateTime(lib.Scanned).ToString("MM-dd HH:mm")) + (lib.Skipped > 0 ? "   ·   " + lib.Skipped + " 个目录无法读取" : "");
        Txt("Info").Text = message;
        Txt("Info").ToolTip = message;
    }

    void Alert(string message)
    {
        MessageBox.Show(win, message, "游匣", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    void Save()
    {
        try
        {
            lib.Save();
        }
        catch (Exception ex)
        {
            Alert("本次更改无法保存。\n" + ex.Message);
        }
    }

    public void ShowList(bool reset = true)
    {
        bool hidden = mode == "Hidden";
        foreach (string n in tabs)
        {
            var b = Btn(n);
            b.Background = n == mode ? ColorOf("#DDE8FF") : Brushes.Transparent;
            b.Foreground = ColorOf(n == mode ? "#204BC1" : "#566984");
            b.FontWeight = n == mode ? FontWeights.Bold : FontWeights.Normal;
        }

        var words = search.Text.Split(new[] { ' ', '　' }, StringSplitOptions.RemoveEmptyEntries);
        Txt("Hint").Visibility = search.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        Btn("Clear").Visibility = search.Text.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
        var group = lib.Items.Where(g => g.Hide == hidden && (mode != "Fav" || g.Favorite) && (mode != "Recent" || g.Last > 0) && words.All(w => (g.Name + "\n" + Tax.Search(g) + "\n" + String.Join("\n", g.Paths)).IndexOf(w, StringComparison.OrdinalIgnoreCase) >= 0)).ToList();
        DrawFilters(group);
        anchor = -1;
        var rows = group.Where(g => InGenre(g) && (tag == "" || g.Tags.Contains(tag)));
        var ordered = rows.OrderByDescending(g => mode == "Recent" ? g.Last : lib.Newest ? g.Added : 0L).ThenBy(g => g.Name, StringComparer.Create(CultureInfo.GetCultureInfo("zh-CN"), true)).ThenBy(g => g.Exe).ToList();
        Btn("Sort").IsEnabled = mode != "Recent";
        Txt("Order").Text = mode == "Recent" ? "最近启动" : lib.Newest ? "最新添加" : "名称排序";
        Txt("Count").Text = "共 " + ordered.Count + " 款";
        var old = list.SelectedItem as Game;
        var checkedBefore = batch ? list.SelectedItems.Cast<Game>().ToArray() : new Game[0];
        list.ItemsSource = ordered;
        if (batch)
            foreach (var item in checkedBefore)
                if (ordered.Contains(item) && !list.SelectedItems.Contains(item))
                    list.SelectedItems.Add(item);
        if (ordered.Count > 0)
        {
            if (!batch && !reset && old != null && ordered.Contains(old))
                list.SelectedItem = old;
            else
                list.ScrollIntoView(ordered[0]);
        }

        Txt("Empty").Text = ordered.Count > 0 ? "" : busy ? "正在查找游戏…" : genre != "" || tag != "" ? "当前筛选下没有游戏\n按 Esc 清除筛选" : words.Length > 0 ? "没有找到匹配的游戏\n试试其他关键词，或按 Esc 清空搜索" : mode == "Recent" ? "还没有启动记录" : mode == "Fav" ? "点击游戏右侧的星标即可收藏" : hidden ? "没有隐藏的游戏" : "点击“刷新游戏库”扫描磁盘，或手动添加游戏";
    }

    async void Refresh()
    {
        if (busy)
            return;
        if (batch)
            SetBatch(false);
        busy = true;
        Btn("Batch").IsEnabled = Btn("AddTag").IsEnabled = false;
        Btn("Refresh").IsEnabled = Btn("Add").IsEnabled = list.IsEnabled = false;
        Txt("RefreshLabel").Text = "扫描中…";
        Status("正在扫描 " + drive + " …");
        if (lib.Items.Count == 0)
            Txt("Empty").Text = "正在查找游戏…";
        try
        {
            var prev = new HashSet<string>(lib.Items.Select(g => g.Key), StringComparer.OrdinalIgnoreCase);
            var result = await Task.Run(() => lib.Scan(drive, (n, m) => win.Dispatcher.BeginInvoke(new Action(() =>
            {
                if (busy)
                    Status("正在扫描 " + drive + "   ·   已检查 " + n + " 个目录，找到 " + m + " 款");
            }))));
            int added = result.Items.Count(g => !prev.Contains(g.Key));
            lib = result;
            lib.Upgrade();
            if (added > 0 && prev.Count > 0)
            {
                lib.Newest = true;
                mode = "All";
                ResetFilters();
                search.Clear();
            }

            Save();
            Status("已刷新 " + drive + "   ·   新增 " + added + " 款   ·   共 " + lib.Items.Count + " 款" + (lib.Skipped > 0 ? "   ·   " + lib.Skipped + " 个目录无法读取" : ""));
        }
        catch (Exception ex)
        {
            Alert(ex.Message);
            Status(null);
        }
        finally
        {
            busy = false;
            Btn("Batch").IsEnabled = Btn("AddTag").IsEnabled = true;
            Txt("RefreshLabel").Text = "刷新游戏库";
            Btn("Refresh").IsEnabled = Btn("Add").IsEnabled = list.IsEnabled = true;
            ShowList();
        }
    }

    void OnAction(object sender, RoutedEventArgs e)
    {
        Button b = e.OriginalSource as Button;
        if (b == null)
            return;
        var game = b.DataContext as Game;
        if (game == null)
            return;
        e.Handled = true;
        if (batch || busy)
            return;
        list.SelectedItem = game;
        switch (b.Tag as string)
        {
            case "genres":
                Classify(new[] { game });
                break;
            case "star":
                game.Favorite = !game.Favorite;
                game.Notify("Star");
                game.Notify("StarColor");
                Save();
                if (mode == "Fav")
                    ShowList();
                break;
            case "folder":
                try
                {
                    if (!Directory.Exists(game.Dir))
                        throw new IOException("文件夹已移动，请刷新。");
                    Process.Start(new ProcessStartInfo("explorer.exe", "\"" + game.Dir + "\"") { UseShellExecute = false });
                }
                catch (Exception ex)
                {
                    Alert(ex.Message);
                }

                break;
            case "edit":
                Edit(game, false);
                break;
            case "play":
                Start(game);
                break;
        }
    }

    DateTime lastStart = DateTime.MinValue;
    string lastFile = "";
    public static void Launch(Game g)
    {
        if (!Library.IsValid(g.Exe) || !File.Exists(g.Exe))
            throw new IOException("启动程序不存在，请刷新游戏库或重新选择程序。");
        Process.Start(new ProcessStartInfo(g.Exe) { WorkingDirectory = g.Dir, UseShellExecute = true });
    }

    void Start(Game g)
    {
        if (g == null || busy || batch)
            return;
        if (g.Hide)
        {
            g.Hide = false;
            Save();
            ShowList();
            Status("已恢复到全部游戏");
            return;
        }

        if (lastFile == g.Exe && (DateTime.UtcNow - lastStart).TotalSeconds < 2)
            return;
        try
        {
            lastStart = DateTime.UtcNow;
            lastFile = g.Exe;
            Launch(g);
            g.Last = DateTime.Now.Ticks;
            Save();
            Status("已启动   ·   " + g.Name);
            if (mode == "Recent")
                ShowList();
        }
        catch (Exception ex)
        {
            Alert("无法启动 " + g.FileName + "\n" + ex.Message);
        }
    }

    string Pick(string dir)
    {
        var d = new OpenFileDialog
        {
            Title = "选择游戏启动程序",
            Filter = "Windows 程序 (*.exe)|*.exe",
            CheckFileExists = true,
            Multiselect = false,
            InitialDirectory = dir
        };
        if (d.ShowDialog(win) != true)
            return null;
        if (!Library.IsValid(d.FileName) || String.Equals(d.FileName, Assembly.GetExecutingAssembly().Location, StringComparison.OrdinalIgnoreCase))
        {
            Alert("请选择本机的游戏 EXE 文件。");
            return null;
        }

        return d.FileName;
    }

    void Add()
    {
        string p = Pick(Directory.Exists(drive + "游戏") ? drive + "游戏" : drive);
        if (p == null)
            return;
        var found = lib.Items.FirstOrDefault(g => String.Equals(g.Exe, p, StringComparison.OrdinalIgnoreCase));
        if (found != null)
        {
            ResetFilters();
            mode = found.Hide ? "Hidden" : "All";
            search.Clear();
            ShowList();
            list.SelectedItem = found;
            list.ScrollIntoView(found);
            Status("该程序已在游戏库里");
            return;
        }

        var game = new Game
        {
            Key = "manual:" + p,
            Auto = Path.GetFileNameWithoutExtension(p),
            Choice = p,
            Manual = true,
            Added = DateTime.Now.Ticks,
            Paths = new List<string>
            {
                p
            }
        };
        Edit(game, true);
    }

    void Edit(Game game, bool adding)
    {
        var dlg = new Window
        {
            Title = adding ? "添加游戏" : "编辑游戏",
            Owner = win,
            FontFamily = win.FontFamily,
            FontSize = 14,
            Foreground = win.Foreground,
            Background = Brushes.White,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Width = Math.Min(win.ActualWidth - 30, 590),
            SizeToContent = SizeToContent.Height,
            ResizeMode = ResizeMode.NoResize,
            ShowInTaskbar = false
        };
        var panel = new StackPanel
        {
            Margin = new Thickness(26, 22, 26, 24)
        };
        dlg.Content = panel;
        panel.Children.Add(new TextBlock { Text = "游戏名称", FontWeight = FontWeights.Bold });
        var name = new TextBox
        {
            Text = game.Name,
            Padding = new Thickness(8, 7, 8, 7),
            Margin = new Thickness(0, 8, 0, 18),
            MaxLength = 180
        };
        panel.Children.Add(name);
        panel.Children.Add(new TextBlock { Text = "启动程序", FontWeight = FontWeights.Bold });
        var combo = new ComboBox
        {
            Margin = new Thickness(0, 8, 0, 7),
            Padding = new Thickness(8),
            MaxDropDownHeight = 200
        };
        foreach (string p in game.Paths)
            combo.Items.Add(Path.GetFileName(p));
        var label = new TextBlock
        {
            TextWrapping = TextWrapping.Wrap,
            Foreground = ColorOf("#516585"),
            FontSize = 12,
            MaxHeight = 72,
            TextTrimming = TextTrimming.CharacterEllipsis
        };
        combo.SelectionChanged += (o, a) =>
        {
            if (combo.SelectedIndex >= 0)
            {
                label.Text = game.Paths[combo.SelectedIndex];
                label.ToolTip = label.Text;
            }
        };
        combo.SelectedIndex = game.Paths.IndexOf(game.Exe);
        panel.Children.Add(combo);
        panel.Children.Add(label);
        var hide = new CheckBox
        {
            Content = "隐藏此游戏（不删除文件，可在“已隐藏”中恢复）",
            Margin = new Thickness(0, 20, 0, 0),
            IsChecked = game.Hide,
            Visibility = adding ? Visibility.Collapsed : Visibility.Visible
        };
        panel.Children.Add(hide);
        var foot = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 24, 0, 0)
        };
        var cancel = new Button
        {
            Style = Btn("Add").Style,
            Content = "取消",
            IsCancel = true,
            Width = 82
        };
        var ok = new Button
        {
            Style = Btn("Add").Style,
            Content = adding ? "添加" : "保存",
            Background = ColorOf("#2857DB"),
            Foreground = Brushes.White,
            Width = 94,
            IsDefault = true,
            Margin = new Thickness(10, 0, 0, 0)
        };
        foot.Children.Add(cancel);
        foot.Children.Add(ok);
        panel.Children.Add(foot);
        ok.Click += (s, e) =>
        {
            if (!String.IsNullOrWhiteSpace(name.Text) && combo.SelectedIndex >= 0)
                dlg.DialogResult = true;
            else
                name.Focus();
        };
        dlg.Loaded += (s, e) =>
        {
            name.Focus();
            name.SelectAll();
        };
        if (dlg.ShowDialog() != true)
            return;
        game.Custom = name.Text.Trim() == game.Auto ? null : name.Text.Trim();
        game.Hide = hide.IsChecked == true;
        var chosen = game.Paths[combo.SelectedIndex];
        bool change = chosen != game.Exe;
        game.Choice = chosen;
        if (adding)
        {
            foreach (var g in lib.Items)
                if (g.Paths.Count > 1)
                    g.Paths.RemoveAll(p => String.Equals(p, chosen, StringComparison.OrdinalIgnoreCase));
            game.FillClassification();
            lib.Items.Add(game);
            lib.Upgrade();
            mode = "All";
            ResetFilters();
            search.Clear();
        }

        if (change)
            game.ResetIcon();
        Save();
        ShowList(false);
        if (list.Items.Contains(game))
        {
            list.SelectedItem = game;
            list.ScrollIntoView(game);
        }

        Status(adding ? "已添加   ·   " + game.Name : "已保存更改");
    }

    [STAThread]
    public static int Main(string[] args)
    {
        try
        {
            bool first;
            using (var mutex = new Mutex(true, @"Local\YouXiaMenu_" + drive[0], out first))
            {
                if (!first)
                {
                    if (args.Length == 0)
                        MessageBox.Show("游戏库已打开，请在任务栏切换到游匣。", "游匣");
                    return 2;
                }

                Library source = Library.Load();
                if (args.Length == 1 && args[0] == "/upgrade")
                {
                    if (source.Items.Count == 0)
                        return 3;
                    source.Upgrade();
                    source.Save();
                    return 0;
                }

                if (source.Schema < 2)
                {
                    source.Upgrade();
                    if (source.Items.Count > 0)
                        source.Save();
                }

                if (args.Length == 1 && args[0] == "/index")
                {
                    Library updated = source.Scan(drive, null);
                    updated.Save();
                    return 0;
                }

                var app = new Application();
                var view = new MenuApp(source);
                return app.Run(view.win);
            }
        }
        catch (Exception ex)
        {
            if (args.Length == 0)
                MessageBox.Show(ex.Message, "游匣");
            return 1;
        }
    }
}
