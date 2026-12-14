using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Input;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Controls.Primitives;

public partial class MenuApp
{
    string genre = "", tag = "";
    bool batch;
    int anchor = -1;
    void ResetFilters()
    {
        genre = "";
        tag = "";
    }

    void InitFilters()
    {
        list.Tag = Visibility.Collapsed;
        Btn("AddTag").Click += (s, e) => NewLabel(null);
        Btn("Batch").Click += (s, e) => SetBatch(!batch);
        Btn("ApplyBatch").Click += (s, e) => Classify(list.SelectedItems.Cast<Game>().ToArray());
        Btn("PickAll").Click += (s, e) => list.SelectAll();
        Btn("PickNone").Click += (s, e) => list.UnselectAll();
        list.SelectionChanged += (s, e) => UpdateBatch();
        list.PreviewMouseLeftButtonDown += (s, e) =>
        {
            if (!batch || busy)
                return;
            var row = ItemsControl.ContainerFromElement(list, e.OriginalSource as DependencyObject) as ListBoxItem;
            if (row == null)
                return;
            e.Handled = true;
            int to = list.ItemContainerGenerator.IndexFromContainer(row);
            if (Keyboard.Modifiers.HasFlag(ModifierKeys.Shift) && anchor >= 0 && anchor < list.Items.Count)
            {
                for (int i = Math.Min(to, anchor); i <= Math.Max(to, anchor); i++)
                    if (!list.SelectedItems.Contains(list.Items[i]))
                        list.SelectedItems.Add(list.Items[i]);
            }
            else
            {
                row.IsSelected = !row.IsSelected;
                anchor = to;
            }
        };
        list.PreviewMouseRightButtonDown += (s, e) =>
        {
            var row = ItemsControl.ContainerFromElement(list, e.OriginalSource as DependencyObject) as ListBoxItem;
            if (row == null || busy)
                return;
            e.Handled = true;
            if (!row.IsSelected)
            {
                list.UnselectAll();
                row.IsSelected = true;
            }

            var picked = list.SelectedItems.Cast<Game>().ToArray();
            if (picked.Length == 0)
                return;
            var cm = new ContextMenu
            {
                FontFamily = win.FontFamily,
                FontSize = 14,
                PlacementTarget = row,
                Placement = PlacementMode.MousePoint
            };
            var change = new MenuItem
            {
                Header = picked.Length == 1 ? "编辑分类和标签…" : "批量分类  ·  " + picked.Length + " 款…"
            };
            change.Click += (a, b) => Classify(picked);
            cm.Items.Add(change);
            if (picked.Length == 1)
            {
                var edit = new MenuItem
                {
                    Header = "名称与启动程序…"
                };
                edit.Click += (a, b) => Edit(picked[0], false);
                cm.Items.Add(edit);
            }

            cm.IsOpen = true;
        };
    }

    void SetBatch(bool on)
    {
        batch = on;
        anchor = -1;
        list.Tag = on ? Visibility.Visible : Visibility.Collapsed;
        Btn("Batch").Content = on ? "退出多选" : "批量分类";
        Btn("ApplyBatch").Visibility = Ui<DockPanel>("SelectionBar").Visibility = (Visibility)list.Tag;
        if (!on)
            list.UnselectAll();
        Btn("Add").IsEnabled = !on && !busy;
        UpdateBatch();
    }

    void UpdateBatch()
    {
        int n = list.SelectedItems.Count;
        Btn("ApplyBatch").IsEnabled = n > 0 && !busy;
        Btn("ApplyBatch").Content = "编辑所选 (" + n + ")";
    }

    void DrawFilters(List<Game> group)
    {
        var box = Ui<StackPanel>("GenreList");
        var labels = Ui<StackPanel>("TagList");
        box.Children.Clear();
        labels.Children.Clear();
        var a = group.Where(g => tag == "" || g.Tags.Contains(tag)).ToList();
        var b = group.Where(InGenre).ToList();
        Nav(box, "", "全部分类", a.Count, true);
        foreach (var key in Tax.Keys)
            Nav(box, key, Tax.Full(key), a.Count(g => g.Genres.Contains(key)), true);
        Nav(box, "未分类", "未分类", a.Count(g => g.Genres.Count == 0), true);
        Nav(labels, "", "全部标签", b.Count, false);
        foreach (var key in lib.Labels)
            Nav(labels, key, "#  " + key, b.Count(g => g.Tags.Contains(key)), false);
    }

