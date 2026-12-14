using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Xml.Serialization;
using System.ComponentModel;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Interop;
using System.Globalization;
using System.Threading.Tasks;
using System.Reflection;

public partial class Game : INotifyPropertyChanged
{
    public string Key, Auto, Custom, Choice;
    public bool Favorite, Hide, Manual;
    public long Added, Last;
    public List<string> Paths = new List<string>();
    public string Name
    {
        get
        {
            return String.IsNullOrWhiteSpace(Custom) ? Auto : Custom;
        }
    }

    public string Exe
    {
        get
        {
            return Paths.FirstOrDefault(p => String.Equals(p, Choice, StringComparison.OrdinalIgnoreCase)) ?? Paths.First();
        }
    }

    public string Dir
    {
        get
        {
            return Path.GetDirectoryName(Exe);
        }
    }

    public string FileName
    {
        get
        {
            return Path.GetFileName(Exe);
        }
    }

    public string Alternatives
    {
        get
        {
            return Paths.Count > 1 ? Paths.Count + " 个程序" : "";
        }
    }

    public string Action
    {
        get
        {
            return Hide ? "恢复" : "启动";
        }
    }

    public string PlayGlyph
    {
        get
        {
            return Hide ? "\uE7A7" : "\uE768";
        }
    }

    public string Star
    {
        get
        {
            return Favorite ? "\uE735" : "\uE734";
        }
    }

    public string StarColor
    {
        get
        {
            return Favorite ? "#DC8805" : "#627899";
        }
    }

    public string Letter
    {
        get
        {
            return StringInfo.GetNextTextElement(Name).ToUpperInvariant();
        }
    }

    static readonly string[] colors =
    {
        "#E7EDFF",
        "#DFF4EC",
        "#FBECE2",
        "#EDE7FF",
        "#E2F1FA",
        "#FCE7EC"
    };
    public string Tint
    {
        get
        {
            return colors[(Key.GetHashCode() & 0x7fffffff) % colors.Length];
        }
    }

    public event PropertyChangedEventHandler PropertyChanged;
    BitmapSource logo;
    bool tried;
    public Visibility LetterVisibility
    {
        get
        {
            return logo == null ? Visibility.Visible : Visibility.Collapsed;
        }
    }

    static readonly System.Threading.SemaphoreSlim iconQueue = new System.Threading.SemaphoreSlim(2);
    public BitmapSource Logo
    {
        get
        {
            if (!tried)
            {
                tried = true;
                LoadIcon(Exe);
            }

            return logo;
        }
    }

    async void LoadIcon(string p)
    {
        try
        {
            await iconQueue.WaitAsync();
            try
            {
                var b = await Task.Run(() =>
                {
                    using (var icon = System.Drawing.Icon.ExtractAssociatedIcon(p))
                    {
                        if (icon == null)
                            return null;
                        var src = Imaging.CreateBitmapSourceFromHIcon(icon.Handle, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
                        src.Freeze();
                        return src;
                    }
                });
                if (Exe == p && b != null)
                {
                    logo = b;
                    Notify("Logo");
                    Notify("LetterVisibility");
                }
            }
            finally
            {
                iconQueue.Release();
            }
        }
        catch
        {
        }
    }

    public void ResetIcon()
    {
        tried = false;
        logo = null;
        Notify("LetterVisibility");
        Notify("Logo");
    }

    public void Notify(string n)
    {
        if (PropertyChanged != null)
            PropertyChanged(this, new PropertyChangedEventArgs(n));
    }
}

public partial class Library
{
    public List<Game> Items = new List<Game>();
    public long Scanned;
    public bool Newest;
    public int Skipped;
    public static readonly string Base = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
    public static readonly string Root = Path.GetPathRoot(Base);
    public static string FilePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "YouXiaGameMenu", "library-" + Root[0] + ".xml");
    static XmlSerializer serializer = new XmlSerializer(typeof(Library));
    public static Library Load()
    {
        foreach (string name in new[]
        {
            FilePath,
            FilePath + ".bak"
        }

        )
        {
            if (!File.Exists(name))
                continue;
            try
            {
                using (var f = File.OpenRead(name))
                {
                    var l = (Library)serializer.Deserialize(f);
                    if (l.Items.All(g => g.Paths.Count > 0 && !String.IsNullOrEmpty(g.Name) && g.Paths.All(IsValid)))
                        return l;
                }
            }
            catch
            {
            }
        }

        return new Library();
    }

