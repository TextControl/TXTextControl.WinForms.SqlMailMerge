using System.Diagnostics;
using TXTextControl;
using TXTextControl.Windows.Forms;
using TXTextControl.Windows.Forms.Ribbon;

namespace SampleInfrastructure;
public class EditorWindow : Form
{
    public TextControl Editor { get; } = new();
    protected Ribbon Ribbon { get; } = new();
    protected RibbonFormattingTab Home { get; } = new();
    protected RibbonInsertTab Insert { get; } = new();
    protected RibbonProofingTab Proofing { get; } = new();
    protected RibbonTab Workflow { get; } = new()
    {
        Text = "Workflow"
    };
    protected FlowLayoutPanel Tools { get; } = new();
    protected Label Status { get; } = new();
    protected Sidebar Sidebar { get; } = new();
    protected Sidebar WorkflowSidebar { get; } = new();

    private RibbonGroup? commandGroup;
    public string OutputFolder { get; private set; }

    public EditorWindow(string title, string folder)
    {
        Text = title;
        Width = 1520;
        Height = 1080;
        MinimumSize = new(1150, 800);
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 10F);
        AutoScaleMode = AutoScaleMode.Dpi;
        OutputFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TextControlSamples", folder);
        Directory.CreateDirectory(OutputFolder);
        Editor.Dock = DockStyle.Fill;
        Editor.Font = new Font("Arial", 10F);
        Editor.FormattingPrinter = "Standard";
        Editor.HideSelection = false;
        Editor.Ribbon = Ribbon;
        var ruler = new RulerBar
        {
            Dock = DockStyle.Top,
            Height = 28
        };
        var vertical = new RulerBar
        {
            Dock = DockStyle.Left,
            Width = 28,
            Alignment = RulerBarAlignment.Left
        };
        var status = new TXTextControl.StatusBar
        {
            Dock = DockStyle.Bottom,
            Height = 25
        };
        Editor.RulerBar = ruler;
        Editor.VerticalRulerBar = vertical;
        Editor.StatusBar = status;
        Ribbon.Controls.Add(Home);
        Ribbon.Controls.Add(Insert);
        Ribbon.Controls.Add(new RibbonPageLayoutTab());
        Ribbon.Controls.Add(Proofing);
        Ribbon.Controls.Add(new RibbonViewTab());
        Ribbon.Controls.Add(Workflow);
        Ribbon.Dock = DockStyle.Top;
        Ribbon.Height = 158;
        Ribbon.HasApplicationMenu = true;
        Ribbon.SelectedIndex = 0;
        Sidebar.TextControl = Editor;
        Sidebar.Dock = DockStyle.Right;
        Sidebar.Width = 280;
        Sidebar.ContentLayout = Sidebar.SidebarContentLayout.Styles;
        Sidebar.IsShown = false;
        Home.StylesSidebar = Sidebar;
        Proofing.CommentsSidebar = Sidebar;
        Proofing.TrackedChangesSidebar = Sidebar;
        Tools.Dock = DockStyle.Fill;
        Tools.FlowDirection = FlowDirection.TopDown;
        Tools.WrapContents = false;
        Tools.AutoScroll = true;
        Tools.Padding = new Padding(12);
        Tools.BackColor = SystemColors.Window;
        WorkflowSidebar.TextControl = Editor;
        WorkflowSidebar.Dock = DockStyle.Right;
        WorkflowSidebar.Width = 300;
        WorkflowSidebar.ContentLayout = Sidebar.SidebarContentLayout.Custom;
        WorkflowSidebar.Content = Tools;
        WorkflowSidebar.Text = "Workflow";
        WorkflowSidebar.IsShown = false;
        Status.Dock = DockStyle.Bottom;
        Status.Height = 32;
        Status.Padding = new Padding(10, 6, 0, 0);
        Status.BackColor = Color.FromArgb(236, 245, 242);
        Status.Text = "Ready";
        var canvas = new Panel
        {
            Dock = DockStyle.Fill
        };
        canvas.Controls.Add(Editor);
        canvas.Controls.Add(vertical);
        canvas.Controls.Add(ruler);
        canvas.Controls.Add(Sidebar);
        canvas.Controls.Add(WorkflowSidebar);
        Controls.Add(canvas);
        Controls.Add(status);
        Controls.Add(Status);
        Controls.Add(Ribbon);
        Shown += (_, _) => Editor.Zoom(85);
    }

    protected void CommandGroup(string title)
    {
        commandGroup = new RibbonGroup
        {
            Text = title,
            RowCount = 3
        };
        commandGroup.DialogBoxLauncher.Visible = false;
        Workflow.RibbonGroups.Add(commandGroup);
    }

    protected RibbonButton Action(string label, Action action, bool fileCommand = false)
    {
        var button = CreateCommand(label, fileCommand);
        button.Click += (_, _) => Guard(action);
        return button;
    }

    private RibbonButton CreateCommand(string label, bool fileCommand = false)
    {
        var button = new RibbonButton
        {
            Text = label,
            DisplayMode = IconTextRelation.SmallIconLabeled,
            IsAddToQuickAccessToolbarEnabled = true
        };
        string? icon = label.ToLowerInvariant() switch
        {
            "new" => "TXITEM_New",
            "open" or "open docx" or "open template" or "open review docx" => "TXITEM_Open",
            "save as" => "TXITEM_SaveAs",
            "print" => "TXITEM_Print",
            "print preview" => "TXITEM_PrintPreview",
            _ when label.StartsWith("Save", StringComparison.Ordinal) => "TXITEM_Save",
            _ when label.StartsWith("Export", StringComparison.Ordinal) => "TXITEM_SaveAs",
            _ => null
        };
        if (icon != null)
        {
            // Native resources use the window's DPI and require its handle.
            Shown += (_, _) =>
            {
                button.SmallIcon = ResourceProvider.GetSmallIcon(icon, this);
                button.LargeIcon = ResourceProvider.GetLargeIcon(icon, this);
            };
        }

        button.ToolTip.Title = label;
        if (fileCommand)
            Ribbon.ApplicationMenuItems.Add(button);
        else
        {
            if (commandGroup == null)
                CommandGroup("Document");
            commandGroup!.RibbonItems.Add(button);
        }

        return button;
    }

    protected RibbonButton AsyncAction(string label, Func<Task> action)
    {
        var button = CreateCommand(label);
        button.Click += async (_, _) =>
        {
            button.Enabled = false;
            try
            {
                await action();
            }
            catch (Exception ex)
            {
                Status.Text = "Could not complete the action: " + ex.Message;
            }
            finally
            {
                button.Enabled = true;
            }
        };
        return button;
    }

    protected void ShowWorkflowPanel(string title)
    {
        WorkflowSidebar.Text = title;
        WorkflowSidebar.IsShown = true;
        Sidebar.IsShown = false;
    }

    protected Label Note(string text)
    {
        var label = new Label
        {
            Text = text,
            AutoSize = true,
            MaximumSize = new Size(254, 0),
            Margin = new Padding(3, 10, 3, 10)
        };
        Tools.Controls.Add(label);
        return label;
    }

    protected void Guard(Action action)
    {
        try
        {
            action();
        }
        catch (Exception ex)
        {
            Status.Text = "Could not complete the action: " + ex.Message;
        }
    }

    protected string? ChooseOutput(string name, string filter)
    {
        using var dialog = new SaveFileDialog
        {
            FileName = name,
            Filter = filter,
            InitialDirectory = OutputFolder,
            OverwritePrompt = true
        };
        return dialog.ShowDialog(this) == DialogResult.OK ? dialog.FileName : null;
    }

    protected string? ChooseInput(string filter)
    {
        using var dialog = new OpenFileDialog
        {
            Filter = filter,
            CheckFileExists = true
        };
        return dialog.ShowDialog(this) == DialogResult.OK ? dialog.FileName : null;
    }

    protected void PickFolder()
    {
        using var dialog = new FolderBrowserDialog
        {
            InitialDirectory = OutputFolder
        };
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            OutputFolder = dialog.SelectedPath;
            Status.Text = "Output folder selected.";
        }
    }

    protected void ShowFile(string path) => Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
    public static string Asset(string name) => Path.Combine(AppContext.BaseDirectory, "Assets", name);
    protected static void Check(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }

    public virtual Task RunChecks() => Task.CompletedTask;
    protected static byte[] Docx(TextControl editor)
    {
        editor.Save(out byte[] bytes, BinaryStreamType.WordprocessingML);
        return bytes;
    }

    protected static void VerifyPdf(string path) => Check(File.ReadAllBytes(path).Take(5).SequenceEqual("%PDF-"u8.ToArray()), "PDF signature: " + Path.GetFileName(path));
}
