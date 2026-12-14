using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Serialization;

public partial class Game
{
    public List<string> Genres = new List<string>();
    public List<string> Tags = new List<string>();
    public string HintCodes, Reason;
    public bool Locked, Classified;
    public string GenreText
    {
        get
        {
            return Genres.Count == 0 ? "未分类" : String.Join(" + ", Genres);
        }
    }

    public string TagText
    {
        get
        {
            return String.Join("   ", Tags.Select(x => "#" + x));
        }
    }

    public string Explanation
    {
        get
        {
            return (Locked ? "手动分类" : Reason ?? "未找到足够的分类线索") + "  ·  " + GenreText + (Tags.Count == 0 ? "" : "\n" + TagText) + "\n点击修改分类和标签";
        }
    }

    public string BadgeBack
    {
        get
        {
            return Tax.Back(Genres.FirstOrDefault());
        }
    }

    public string BadgeInk
    {
        get
        {
            return Tax.Ink(Genres.FirstOrDefault());
        }
    }

    public void CopyClassification(Game old)
    {
        Genres = new List<string>(old.Genres);
        Tags = new List<string>(old.Tags);
        Locked = old.Locked;
        Classified = old.Classified;
        HintCodes = old.HintCodes;
        Reason = old.Reason;
    }

    public void FillClassification()
    {
        if (!Classified)
        {
            var text = String.Join("\n", Paths);
            if (Regex.IsMatch(text, "官中|官方中文|官方繁中|官方简中"))
                Tags.Add("官中");
            if (Regex.IsMatch(text, "汉化|漢化"))
                Tags.Add("汉化");
            Tags = Tags.Distinct().ToList();
        }

        if (!Locked)
            Predict();
        Classified = true;
    }

