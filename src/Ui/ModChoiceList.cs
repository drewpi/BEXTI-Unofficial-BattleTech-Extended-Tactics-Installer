using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace BextInstaller;

/// <summary>
/// Two pages: what gets installed, with the optional mods to tick, and the other mods of the community spreadsheet,
/// which have links only. The mods that are installed every time are shown ticked and cannot be cleared.
/// </summary>
public class ModChoiceList : TabControl
{
    private readonly ModCatalog catalog;
    private readonly Dictionary<string, CheckBox> checkBoxes = new();

    /// <summary>A mod listed under another mod too, with the same state as its own checkbox.</summary>
    private readonly Dictionary<string, List<CheckBox>> mirrors = new();

    private readonly ToolTip descriptions = new();
    private readonly Font headingFont;
    private readonly List<TableLayoutPanel> tables = new();
    private bool isUpdating;

    /// <summary>Raised after the ticked mods changed.</summary>
    public event EventHandler ChosenChanged;

    public ModChoiceList(ModCatalog catalog, Font font)
    {
        this.catalog = catalog;
        Font = font;
        headingFont = new Font(font, FontStyle.Bold);

        AddPage("Install", CreateTable(), FillInstallTable);
        AddPage("Also available", CreateTable(), FillListedTable);
        SizeChanged += (_, _) => WrapLabels();
    }

    /// <summary>The ticked mods.</summary>
    public List<string> ChosenIds => checkBoxes.Where(pair => pair.Value.Checked).Select(pair => pair.Key).ToList();

    public void Choose(ICollection<string> ids)
    {
        isUpdating = true;
        foreach (var pair in checkBoxes)
        {
            pair.Value.Checked = ids.Contains(pair.Key);
        }
        foreach (var pair in mirrors)
        {
            pair.Value.ForEach(box => box.Checked = ids.Contains(pair.Key));
        }
        isUpdating = false;
        ChosenChanged?.Invoke(this, EventArgs.Empty);
    }

    public void ChooseAll() => Choose(checkBoxes.Keys.ToList());

    public void ChooseNone() => Choose(Array.Empty<string>());

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            descriptions.Dispose();
            headingFont.Dispose();
        }
    }

    private static TableLayoutPanel CreateTable()
    {
        var table = new TableLayoutPanel { AutoSize = true, ColumnCount = 1, Padding = new Padding(6, 0, 6, 6) };
        table.Controls.Add(new Label
        {
            Text = "UCU (Unofficial Community Update):  \u2713 works   \u2717 do not use   ? not tested",
            AutoSize = true,
            Margin = new Padding(0, 8, 0, 0)
        });
        return table;
    }

    private static string UcuMark(string ucu)
    {
        switch (ucu)
        {
            case "yes":
                return "\u2713";
            case "no":
                return "\u2717 do not use";
            default:
                return "?";
        }
    }

    private void AddPage(string title, TableLayoutPanel table, Action<TableLayoutPanel> fill)
    {
        // The table is as wide as the page and as high as it needs to be, so the page only scrolls up and down.
        var page = new TabPage(title) { AutoScroll = true, BackColor = SystemColors.Window };
        table.Dock = DockStyle.Top;
        page.Controls.Add(table);
        TabPages.Add(page);
        tables.Add(table);
        fill(table);
    }

    private void AddHeading(TableLayoutPanel table, string text)
    {
        table.Controls.Add(new Label { Text = text, Font = headingFont, AutoSize = true, Margin = new Padding(0, 10, 0, 4) });
    }

    private void FillInstallTable(TableLayoutPanel table)
    {
        foreach (var group in catalog.Choices.GroupBy(mod => mod.Group))
        {
            AddHeading(table, group.Key);
            foreach (var mod in group)
            {
                var box = AddMod(table, mod);
                box.CheckedChanged += (_, _) => UpdateRelatedMods(mod, box.Checked);
                checkBoxes[mod.Id] = box;
            }
        }

        AddHeading(table, "Installed every time");
        // BEXT, ModTek and the asset bundles are named above the list already.
        foreach (var mod in catalog.Mods.Where(mod => mod.AlwaysInstalled && !mod.Hidden && !mod.IsAssetBundle && mod.Group != null))
        {
            var box = AddMod(table, mod);
            box.Checked = true;
            box.Enabled = false;
        }
    }

    private CheckBox AddMod(TableLayoutPanel table, Mod mod)
    {
        var checkBox = new CheckBox { Text = $"{mod.Name}   [UCU {UcuMark(mod.Ucu)}]", AutoSize = true, Margin = new Padding(8, 2, 0, 0) };
        table.Controls.Add(checkBox);
        table.Controls.Add(new Label { Text = mod.Description, AutoSize = true, Margin = new Padding(26, 0, 0, 4) });
        return checkBox;
    }

    private void FillListedTable(TableLayoutPanel table)
    {
        table.Controls.Add(new Label
        {
            Text = "From the community spreadsheet. BEXTI does not install these; each link opens the author's page.",
            AutoSize = true,
            Margin = new Padding(0, 6, 0, 0)
        });
        foreach (var group in catalog.Listed.GroupBy(mod => mod.Group))
        {
            AddHeading(table, group.Key);
            foreach (var mod in group)
            {
                var title = $"{mod.Name} \u2014 {mod.Author}   [UCU {UcuMark(mod.Ucu)}]";
                var link = new LinkLabel { Text = title, AutoSize = true, UseMnemonic = false, Margin = new Padding(8, 2, 0, 0) };
                link.LinkArea = new LinkArea(0, mod.Name.Length);
                link.LinkClicked += (_, _) => Process.Start(mod.Link);
                var text = string.Join(" ", new[] { mod.Description, mod.Note, mod.AiGenerated ? "The pictures are AI generated." : "" }.Where(part => part != ""));
                table.Controls.Add(link);
                table.Controls.Add(new Label { Text = text, AutoSize = true, UseMnemonic = false, Margin = new Padding(26, 0, 0, 4) });
            }
        }
    }

    private void UpdateRelatedMods(Mod mod, bool isChosen)
    {
        // Choose() ticks boxes too, and those changes should not set off others.
        if (isUpdating)
        {
            return;
        }
        Choose(isChosen ? AddRelated(mod) : RemoveDependents(mod));
    }

    private HashSet<string> AddRelated(Mod mod)
    {
        var ids = catalog.WithRequirements(new[] { mod.Id });
        ids.UnionWith(ids.SelectMany(id => catalog.Find(id).Suggests).ToList());
        ids.UnionWith(ChosenIds);
        return ids;
    }

    private List<string> RemoveDependents(Mod mod)
    {
        return ChosenIds.Where(id => !catalog.WithRequirements(new[] { id }).Contains(mod.Id)).ToList();
    }

    /// <summary>A label only wraps its text when it has a maximum width.</summary>
    private void WrapLabels()
    {
        var width = Math.Max(200, ClientSize.Width - 80);
        foreach (var label in tables.SelectMany(table => table.Controls.OfType<Label>()))
        {
            label.MaximumSize = new Size(width, 0);
        }
    }
}