    bool InGenre(Game g)
    {
        return genre == "" || (genre == "未分类" ? g.Genres.Count == 0 : g.Genres.Contains(genre));
    }

    void Nav(StackPanel panel, string key, string caption, int n, bool isGenre)
    {
        bool selected = (isGenre ? genre : tag) == key;
        var row = new Button
        {
            Style = Btn("Add").Style,
            Tag = key,
            Height = 30,
            Padding = new Thickness(0),
            Margin = new Thickness(0, 1, 0, 1),
            FontSize = 13,
            Background = selected ? ColorOf("#E8EFFF") : Brushes.Transparent,
            Foreground = ColorOf(selected ? "#224FCC" : "#354966"),
            FontWeight = selected ? FontWeights.DemiBold : FontWeights.Normal,
            ToolTip = caption + (isGenre || key == "" ? "" : "  ·  右键管理标签")
        };
        var grid = new Grid
        {
            Width = 139,
            VerticalAlignment = VerticalAlignment.Center
        };
        grid.ColumnDefinitions.Add(new ColumnDefinition());
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var name = new TextBlock
        {
            Text = caption,
            TextTrimming = TextTrimming.CharacterEllipsis,
            VerticalAlignment = VerticalAlignment.Center
        };
        var count = new TextBlock
        {
            Text = n.ToString(),
            FontSize = 12,
            VerticalAlignment = VerticalAlignment.Center,
            Foreground = ColorOf(selected ? "#2857DB" : "#7B8DA8")
        };
        Grid.SetColumn(count, 1);
        grid.Children.Add(name);
        grid.Children.Add(count);
        if (isGenre && key != "")
        {
            name.Margin = new Thickness(13, 0, 0, 0);
            grid.Children.Add(new Border { Width = 6, Height = 6, CornerRadius = new CornerRadius(3), Background = ColorOf(Tax.Ink(key)), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center });
        }

        row.Content = grid;
        row.Click += (s, e) =>
        {
            if (isGenre)
                genre = selected ? "" : key;
            else
                tag = selected ? "" : key;
            ShowList();
        };
        if (!isGenre && key != "")
        {
            var cm = new ContextMenu
            {
                FontFamily = win.FontFamily,
                FontSize = 14
            };
            var rename = new MenuItem
            {
                Header = "重命名标签…"
            };
            rename.Click += (s, e) => NewLabel(key);
            var del = new MenuItem
            {
                Header = "移除标签…"
            };
            del.Click += (s, e) =>
            {
                if (busy)
                    return;
                if (MessageBox.Show(win, "移除所有游戏上的“" + key + "”标签？游戏文件会保留。", "移除标签", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes)
                    return;
                lib.Labels.Remove(key);
                foreach (var g in lib.Items)
                    g.Tags.Remove(key);
                if (tag == key)
                    tag = "";
                foreach (var g in lib.Items)
                    g.Notify("");
                Save();
                ShowList();
            };
            cm.Items.Add(rename);
            cm.Items.Add(del);
            row.ContextMenu = cm;
        }

        panel.Children.Add(row);
    }

    Window Dialog(string title, double width)
    {
        return new Window
        {
            Owner = win,
            Title = title,
            FontFamily = win.FontFamily,
            FontSize = 14,
            Foreground = win.Foreground,
            Background = Brushes.White,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            ShowInTaskbar = false,
            Width = width,
            SizeToContent = SizeToContent.Height,
            ResizeMode = ResizeMode.NoResize
        };
    }

    Button ActionBtn(string caption, bool primary = false)
    {
        var b = new Button
        {
            Content = caption,
            Style = Btn("Add").Style,
            MinWidth = 78,
            Margin = new Thickness(8, 0, 0, 0)
        };
        if (primary)
        {
            b.Background = ColorOf("#2857DB");
            b.Foreground = Brushes.White;
        }

        return b;
    }

    void NewLabel(string old)
    {
        if (busy)
            return;
        var dlg = Dialog(old == null ? "新建标签" : "重命名标签", 390);
        var panel = new StackPanel
        {
            Margin = new Thickness(22)
        };
        dlg.Content = panel;
        panel.Children.Add(new TextBlock { Text = "标签名称（最多 16 个字）", FontWeight = FontWeights.Bold });
        var input = new TextBox
        {
            Text = old ?? "",
            Padding = new Thickness(7),
            Margin = new Thickness(0, 10, 0, 16),
            MaxLength = 16
        };
        panel.Children.Add(input);
        var foot = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right
        };
        panel.Children.Add(foot);
        var ok = ActionBtn("保存", true);
        var cancel = ActionBtn("取消");
        cancel.IsCancel = true;
        ok.IsDefault = true;
        foot.Children.Add(cancel);
        foot.Children.Add(ok);
        ok.Click += (s, e) =>
        {
            string t = input.Text.Trim();
            if (!Tax.LabelOK(t, lib.Labels.Where(l => l != old).ToList()))
            {
                MessageBox.Show(dlg, "请换一个没有用过的标签名。");
                return;
            }

            dlg.DialogResult = true;
        };
        dlg.Loaded += (s, e) =>
        {
            input.Focus();
            input.SelectAll();
        };
        if (dlg.ShowDialog() != true)
            return;
        string v = input.Text.Trim();
        if (old == null)
            lib.Labels.Add(v);
        else
        {
            lib.Labels[lib.Labels.IndexOf(old)] = v;
            foreach (var g in lib.Items)
                if (g.Tags.Contains(old))
                    g.Tags[g.Tags.IndexOf(old)] = v;
            if (tag == old)
                tag = v;
            foreach (var g in lib.Items)
                g.Notify("");
        }

        Save();
        ShowList(false);
        Status("已保存标签“" + v + "”，右键游戏即可添加标签。");
    }

