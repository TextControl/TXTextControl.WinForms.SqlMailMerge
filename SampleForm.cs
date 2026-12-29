using SampleInfrastructure;
using TXTextControl;

namespace WinFormsInvoiceGenerator;
public sealed class SampleForm : EditorWindow
{
    private byte[] template = [];
    private List<Invoice> invoices = [];
    private readonly ListBox invoiceList = new()
    {
        Width = 254,
        Height = 130
    };
    private readonly DataGridView items = new()
    {
        Width = 254,
        Height = 180,
        ReadOnly = true,
        AutoGenerateColumns = true,
        AllowUserToAddRows = false,
        RowHeadersVisible = false,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
    };
    public SampleForm() : base("SQL invoice generator · TX Text Control", "InvoiceGenerator")
    {
        Action("Edit template", EditTemplate, true);
        Action("Open template", OpenTemplate, true);
        Action("Save template", SaveTemplate, true);
        Action("Output folder", PickFolder, true);
        Workflow.Text = "Invoices";
        CommandGroup("Generate");
        Note("Invoice");
        Tools.Controls.Add(invoiceList);
        Tools.Controls.Add(items);
        AsyncAction("Preview selected invoice", Preview);
        AsyncAction("Generate all DOCX + PDF", Batch);
        Action("Show template", () =>
        {
            Editor.Load(template, BinaryStreamType.WordprocessingML, new LoadSettings { ApplicationFieldFormat = ApplicationFieldFormat.MSWord, LoadSubTextParts = true });
            Status.Text = "Template view · merge fields and repeating Items block";
        });
        CommandGroup("Data");
        Action("Show invoices", () => ShowWorkflowPanel("Invoices"));
        invoiceList.SelectedIndexChanged += (_, _) =>
        {
            if (invoiceList.SelectedIndex >= 0)
                items.DataSource = invoices[invoiceList.SelectedIndex].Items;
        };
        Shown += (_, _) =>
        {
            Initialize();
            ShowWorkflowPanel("Invoices");
        };
    }

    private void Initialize()
    {
        var database = Path.Combine(OutputFolder, "invoices.db");
        InvoiceStore.Seed(database);
        invoices = InvoiceStore.ReadSqlite(database);
        template = File.Exists(Asset("invoice-template.docx")) ? File.ReadAllBytes(Asset("invoice-template.docx")) : InvoiceDocuments.CreateTemplate();
        foreach (var invoice in invoices)
            invoiceList.Items.Add(invoice.Number + " · " + invoice.Customer);
        invoiceList.SelectedIndex = 0;
        Editor.Load(template, BinaryStreamType.WordprocessingML, new LoadSettings { ApplicationFieldFormat = ApplicationFieldFormat.MSWord, LoadSubTextParts = true });
        Status.Text = "Select an invoice and preview the merged document.";
    }

    private async Task Preview()
    {
        if (invoiceList.SelectedIndex < 0)
            return;
        var invoice = invoices[invoiceList.SelectedIndex];
        Status.Text = "Merging " + invoice.Number + "…";
        var result = await StaWorker.Run(() => InvoiceDocuments.Merge(template, invoice));
        Editor.Load(result.Docx, BinaryStreamType.WordprocessingML);
        Status.Text = $"{invoice.Number} · {invoice.Items.Count} items · total {invoice.Total:C2}";
    }

    private async Task Batch()
    {
        Status.Text = "Generating invoices…";
        var bytes = template.ToArray();
        var result = await StaWorker.Run(() => InvoiceDocuments.WriteBatch(bytes, invoices, OutputFolder));
        Status.Text = $"Saved {invoices.Count} DOCX files and {invoices.Count} PDFs · {Path.GetFileName(result)}";
    }

    private void EditTemplate()
    {
        using var window = new EditorWindow("Invoice template editor", "InvoiceGenerator");
        window.Shown += (_, _) => window.Editor.Load(template, BinaryStreamType.WordprocessingML, new LoadSettings { ApplicationFieldFormat = ApplicationFieldFormat.MSWord, LoadSubTextParts = true });
        window.ShowDialog(this);
        window.Editor.Save(out template, BinaryStreamType.WordprocessingML);
        Editor.Load(template, BinaryStreamType.WordprocessingML, new LoadSettings { ApplicationFieldFormat = ApplicationFieldFormat.MSWord, LoadSubTextParts = true });
        Status.Text = "Template updated for subsequent merges.";
    }

    private void OpenTemplate()
    {
        var path = ChooseInput("Word template (*.docx)|*.docx");
        if (path == null)
            return;
        using var tx = new ServerTextControl();
        tx.Create();
        tx.Load(path, StreamType.WordprocessingML, new LoadSettings { ApplicationFieldFormat = ApplicationFieldFormat.MSWord, LoadSubTextParts = true });
        tx.Save(out template, BinaryStreamType.WordprocessingML);
        Editor.Load(template, BinaryStreamType.WordprocessingML, new LoadSettings { ApplicationFieldFormat = ApplicationFieldFormat.MSWord, LoadSubTextParts = true });
    }

    private void SaveTemplate()
    {
        var path = ChooseOutput("invoice-template.docx", "Word template (*.docx)|*.docx");
        if (path != null)
        {
            File.WriteAllBytes(path, template);
            Status.Text = "Template saved.";
        }
    }

    public override async Task RunChecks()
    {
        var db = Path.Combine(OutputFolder, "test-invoices.db");
        InvoiceStore.Seed(db);
        InvoiceStore.Seed(db);
        var records = InvoiceStore.ReadSqlite(db);
        Check(records.Count == 3 && records.Select(x => x.Items.Count).SequenceEqual(new[] { 2, 3, 4 }), "Seeded invoices and item counts");
        var original = InvoiceDocuments.CreateTemplate();
        File.WriteAllBytes(Asset("invoice-template.docx"), original);
        foreach (var invoice in records)
        {
            var output = await StaWorker.Run(() => InvoiceDocuments.Merge(original, invoice));
            File.WriteAllText(Path.Combine(OutputFolder, "merge-debug.txt"), output.Text);
            Check(output.Text.Contains(invoice.Customer) && output.Text.Contains(invoice.Items.Last().Description), "Merge nested rows");
            Check(!output.Text.Contains("«"), "No unresolved fields");
            File.WriteAllBytes(Path.Combine(OutputFolder, invoice.Number + ".docx"), output.Docx);
            File.WriteAllBytes(Path.Combine(OutputFolder, invoice.Number + ".pdf"), output.Pdf);
            VerifyPdf(Path.Combine(OutputFolder, invoice.Number + ".pdf"));
        }

        var hash = System.Security.Cryptography.SHA256.HashData(original);
        await StaWorker.Run(() => InvoiceDocuments.WriteBatch(original, records, OutputFolder));
        Check(hash.SequenceEqual(System.Security.Cryptography.SHA256.HashData(original)), "Template unchanged");
        Check(records[0].Total == 922.25m, "Decimal subtotal and tax rounding");
        await Preview();
    }
}
