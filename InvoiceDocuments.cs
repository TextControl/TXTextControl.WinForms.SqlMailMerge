using SampleInfrastructure;
using TXTextControl;
using TXTextControl.DocumentServer;
using TXTextControl.DocumentServer.DataSources;
using TXTextControl.DocumentServer.Fields;

namespace WinFormsInvoiceGenerator;
public static class InvoiceDocuments
{
    public static byte[] CreateTemplate()
    {
        using var tx = new ServerTextControl();
        tx.Create();
        tx.Load(DocumentFactory.Build("Invoice template", [DocumentFactory.P("INVOICE", "Title"), DocumentFactory.P("Number: [Number]"), DocumentFactory.P("Issued: [InvoiceDate]"), DocumentFactory.P("Bill to", "Heading1"), DocumentFactory.P("[Customer]"), DocumentFactory.P("[Address]"), DocumentFactory.P("Items", "Heading1"), DocumentFactory.P("[Items]"), DocumentFactory.P("Subtotal: [Subtotal]"), DocumentFactory.P("Tax (19%): [Tax]"), DocumentFactory.P("Total due: [Total]", "Heading1"), DocumentFactory.P("Thank you for your business. Payment is due within 30 days.")]), BinaryStreamType.WordprocessingML);
        foreach (var name in new[]
        {
            "Number",
            "InvoiceDate",
            "Customer",
            "Address",
            "Subtotal",
            "Tax",
            "Total"
        }

        )
        {
            var token = "[" + name + "]";
            tx.Select(tx.Find(token, 0, FindOptions.NoMessageBox), token.Length);
            tx.Selection.Text = "";
            var field = new MergeField
            {
                Name = name,
                Text = "«" + name + "»"
            };
            if (name == "InvoiceDate")
                field.DateTimeFormat = "MMMM d, yyyy";
            if (name is "Subtotal" or "Tax" or "Total")
                field.NumericFormat = "$#,##0.00";
            tx.ApplicationFields.Add(field.ApplicationField);
        }

        int start = tx.Find("[Items]", 0, FindOptions.NoMessageBox);
        tx.Select(start, 7);
        tx.Selection.Text = "";
        var info = new MergeBlockInfo("Items")
        {
            ColumnNames = ["Description", "Quantity", "UnitPrice", "LineTotal"]
        };
        var settings = new MergeBlockSettings(BlockTemplateType.TableRow, true);
        new DataSourceManager().InsertMergeBlock(tx, info, settings);
        foreach (ApplicationField applicationField in tx.ApplicationFields)
        {
            var field = new MergeField(applicationField);
            if (field.Name is "UnitPrice" or "LineTotal")
            {
                field.NumericFormat = "$#,##0.00";
            }
        }

        tx.Save(out byte[] template, BinaryStreamType.WordprocessingML);
        return template;
    }

    public static (byte[] Docx, byte[] Pdf, string Text) Merge(byte[] template, Invoice invoice)
    {
        using var tx = new ServerTextControl();
        tx.Create();
        tx.Load(template, BinaryStreamType.WordprocessingML, new LoadSettings { ApplicationFieldFormat = ApplicationFieldFormat.MSWord, LoadSubTextParts = true });
        using var merge = new MailMerge
        {
            TextComponent = tx
        };
        merge.MergeObject(invoice.MergeData());
        tx.Save(out byte[] docx, BinaryStreamType.WordprocessingML);
        tx.Save(out byte[] pdf, BinaryStreamType.AdobePDF);
        return (docx, pdf, tx.Text);
    }

    public static string WriteBatch(byte[] template, IReadOnlyList<Invoice> invoices, string parent)
    {
        string directory = Path.Combine(parent, "Invoices-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + "-" + Guid.NewGuid().ToString("N")[..6]);
        Directory.CreateDirectory(directory);
        foreach (var invoice in invoices)
        {
            var output = Merge(template, invoice);
            string safe = string.Concat(invoice.Number.Select(c => char.IsLetterOrDigit(c) || c == '-' ? c : '_'));
            File.WriteAllBytes(Path.Combine(directory, safe + ".docx"), output.Docx);
            File.WriteAllBytes(Path.Combine(directory, safe + ".pdf"), output.Pdf);
        }

        return directory;
    }
}
