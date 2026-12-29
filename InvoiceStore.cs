using Microsoft.Data.Sqlite;
using Microsoft.Data.SqlClient;
using System.Data.Common;
using System.Globalization;

namespace WinFormsInvoiceGenerator;
public sealed record InvoiceItem(string Description, int Quantity, decimal UnitPrice)
{
    public decimal LineTotal => decimal.Round(Quantity * UnitPrice, 2, MidpointRounding.AwayFromZero);
}

public sealed record Invoice(int Id, string Number, string Customer, string Address, DateTime InvoiceDate, List<InvoiceItem> Items)
{
    public decimal Subtotal => Items.Sum(i => i.LineTotal);
    public decimal Tax => decimal.Round(Subtotal * 0.19m, 2, MidpointRounding.AwayFromZero);
    public decimal Total => Subtotal + Tax;

    public object MergeData() => new
    {
        Number,
        Customer,
        Address,
        InvoiceDate,
        Subtotal,
        Tax,
        Total,
        Items = Items.Select(i => new { i.Description, i.Quantity, i.UnitPrice, i.LineTotal }).ToArray()
    };
}

public static class InvoiceStore
{
    public static void Seed(string path)
    {
        using var db = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = path }.ToString());
        db.Open();
        using var transaction = db.BeginTransaction();
        using var command = db.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            CREATE TABLE IF NOT EXISTS Invoices(Id INTEGER PRIMARY KEY, Number TEXT NOT NULL, Customer TEXT NOT NULL, Address TEXT NOT NULL, InvoiceDate TEXT NOT NULL);
            CREATE TABLE IF NOT EXISTS Items(InvoiceId INTEGER NOT NULL, Line INTEGER NOT NULL, Description TEXT NOT NULL, Quantity INTEGER NOT NULL, UnitPrice TEXT NOT NULL, PRIMARY KEY(InvoiceId,Line));
            """;
        command.ExecuteNonQuery();
        for (int id = 1; id <= 3; id++)
        {
            command.Parameters.Clear();
            command.CommandText = "INSERT OR IGNORE INTO Invoices VALUES($id,$number,$customer,$address,$date)";
            command.Parameters.AddWithValue("$id", id);
            command.Parameters.AddWithValue("$number", $"INV-2027-{id:D3}");
            command.Parameters.AddWithValue("$customer", new[] { "Alpine Retail", "Harbor Design", "Maple Services" }[id - 1]);
            command.Parameters.AddWithValue("$address", "42 Example Street, Sample City");
            command.Parameters.AddWithValue("$date", "2027-01-04");
            command.ExecuteNonQuery();
            for (int line = 1; line <= id + 1; line++)
            {
                command.Parameters.Clear();
                command.CommandText = "INSERT OR IGNORE INTO Items VALUES($id,$line,$description,$quantity,$price)";
                command.Parameters.AddWithValue("$id", id);
                command.Parameters.AddWithValue("$line", line);
                command.Parameters.AddWithValue("$description", new[] { "Implementation", "Training", "Support", "Hosting" }[line - 1]);
                command.Parameters.AddWithValue("$quantity", line + 1);
                command.Parameters.AddWithValue("$price", new[] { 125m, 175m, 45m, 15m }[line - 1].ToString(CultureInfo.InvariantCulture));
                command.ExecuteNonQuery();
            }
        }

        transaction.Commit();
    }

    public static List<Invoice> ReadSqlite(string path)
    {
        using var db = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = path }.ToString());
        db.Open();
        return Read(db);
    }

    public static List<Invoice> ReadSqlServer(string connectionString)
    {
        using var db = new SqlConnection(connectionString);
        db.Open();
        return Read(db);
    }

    private static List<Invoice> Read(DbConnection db)
    {
        var records = new List<Invoice>();
        using (var command = db.CreateCommand())
        {
            command.CommandText = "SELECT Id,Number,Customer,Address,InvoiceDate FROM Invoices ORDER BY Id";
            using var reader = command.ExecuteReader();
            while (reader.Read())
                records.Add(new(reader.GetInt32(0), reader.GetString(1), reader.GetString(2), reader.GetString(3), Convert.ToDateTime(reader.GetValue(4), CultureInfo.InvariantCulture), []));
        }

        foreach (var invoice in records)
        {
            using var command = db.CreateCommand();
            command.CommandText = "SELECT Description,Quantity,UnitPrice FROM Items WHERE InvoiceId=@id ORDER BY Line";
            var parameter = command.CreateParameter();
            parameter.ParameterName = "@id";
            parameter.Value = invoice.Id;
            command.Parameters.Add(parameter);
            using var reader = command.ExecuteReader();
            while (reader.Read())
                invoice.Items.Add(new(reader.GetString(0), reader.GetInt32(1), Convert.ToDecimal(reader.GetValue(2), CultureInfo.InvariantCulture)));
        }

        return records;
    }
}