    static bool NovelFiles(string folder, string exe)
    {
        try
        {
            string managed = Path.Combine(folder, Path.GetFileNameWithoutExtension(exe) + "_Data", "Managed");
            if (Directory.Exists(managed) && Directory.GetFiles(managed, "*Naninovel*.dll").Length > 0)
                return true;
            if (Directory.Exists(Path.Combine(folder, "resources", "app", "tyrano")) || Directory.Exists(Path.Combine(folder, "tyrano")) || Directory.Exists(Path.Combine(folder, "www", "tyrano")))
                return true;
            string pack = Path.Combine(folder, "resources", "app.asar");
            if (File.Exists(pack))
            {
                using (var f = new FileStream(pack, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                {
                    var bytes = new byte[131072];
                    int size = f.Read(bytes, 0, bytes.Length);
                    var header = System.Text.Encoding.UTF8.GetString(bytes, 0, size);
                    return header.Contains("tyrano") && (header.Contains("scenario") || header.Contains("kag.js"));
                }
            }
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }

        return false;
    }

    public void Predict()
    {
        Locked = false;
        var t = Name + " " + Exe;
        var codes = new HashSet<string>();
        foreach (string c in Tax.Keys.Take(6))
        {
            if (Regex.IsMatch(t, @"(?i)(?<![a-z])" + c + @"(?![a-z])"))
                codes.Add(c);
        }

        if (Regex.IsMatch(t, "(?i)(?<![a-z])(?:arpg|动作角色扮演)(?![a-z])"))
        {
            codes.Add("ACT");
            codes.Add("RPG");
        }

        if (Regex.IsMatch(t, "(?i)(?<![a-z])(?:srpg|战棋)(?![a-z])"))
        {
            codes.Add("SLG");
            codes.Add("RPG");
        }

        if (Regex.IsMatch(t, "(?i)文字冒险|视觉小说|视觉小说游戏|galgame|ビジュアルノベル|visual novel"))
            codes.Add("ADV");
        if (Regex.IsMatch(t, "角色扮演"))
            codes.Add("RPG");
        if (Regex.IsMatch(t, "模拟经营|模拟养成|经营模拟|经营养成"))
            codes.Add("SIM");
        if (Regex.IsMatch(t, "回合策略|即时战略|模拟策略|策略游戏|塔防"))
            codes.Add("SLG");
        if (Regex.IsMatch(t, "动作游戏|横版动作|动作冒险"))
            codes.Add("ACT");
        if (Regex.IsMatch(t, "射击游戏|弹幕射击|飞行射击"))
            codes.Add("STG");
        Reason = "根据名称或路径识别";
        if (!String.IsNullOrWhiteSpace(HintCodes))
        {
            var hints = HintCodes.Split(',');
            foreach (var c in hints)
                if (Tax.Keys.Contains(c))
                    codes.Add(c);
            Reason = codes.Count > 0 ? "根据游戏名与目录线索推测" : null;
        }

        if (codes.Count == 0)
        {
            var d = Dir;
            Func<string, bool> f = n => File.Exists(Path.Combine(d, n));
            if (f(@"www\js\rpg_core.js") || f(@"js\rmmz_core.js") || f(@"js\rpg_core.js") || f(@"Data\Scripts.rvdata2") || f("Game.rgss3a") || f("Game.rgssad") || f("Game.rgss2a") || (f(@"Data\System.json") && f(@"Data\Map001.json")) || Directory.Exists(Path.Combine(d, @"Data\BasicData")))
            {
                codes.Add("RPG");
                Reason = "根据 RPG 引擎文件推测";
            }
            else if (Directory.Exists(Path.Combine(d, "renpy")) || f("scenario.xp3") || f("nscript.dat") || f("data.xp3") || f("bgimage.xp3") || f("data.ypf") || f("script.arc") || f("tyrano.js") || (f("0.txt") && f("onscripter.exe")) || NovelFiles(d, Exe))
            {
                codes.Add("ADV");
                Reason = "根据文字冒险引擎文件推测";
            }
            else
                Reason = "没有足够线索";
        }

        Genres = Tax.Keys.Where(codes.Contains).ToList();
    }
}

public partial class Library
{
    public int Schema;
    public List<string> Labels = new List<string>();
    public void Upgrade()
    {
        if (Schema < 2)
        {
            foreach (var t in new[]
            {
                "汉化",
                "官中",
                "已通关",
                "待玩"
            }

            )
                if (!Labels.Contains(t))
                    Labels.Add(t);
        }

        foreach (var g in Items)
        {
            if (!g.Classified)
                g.FillClassification();
            foreach (string t in g.Tags)
                if (!Labels.Contains(t))
                    Labels.Add(t);
        }

        Schema = 2;
    }
}

public static class Tax
{
    public static readonly string[] Keys =
    {
        "SLG",
        "ADV",
        "RPG",
        "ACT",
        "SIM",
        "STG",
        "其他"
    };
    public static readonly string[] Names =
    {
        "模拟策略",
        "文字冒险",
        "角色扮演",
        "动作",
        "模拟经营",
        "射击",
        "其他"
    };
    static readonly string[] swatches =
    {
        "#E3EEFF",
        "#EEE8FF",
        "#DBF5EF",
        "#FFE8DC",
        "#FCE9F3",
        "#FFF1C9",
        "#E5E9F2",
        "#EDF0F6"
    };
    static readonly string[] inks =
    {
        "#225BCC",
        "#6942B6",
        "#087669",
        "#AB491A",
        "#AC3F77",
        "#8B620D",
        "#495B77",
        "#68778D"
    };
    static int Id(string k)
    {
        int i = Array.IndexOf(Keys, k);
        return i < 0 ? 7 : i;
    }

    public static string Back(string k)
    {
        return swatches[Id(k)];
    }

    public static string Ink(string k)
    {
        return inks[Id(k)];
    }

    public static string Full(string k)
    {
        int i = Id(k);
        return i < 6 ? k + "   " + Names[i] : k;
    }

    public static string Search(Game g)
    {
        return String.Join(" ", g.Genres.Select(Full)) + " " + g.GenreText + " " + String.Join(" ", g.Tags);
    }

    public static bool LabelOK(string t, List<string> existing)
    {
        return !String.IsNullOrWhiteSpace(t) && t.Length <= 16 && !t.Any(Char.IsControl) && !existing.Contains(t, StringComparer.OrdinalIgnoreCase) && !Keys.Concat(Names).Concat(new[] { "未分类", "全部分类", "全部标签" }).Contains(t, StringComparer.OrdinalIgnoreCase);
    }

    public static void Apply(Game[] games, Dictionary<string, bool?> genres, Dictionary<string, bool?> tags, bool reset, bool clear)
    {
        foreach (var g in games)
        {
            if (reset)
                g.Predict();
            else if (clear)
            {
                g.Genres.Clear();
                g.Locked = true;
            }
            else if (genres.Any(p => p.Value.HasValue))
            {
                var set = new HashSet<string>(g.Genres);
                foreach (var p in genres)
                    if (p.Value == true)
                        set.Add(p.Key);
                    else if (p.Value == false)
                        set.Remove(p.Key);
                g.Genres = Keys.Where(set.Contains).ToList();
                g.Locked = true;
            }

            foreach (var p in tags)
                if (p.Value == true && !g.Tags.Contains(p.Key))
                    g.Tags.Add(p.Key);
                else if (p.Value == false)
                    g.Tags.Remove(p.Key);
            g.Classified = true;
        }
    }
}
