using System.Drawing;
using System.Windows.Forms;

internal sealed class SetupWindow : Form
{
    readonly TextBox folder = new() { Dock = DockStyle.Fill };
    readonly TextBox report = new() { Multiline = true, Dock = DockStyle.Fill,
        ReadOnly = true, ScrollBars = ScrollBars.Vertical, BackColor = SystemColors.Window };
    readonly Button apply = new() { Text = "Применить", Enabled = false, AutoSize = true };
    InstallPlan plan;

    [STAThread]
    static void Main(string[] args)
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new SetupWindow(args.FirstOrDefault()));
    }

    SetupWindow(string path)
    {
        Text = "MTSXLoader   /   Mad Games Tycoon 2";
        Font = new Font("Segoe UI", 10);
        MinimumSize = new Size(680, 480);
        ClientSize = new Size(780, 560);
        StartPosition = FormStartPosition.CenterScreen;
        var panel = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(18),
            ColumnCount = 2, RowCount = 4 };
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        for (int i = 0; i < 4; i++) panel.RowStyles.Add(new RowStyle(
            i == 2 ? SizeType.Percent : SizeType.AutoSize, 100));
        Controls.Add(panel);
        panel.Controls.Add(new Label { Text = "Папка игры", AutoSize = true }, 0, 0);
        panel.Controls.Add(folder, 0, 1);
        var browse = new Button { Text = "Обзор…", AutoSize = true };
        panel.Controls.Add(browse, 1, 1);
        panel.Controls.Add(report, 0, 2);
        panel.SetColumnSpan(report, 2);
        var buttons = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill };
        var scan = new Button { Text = "Проверить установку", AutoSize = true };
        var undo = new Button { Text = "Проверить откат", AutoSize = true };
        buttons.Controls.AddRange(new Control[] { scan, undo });
        panel.Controls.Add(buttons, 0, 3);
        panel.Controls.Add(apply, 1, 3);
        folder.Text = path ?? "";
        report.Text = "Выбери папку с Mad Games Tycoon 2.exe и проверь список изменений.";
        folder.TextChanged += (_, _) => { apply.Enabled = false; report.Clear(); };
        browse.Click += (_, _) =>
        {
            using var dialog = new OpenFileDialog { Filter = "Mad Games Tycoon 2|Mad Games Tycoon 2.exe" };
            if (dialog.ShowDialog(this) == DialogResult.OK)
                folder.Text = Path.GetDirectoryName(dialog.FileName);
        };
        scan.Click += async (_, _) => await Run(false, false);
        undo.Click += async (_, _) => await Run(true, false);
        apply.Click += async (_, _) => await Run(false, true);
    }

    async Task Run(bool undo, bool write)
    {
        if (write && plan.Experimental && MessageBox.Show(this,
            "Сборка прошла статическую проверку. Совместимость в игре не подтверждена. Продолжить?",
            Text, MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2)
            != DialogResult.Yes) return;
        Enabled = false;
        apply.Enabled = false;
        string path = folder.Text;
        try
        {
            if (write)
            {
                await Task.Run(() => plan.Apply());
                report.Text = "Изменения применены и проверены.\r\n\r\n" + plan.Summary;
            }
            else
            {
                report.Text = "Проверка…";
                plan = await Task.Run(() => new InstallPlan(path, undo));
                report.Text = plan.Summary;
                apply.Enabled = plan.HasChanges;
            }
        }
        catch (Exception ex) { report.Text = ex.GetBaseException().Message; }
        finally { Enabled = true; }
    }
}
