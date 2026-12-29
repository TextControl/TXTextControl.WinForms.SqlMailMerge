CREATE TABLE dbo.Invoices (Id int NOT NULL PRIMARY KEY, Number nvarchar(40) NOT NULL, Customer nvarchar(200) NOT NULL, Address nvarchar(500) NOT NULL, InvoiceDate date NOT NULL);
CREATE TABLE dbo.Items (InvoiceId int NOT NULL REFERENCES dbo.Invoices(Id), Line int NOT NULL, Description nvarchar(500) NOT NULL, Quantity int NOT NULL, UnitPrice decimal(18,2) NOT NULL, PRIMARY KEY (InvoiceId, Line));