    public static bool IsValid(string path)
    {
        return !String.IsNullOrEmpty(path) && Regex.IsMatch(path, @"^[a-zA-Z]:\\.+\.exe$", RegexOptions.IgnoreCase) && path.IndexOf('"') < 0;
    }

    public void Save()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
        string temp = FilePath + ".new";
        using (var f = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None))
            serializer.Serialize(f, this);
        if (File.Exists(FilePath))
            File.Replace(temp, FilePath, FilePath + ".bak");
        else
            File.Move(temp, FilePath);
    }

    static readonly Regex skip = new Regex(@"^(?:System Volume Information|\$.*|Windows(?:Apps)?|WpSystem|ProgramData|MSOCache|Recovery|Microsoft\.Shared|Config\.Msi|PerfLogs|Users|Documents and Settings|node_modules|MonoBleedingEdge|Mono|Engine|Managed|StreamingAssets|DirectX\w*|_?CommonRedist|Redist|runtime|ReiPatcher|SpoilerAL|Cheat Engine|MTool.*|Renpy|python-packages|save(?:data|s)?|logs?|cache|temp|\.git|\.vs|__MACOSX|www|locales|site-packages|plugin(?:s)?|BepInEx|dependency_shared.*|.*_Data|.*修改器.*|.*原版备份.*|.*补丁.*|.*存档.*|.*更多游戏.*)$", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    static readonly Regex bad = new Regex(@"unins|uninstall|^install|^setup|^dxsetup|^vc_?redist|^vcredist|directx|crash|notification_helper|^nwjc$|^pythonw?\d*$|^(?:javaw?|lz4|javaws|keytool|bhvc|arc_conv|authtool|createdump|ceregreset|apate|resetconfig|opensavefolder|spoileral|chrome(?:driver)?|payload|dotnet|nacl64|ffmpeg|javaw|settings?|editor|config(?:ure)?|paranoia file & text encryption)$|trainer|cheat|patcher|(?:^|[_ .-])patch$|(?:^|[_ .-])update(?:r)?|redist|prereq|webhelper|extprotocol|設定|チェックツール|卸载|注册表|配置工具|设置工具|汉化补丁|更新程序|修改器|补丁安装|解压工具|_?win(?:32|64)-shipping$", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    static bool Match(string s, string p)
    {
        return Regex.IsMatch(s, p, RegexOptions.IgnoreCase);
    }

    static int Score(string path)
    {
        string n = Path.GetFileNameWithoutExtension(path);
        int s = 20;
        if (Match(n, @"(^|[ _\.-])(chs|zh[-_]?cn|cn|sc|zh)(\b|$)|简体|汉化版|中文版|繁转简"))
            s += 70;
        if (Match(n, @"[\u4e00-\u9fff]"))
            s += 14;
        if (Match(n, @"^(game|play|start|launcher|nw|system\d+)$"))
            s += 12;
        if (Match(n, @"^(loader|bootmenu|bootstrap|startup|alice)$|crack|win7|32bit|x86"))
            s -= 16;
        if (Match(n, @"win64|x64|64bit"))
            s += 2;
        if (String.Equals(Path.GetFileName(Path.GetDirectoryName(path)), n, StringComparison.OrdinalIgnoreCase))
            s += 10;
        return s;
    }

    static string Clean(string name)
    {
        string a = Regex.Replace(name, @"(?:【[^】]*】|\[[^\]]*\]|（[^）]*(?:密码|转自)[^）]*）|(?:作弊码|解压密码).*|\.7z$|^电脑游戏|(?:无码)?汉化硬盘版)", "", RegexOptions.IgnoreCase).Trim(' ', '~', '_', '-');
        return a.Length == 0 ? name : a;
    }

    static bool Filler(string n)
    {
        return Match(n, @"^(?:[a-z]{0,3}\d{1,8}(?:-\d+)?[a-z]?|v?\d+(?:\.\d+)+|.*系统(?:环境|驱动)拓展.*|\d+|pc|game[s]?|windows|win(?:32|64)|data|Temppc|新建文件夹|unity|game.?files|官中版.*|.*汉化[）)]?)$");
    }

    public static string Title(string path, string root)
    {
        string[] p = path.Substring(root.Length).Split('\\');
        string stem = Path.GetFileNameWithoutExtension(path);
        int start = 0;
        for (int i = 0; i < p.Length - 1; i++)
            if (Match(p[i], @"^(游戏|游戏库|单机游戏|Games?|SteamApps|WeGameApps|Epic Games|common|XboxGames|GOG Games)$"))
            {
                if (i == 0 || Match(p[i], @"^(steamapps|common)$"))
                    start = i + 1;
            }

        if (start >= p.Length - 1)
            return stem;
        string top = Clean(p[start]);
        string leaf = Clean(p[p.Length - 2]);
        for (int i = p.Length - 2; i > start; i--)
        {
            string a = Clean(p[i]).Split('／')[0].Trim();
            if (!Filler(a) && a.Length >= 2 && !Match(a, @"^work-\d+"))
            {
                leaf = a;
                if (!Match(a, @"^zombie\d+$"))
                    break;
            }
        }

        if (leaf != top && Regex.IsMatch(leaf, @"^[a-zA-Z]+(?:\.[a-zA-Z]+){2,}$"))
            return top + "  ·  " + leaf.Replace('.', ' ');
        if (Match(top, @"系列|合集") && !String.Equals(top, leaf, StringComparison.OrdinalIgnoreCase))
            return top + "  ·  " + leaf;
        if (Filler(top) || start == 0 || Regex.IsMatch(top, @"^[A-Z]{4,}$"))
        {
            if (!Filler(leaf) && leaf != top)
                return leaf;
            if (!Match(stem, @"^(game|nw|start|player|system\d+|launcher|play)$"))
                return stem;
        }

        if (top.Replace("。", "").Equals(leaf, StringComparison.OrdinalIgnoreCase))
            return leaf;
        if (p.Length > start + 2 && top != leaf && !Filler(leaf) && leaf.Length > 2 && leaf.Length <= 52 && !leaf.Equals(top, StringComparison.OrdinalIgnoreCase) && (top.Length <= 3 || Match(leaf, @"\d$") || leaf.StartsWith(top)))
            return leaf.StartsWith(top) ? leaf : top + "  ·  " + leaf;
        return top;
    }

    static bool HasEngine(string folder, HashSet<string> contents, FileInfo file)
    {
        string n = Path.GetFileNameWithoutExtension(file.Name);
        return contents.Contains(n + "_Data") || contents.Contains(n + ".pck") || contents.Contains("UnityPlayer.dll") || contents.Contains("Game.ini") || contents.Contains("renpy") || contents.Contains("data.xp3") || contents.Contains("data.win") || contents.Contains("RGSS3A") || contents.Contains("www") && contents.Contains("nw.dll") || contents.Contains("Engine") && contents.Contains(n) || contents.Contains("steam_api64.dll") || contents.Contains("steam_api.dll");
    }

    public Library Scan(string root, Action<int, int> progress)
    {
        var output = new Library
        {
            Newest = Newest,
            Scanned = DateTime.Now.Ticks,
            Labels = new List<string>(Labels),
            Schema = 2
        };
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var previous = Items.GroupBy(g => g.Key, StringComparer.OrdinalIgnoreCase).ToDictionary(b => b.Key, b => b.First(), StringComparer.OrdinalIgnoreCase);
        var manual = new HashSet<string>(Items.Where(g => g.Manual).Select(g => g.Exe), StringComparer.OrdinalIgnoreCase);
        Action<string, List<string>, bool> add = (key, paths, custom) =>
        {
            if (paths.Count == 0 || !seen.Add(key))
                return;
            Game old;
            var g = new Game
            {
                Key = key,
                Paths = paths,
                Auto = custom ? Path.GetFileNameWithoutExtension(paths[0]) : Title(paths[0], root),
                Manual = custom,
                Added = output.Scanned
            };
            if (previous.TryGetValue(key, out old))
            {
                g.Custom = old.Custom;
                g.Favorite = old.Favorite;
                g.Hide = old.Hide;
                g.Last = old.Last;
                g.Added = old.Added;
                g.Choice = old.Choice;
                g.CopyClassification(old);
            }

            g.FillClassification();
            output.Items.Add(g);
        };
        if (!Directory.Exists(root))
            throw new IOException("没有找到扫描盘，请检查磁盘连接。");
        var stack = new Stack<DirectoryInfo>();
        stack.Push(new DirectoryInfo(root));
        var failed = new List<string>();
        int count = 0;
        while (stack.Count > 0)
        {
            var dir = stack.Pop();
            string path = dir.FullName;
            if (++count % 60 == 0 && progress != null)
                progress(count, output.Items.Count);
            try
            {
                var children = dir.GetDirectories();
                var exes = dir.GetFiles("*.exe").Where(f => f.Extension.Equals(".exe", StringComparison.OrdinalIgnoreCase) && (f.Attributes & (FileAttributes.Hidden | FileAttributes.System | FileAttributes.ReparsePoint)) == 0 && f.Length > 0 && !String.Equals(f.FullName, Assembly.GetExecutingAssembly().Location, StringComparison.OrdinalIgnoreCase) && !bad.IsMatch(Path.GetFileNameWithoutExtension(f.Name))).ToList();
                bool inside = Match(path.Substring(root.Length), @"(^|\\)(游戏|游戏库|单机游戏|games?|WeGameApps|steamapps\\common|GOG Games|Epic Games|XboxGames)(\\|$)");
                bool group = path == root || Match(path.Substring(root.Length), @"^(?:游戏|WeGameApps|Games?|游戏库|单机游戏)$");
                var names = new HashSet<string>(children.Select(d => d.Name), StringComparer.OrdinalIgnoreCase);
                if (exes.Count > 0)
                {
                    if (!inside)
                        foreach (var f in dir.GetFiles())
                            names.Add(f.Name);
                    var paths = exes.Where(f => inside || HasEngine(path, names, f)).Select(f => f.FullName).Where(p => !manual.Contains(p)).OrderByDescending(Score).ThenBy(p => p.Length).ThenBy(p => p).ToList();
                    if (group)
                    {
                        foreach (string p in paths)
                            add(p, new List<string> { p }, false);
                    }
                    else
                        add(path, paths, false);
                }

                foreach (var d in children)
                {
                    if ((d.Attributes & (FileAttributes.ReparsePoint | FileAttributes.System | FileAttributes.Hidden)) != 0 || skip.IsMatch(d.Name))
                        continue;
                    if (exes.Count > 0 && Match(d.Name, @"^(data|audio|textures|movies|graphics|bin|bin64|redist|lib|images|packs|resources|assets|voice|fonts|video|sound|music|system|game|Content|Binaries|html|lang|js|DLL|bgm|cg|res|script|scripts|x86|x64)$"))
                        continue;
                    stack.Push(d);
                }
            }
            catch (Exception)
            {
                failed.Add(path.TrimEnd('\\') + "\\");
            }
        }

        if (failed.Contains(root))
            throw new IOException("无法读取磁盘，已保留原列表。");
        output.Skipped = failed.Count;
        foreach (var g in Items)
        {
            if (g.Manual && File.Exists(g.Exe))
                add(g.Key, new List<string> { g.Exe }, true);
            else if (!seen.Contains(g.Key) && failed.Any(f => g.Exe.StartsWith(f, StringComparison.OrdinalIgnoreCase)))
                output.Items.Add(g);
        }

        if (output.Items.Count == 0 && Items.Count > 0 && failed.Count > 0)
            throw new IOException("部分文件夹无法访问，已保留原列表。");
        return output;
    }
}