    public void Classify(Game[] games)
    {
        if (busy || games.Length == 0)
            return;
        bool multi = games.Length > 1;
        var dlg = Dialog(multi ? "批量分类" : "分类和标签", 555);
        var basePanel = new StackPanel
        {
            Margin = new Thickness(24, 19, 24, 22)
        };
        dlg.Content = new ScrollViewer
        {
            Content = basePanel,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            MaxHeight = Math.Max(300, SystemParameters.WorkArea.Height - 65)
        };
        basePanel.Children.Add(new TextBlock { Text = multi ? "已选 " + games.Length + " 款游戏" : games[0].Name, FontWeight = FontWeights.Bold, FontSize = 18, TextTrimming = TextTrimming.CharacterEllipsis });
        var note = new TextBlock
        {
            Margin = new Thickness(0, 7, 0, 16),
            FontSize = 13,
            Foreground = ColorOf("#597090"),
            Text = multi ? "横线表示部分游戏已选。只修改你点过的项。" : (games[0].Locked ? "手动分类，刷新时保留" : games[0].Reason ?? "手动选择分类"),
            TextWrapping = TextWrapping.Wrap
        };
        basePanel.Children.Add(note);
        var wrap = new WrapPanel();
        var tags = new WrapPanel();
        var edits = new Dictionary<string, bool?>();
        var changes = new Dictionary<string, bool?>();
        var labels = lib.Labels.ToList();
        var head = new DockPanel
        {
            Margin = new Thickness(0, 0, 0, 8)
        };
        basePanel.Children.Add(head);
        var clear = ActionBtn("设为未分类");
        var reset = ActionBtn("恢复自动");
        clear.Height = reset.Height = 31;
        clear.FontSize = reset.FontSize = 12;
        DockPanel.SetDock(reset, Dock.Right);
        DockPanel.SetDock(clear, Dock.Right);
        head.Children.Add(reset);
        head.Children.Add(clear);
        head.Children.Add(new TextBlock { Text = "游戏分类  ·  可多选", VerticalAlignment = VerticalAlignment.Center, FontWeight = FontWeights.Bold });
        basePanel.Children.Add(wrap);
        bool automatic = false, uncat = false;
        Action<string, bool> option = (k, isGenre) =>
        {
            var set = isGenre ? edits : changes;
            int n = games.Count(g => isGenre ? g.Genres.Contains(k) : g.Tags.Contains(k));
            bool? current = n == 0 ? false : n == games.Length ? true : (bool? )null;
            var c = new CheckBox
            {
                Content = new TextBlock
                {
                    Text = isGenre ? Tax.Full(k) : k,
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    MaxWidth = 134
                },
                Tag = k,
                IsChecked = current,
                Height = 34,
                Width = 159,
                VerticalContentAlignment = VerticalAlignment.Center,
                FontSize = 13,
                ToolTip = k
            };
            c.Click += (s, e) =>
            {
                set[k] = c.IsChecked;
            };
            (isGenre ? wrap : tags).Children.Add(c);
        };
        foreach (string k in Tax.Keys)
            option(k, true);
        clear.Click += (s, e) =>
        {
            uncat = true;
            automatic = false;
            wrap.IsEnabled = true;
            edits.Clear();
            foreach (CheckBox c in wrap.Children)
            {
                c.IsChecked = false;
                edits[(string)c.Tag] = false;
            }

            note.Text = "已清空分类。可以重新勾选，保存后生效。";
        };
        reset.Click += (s, e) =>
        {
            automatic = !automatic;
            uncat = false;
            edits.Clear();
            wrap.Children.Clear();
            foreach (var key in Tax.Keys)
                option(key, true);
            wrap.IsEnabled = !automatic;
            note.Text = automatic ? "保存后将重新识别分类，保留个人标签。" : "已取消恢复自动分类。";
        };
        basePanel.Children.Add(new Border { Height = 1, Background = ColorOf("#E6EBF5"), Margin = new Thickness(0, 10, 0, 14) });
        basePanel.Children.Add(new TextBlock { Text = "我的标签", FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 6) });
        basePanel.Children.Add(new ScrollViewer { Content = tags, MaxHeight = 140, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
        foreach (string k in labels)
            option(k, false);
        var input = new TextBox
        {
            Padding = new Thickness(7),
            VerticalContentAlignment = VerticalAlignment.Center,
            MaxLength = 16,
            ToolTip = "输入标签名称，保存时自动应用到选中的游戏"
        };
        var line = new DockPanel
        {
            Margin = new Thickness(0, 12, 0, 0)
        };
        var plus = ActionBtn("新建并勾选");
        DockPanel.SetDock(plus, Dock.Right);
        line.Children.Add(plus);
        line.Children.Add(input);
        basePanel.Children.Add(line);
        Func<bool> create = () =>
        {
            var v = input.Text.Trim();
            if (!Tax.LabelOK(v, labels))
            {
                MessageBox.Show(dlg, "请填写不重复的标签名，最多 16 个字。");
                return false;
            }

            labels.Insert(0, v);
            option(v, false);
            var cb = (CheckBox)tags.Children[tags.Children.Count - 1];
            cb.IsChecked = true;
            changes[v] = true;
            tags.Children.Remove(cb);
            tags.Children.Insert(0, cb);
            input.Clear();
            cb.BringIntoView();
            return true;
        };
        plus.Click += (s, e) => create();
        var actions = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 21, 0, 0)
        };
        var ok = ActionBtn("保存", true);
        var cancel = ActionBtn("取消");
        cancel.IsCancel = true;
        ok.IsDefault = true;
        actions.Children.Add(cancel);
        actions.Children.Add(ok);
        basePanel.Children.Add(actions);
        ok.Click += (s, e) =>
        {
            if (input.Text.Trim().Length > 0 && !create())
                return;
            dlg.DialogResult = true;
        };
        if (dlg.ShowDialog() != true)
            return;
        lib.Labels = labels;
        Tax.Apply(games, edits, changes, automatic, uncat && !edits.Values.Any(v => v == true));
        foreach (var g in games)
            g.Notify("");
        Save();
        if (batch)
            SetBatch(false);
        ShowList(false);
        Status("已更新 " + games.Length + " 款游戏的分类和标签");
    }
}
