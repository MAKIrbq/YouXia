using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;

class Test
{
    static void Check(bool ok, string msg)
    {
        if (!ok)
            throw new Exception(msg);
        Console.WriteLine("OK " + msg);
    }

    static string root;
    static string Touch(string rel)
    {
        string file = Path.Combine(root, rel);
        Directory.CreateDirectory(Path.GetDirectoryName(file));
        File.WriteAllText(file, "test");
        return file;
    }

    static void Click(Window w, string el)
    {
        ((Button)w.FindName(el)).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    }

    [STAThread]
    public static void Main()
    {
        root = Path.GetFullPath("fixture" + Guid.NewGuid().ToString("N")) + "\\";
        Library.FilePath = root + "test.xml";
        Directory.CreateDirectory(root);
        const int sampleCount = 128;
        for (int i = 0; i < sampleCount; i++)
            Touch(@"游戏\游戏" + i + @"\Game.exe");
        Touch(@"游戏\游戏0\Game_CN.exe");
        Touch(@"游戏\[SLG+RPG]星海远征 官中\Game.exe");
        Touch(@"游戏\天际\js\rmmz_core.js");
        Touch(@"游戏\天际\Main.exe");
        Touch(@"游戏\纸飞机\scenario.xp3");
        Touch(@"游戏\纸飞机\启动.exe");
        Touch(@"游戏\引擎测试\Novel.exe");
        Touch(@"游戏\引擎测试\Novel_Data\Managed\Naninovel.Common.dll");
        Library a = new Library().Scan(root, null);
        Check(a.Items.Single(g => g.Name == "引擎测试").GenreText == "ADV", "Naninovel detection");
        File.WriteAllLines("detected.txt", a.Items.Select(g => g.Name + " | " + g.FileName + " | " + g.Paths.Count));
        Console.WriteLine(a.Items.Count);
        Check(a.Items.Count > 120, "Library coverage");
        Check(a.Items.Count == sampleCount + 4, "Scan size");
        a.Upgrade();
        Check(a.Items.Single(g => g.Name == "天际").GenreText == "RPG" && a.Items.Single(g => g.Name == "纸飞机").GenreText == "ADV", "Engine guesses");
        var multi = a.Items.Single(g => g.Tags.Contains("官中"));
        Check(multi.Genres.Count == 2 && multi.Genres.Contains("SLG"), "Dual genre");
        var game = a.Items.First(g => g.Paths.Count > 1);
        Tax.Apply(new[] { game, multi }, new Dictionary<string, bool?> { { "ACT", true } }, new Dictionary<string, bool?> { { "待玩", true } }, false, false);
        Check(multi.Genres.Count == 3 && game.Genres.Count == 1 && multi.Tags.Count == 2, "Bulk keeps other fields");
        Tax.Apply(new[] { multi }, new Dictionary<string, bool?>(), new Dictionary<string, bool?>(), false, true);
        game.Custom = "My Test";
        game.Favorite = true;
        game.Choice = game.Paths.Last();
        a.Items[0].Hide = true;
        a.Save();
        string p = Touch(@"游戏\银河旅人\Game.exe");
        File.Copy("Demo.exe", p, true);
        Touch(@"游戏\银河旅人\UnityCrashHandler64.exe");
        Touch(@"游戏\银河旅人\unins000.exe");
        Touch(@"游戏\银河旅人\存档\Game.exe");
        Touch(@"New\Ocean\Ocean.exe");
        Touch(@"New\Ocean\UnityPlayer.dll");
        var b = Library.Load().Scan(root, null);
        b.Save();
        Check(b.Items.Count == a.Items.Count + 2, "Refresh and filters");
        var loaded = Library.Load();
        Check(loaded.Items.Single(g => g.Key == multi.Key).Genres.Count == 0 && loaded.Items.Single(g => g.Key == multi.Key).Locked, "Manual unknown preserved");
        Check(loaded.Items.Single(g => g.Key == game.Key).Genres.Contains("ACT") && loaded.Items.Single(g => g.Key == game.Key).Tags.Contains("待玩"), "Manual category and label preserved");
        Check(Library.Load().Items.Any(g => g.Favorite && g.Name == "My Test" && g.Exe == game.Exe) && Library.Load().Items.Any(g => g.Hide), "Saved changes");
        MenuApp.Launch(b.Items.Single(g => g.Exe == p));
        var marker = Path.Combine(Path.GetDirectoryName(p), "ok.txt");
        for (int i = 0; i < 40 && !File.Exists(marker); i++)
            Thread.Sleep(100);
        Check(File.Exists(marker) && File.ReadAllText(marker) == Path.GetDirectoryName(p), "Game started with working directory");
        File.Delete(p);
        Check(b.Scan(root, null).Items.Count == a.Items.Count + 1, "Removed title");
        var demo = new Library
        {
            Scanned = DateTime.Now.Ticks
        };
        string[] titles =
        {
            "远方来信",
            "深蓝航线",
            "森林之歌",
            "海岸列车",
            "流星旅馆",
            "日落街机厅",
            "夜色小镇",
            "夏日的风",
            "浮岛漫游",
            "群星信标"
        };
        int j = 0;
        foreach (var title in titles)
        {
            string dir = Library.Root + "游戏\\" + title + (j == 3 ? "\\Windows\\x64" : "");
            string exe = dir + "\\" + new[]
            {
                "Game.exe",
                "Wayfarer.exe",
                "Launch_chs.exe",
                "Star Line.exe"
            }[j % 4];
            var g = new Game
            {
                Auto = title,
                Paths = new List<string>
                {
                    exe
                },
                Favorite = j == 2 || j == 7,
                Key = dir
            };
            if (j == 2)
                g.Paths.Add(dir + "\\Launch.exe");
            g.Classified = true;
            g.Reason = "根据名称或路径识别";
            g.Genres = new List<string>
            {
                new[]
                {
                    "ADV",
                    "STG",
                    "RPG",
                    "ADV",
                    "SIM",
                    "ACT",
                    "SLG",
                    "ADV",
                    "RPG",
                    "SLG"
                }[j]
            };
            if (j == 2)
                g.Genres.Add("ACT");
            if (j % 3 == 1)
                g.Tags.Add("待玩");
            if (j == 2 || j == 9)
                g.Tags.Add("已通关");
            if (j == 8)
                g.Tags.Add("官中");
            if (j == 5)
                g.Genres.Clear();
            demo.Items.Add(g);
            j++;
        }

        var app = new Application();
        var ui = new MenuApp(demo);
        var w = ui.win;
        w.ShowInTaskbar = false;
        w.ShowActivated = false;
        w.Left = -10000;
        w.Top = -10000;
        w.WindowStartupLocation = WindowStartupLocation.Manual;
        w.Loaded += async (s, e) =>
        {
            try
            {
                await Task.Delay(320);
                var list = (ListBox)w.FindName("Games");
                var input = (TextBox)w.FindName("Search");
                Check(list.Items.Count == 10, "UI rows");
                Click(w, "Fav");
                Check(list.Items.Count == 2, "Favorites");
                Click(w, "All");
                input.Text = "森林";
                Check(list.Items.Count == 1, "Search name");
                input.Text = "Game.exe";
                Check(list.Items.Count == 3, "Search exe");
                Click(w, "Clear");
                Check(list.Items.Count == 10, "Reset");
                var genreList = (StackPanel)w.FindName("GenreList");
                Action<string> pick = k => genreList.Children.OfType<Button>().Single(x => (string)x.Tag == k).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                pick("RPG");
                Check(list.Items.Count == 2, "Genre filter");
                pick("RPG");
                input.Text = "待玩";
                Check(list.Items.Count == 3, "Label search");
                input.Clear();
                Click(w, "Batch");
                Click(w, "PickAll");
                Check(list.SelectedItems.Count == 10, "Batch select");
                Click(w, "Batch");
                await Task.Delay(150);
                var grid = (FrameworkElement)w.Content;
                grid.UpdateLayout();
                var image = new RenderTargetBitmap((int)grid.ActualWidth, (int)grid.ActualHeight, 96, 96, PixelFormats.Pbgra32);
                image.Render(grid);
                var encoder = new PngBitmapEncoder();
                encoder.Frames.Add(BitmapFrame.Create(image));
                using (var file = File.Create("preview.png"))
                    encoder.Save(file);
                var timer = new DispatcherTimer
                {
                    Interval = TimeSpan.FromMilliseconds(250)
                };
                timer.Tick += (ss, ee) =>
                {
                    timer.Stop();
                    var dialog = w.OwnedWindows.OfType<Window>().First();
                    var panel = (StackPanel)((ScrollViewer)dialog.Content).Content;
                    var options = panel.Children.OfType<WrapPanel>().First();
                    var ch = options.Children.OfType<CheckBox>().First();
                    ch.IsChecked = true;
                    ch.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    var field = panel.Children.OfType<DockPanel>().Last().Children.OfType<TextBox>().First();
                    field.Text = "周末";
                    var save = panel.Children.OfType<StackPanel>().Last().Children.OfType<Button>().Last();
                    save.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                };
                timer.Start();
                ui.Classify(new[] { demo.Items[0], demo.Items[2] });
                Check(demo.Items[0].Genres.Contains("SLG") && demo.Items[2].Genres.Contains("RPG") && demo.Items[0].Tags.Contains("周末") && Library.Load().Labels.Contains("周末"), "Dialog saved tags & genres");
                Console.WriteLine("UI verified");
            }
            catch (Exception err)
            {
                Console.WriteLine(err);
                Environment.ExitCode = 1;
            }
            finally
            {
                w.Close();
            }
        };
        app.Run(w);
    }
}
