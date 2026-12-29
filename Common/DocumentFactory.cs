using System.IO.Compression;
using System.Xml.Linq;
using System.Drawing.Imaging;

namespace SampleInfrastructure;
public static class DocumentFactory
{
    private static readonly XNamespace W = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";
    private static readonly XNamespace R = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
    public static XElement P(string text, string? style = null) => new(W + "p", new XElement(W + "pPr", style == null ? null : new XElement(W + "pStyle", new XAttribute(W + "val", style))), new XElement(W + "r", new XElement(W + "t", text)));
    public static XElement Break() => new(W + "p", new XElement(W + "r", new XElement(W + "br", new XAttribute(W + "type", "page"))));
    public static XElement Table(params string[][] rows) => new(W + "tbl", new XElement(W + "tblPr", new XElement(W + "tblW", new XAttribute(W + "w", 9000), new XAttribute(W + "type", "dxa")), new XElement(W + "tblBorders", new[] { "top", "left", "bottom", "right", "insideH", "insideV" }.Select(n => new XElement(W + n, new XAttribute(W + "val", "single"), new XAttribute(W + "sz", 4), new XAttribute(W + "color", "D2CCDF"))))), rows.Select((row, i) => new XElement(W + "tr", i == 0 ? new XElement(W + "trPr", new XElement(W + "tblHeader")) : null, row.Select(value => new XElement(W + "tc", new XElement(W + "tcPr", new XElement(W + "tcW", new XAttribute(W + "w", 9000 / row.Length), new XAttribute(W + "type", "dxa")), i == 0 ? new XElement(W + "shd", new XAttribute(W + "fill", "EDE5F5")) : null), P(value))))));
    public static byte[] Build(string title, IEnumerable<XElement> body, bool image = false)
    {
        using var stream = new MemoryStream();
        using (var zip = new ZipArchive(stream, ZipArchiveMode.Create, true))
        {
            void Put(string name, string content)
            {
                using var writer = new StreamWriter(zip.CreateEntry(name).Open());
                writer.Write(content);
            }

            Put("[Content_Types].xml", """
                <Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types"><Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/><Default Extension="xml" ContentType="application/xml"/><Default Extension="png" ContentType="image/png"/><Override PartName="/word/document.xml" ContentType="application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml"/><Override PartName="/word/styles.xml" ContentType="application/vnd.openxmlformats-officedocument.wordprocessingml.styles+xml"/><Override PartName="/word/header.xml" ContentType="application/vnd.openxmlformats-officedocument.wordprocessingml.header+xml"/><Override PartName="/word/footer.xml" ContentType="application/vnd.openxmlformats-officedocument.wordprocessingml.footer+xml"/><Override PartName="/docProps/core.xml" ContentType="application/vnd.openxmlformats-package.core-properties+xml"/></Types>
                """);
            Put("_rels/.rels", """
                <Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="r1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="word/document.xml"/><Relationship Id="r2" Type="http://schemas.openxmlformats.org/package/2006/relationships/metadata/core-properties" Target="docProps/core.xml"/></Relationships>
                """);
            Put("word/_rels/document.xml.rels", """
                <Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="styles" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles" Target="styles.xml"/><Relationship Id="header" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/header" Target="header.xml"/><Relationship Id="footer" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/footer" Target="footer.xml"/><Relationship Id="image" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/image" Target="media/workflow.png"/><Relationship Id="link" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/hyperlink" Target="https://www.textcontrol.com/" TargetMode="External"/></Relationships>
                """);
            Put("word/styles.xml", """
                <w:styles xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main"><w:docDefaults><w:rPrDefault><w:rPr><w:rFonts w:ascii="Arial" w:hAnsi="Arial"/><w:sz w:val="22"/><w:lang w:val="en-US"/></w:rPr></w:rPrDefault><w:pPrDefault><w:pPr><w:spacing w:after="180" w:line="280" w:lineRule="auto"/></w:pPr></w:pPrDefault></w:docDefaults><w:style w:type="paragraph" w:default="1" w:styleId="Normal"><w:name w:val="Normal"/></w:style><w:style w:type="paragraph" w:styleId="Title"><w:name w:val="Title"/><w:basedOn w:val="Normal"/><w:rPr><w:b/><w:color w:val="48286B"/><w:sz w:val="42"/></w:rPr></w:style><w:style w:type="paragraph" w:styleId="Heading1"><w:name w:val="Heading 1"/><w:basedOn w:val="Normal"/><w:pPr><w:keepNext/><w:outlineLvl w:val="0"/></w:pPr><w:rPr><w:b/><w:color w:val="48286B"/><w:sz w:val="29"/></w:rPr></w:style><w:style w:type="paragraph" w:styleId="Heading2"><w:name w:val="Heading 2"/><w:basedOn w:val="Normal"/><w:pPr><w:keepNext/><w:outlineLvl w:val="1"/></w:pPr><w:rPr><w:b/><w:sz w:val="25"/></w:rPr></w:style></w:styles>
                """);
            Put("word/header.xml", new XElement(W + "hdr", P("NORTHWIND STUDIO   /   DOCUMENT WORKFLOWS")).ToString());
            Put("word/footer.xml", new XElement(W + "ftr", new XElement(W + "p", new XElement(W + "r", new XElement(W + "t", "Northwind Studio · Sample document   |   Page ")), new XElement(W + "fldSimple", new XAttribute(W + "instr", "PAGE"), new XElement(W + "r", new XElement(W + "t", "1"))))).ToString());
            Put("docProps/core.xml", new XElement(XName.Get("coreProperties", "http://schemas.openxmlformats.org/package/2006/metadata/core-properties"), new XElement(XName.Get("title", "http://purl.org/dc/elements/1.1/"), title), new XElement(XName.Get("creator", "http://purl.org/dc/elements/1.1/"), "Text Control")).ToString());
            var content = body.ToList();
            if (image)
            {
                content.Insert(2, ImageParagraph());
                using var bitmap = new Bitmap(900, 170);
                using (var g = Graphics.FromImage(bitmap))
                {
                    g.Clear(Color.White);
                    using var brush = new SolidBrush(Color.FromArgb(109, 65, 161));
                    using var teal = new SolidBrush(Color.FromArgb(15, 145, 128));
                    g.FillRectangle(brush, 0, 30, 250, 110);
                    g.FillRectangle(teal, 325, 30, 250, 110);
                    g.FillRectangle(brush, 650, 30, 250, 110);
                    using var font = new Font("Arial", 23, FontStyle.Bold);
                    g.DrawString("Prepare", font, Brushes.White, 60, 65);
                    g.DrawString("Review", font, Brushes.White, 385, 65);
                    g.DrawString("Publish", font, Brushes.White, 705, 65);
                    g.DrawLine(Pens.Gray, 250, 85, 325, 85);
                    g.DrawLine(Pens.Gray, 575, 85, 650, 85);
                }

                using var imageStream = zip.CreateEntry("word/media/workflow.png").Open();
                bitmap.Save(imageStream, ImageFormat.Png);
            }

            content.Add(new XElement(W + "sectPr", new XElement(W + "headerReference", new XAttribute(W + "type", "default"), new XAttribute(R + "id", "header")), new XElement(W + "footerReference", new XAttribute(W + "type", "default"), new XAttribute(R + "id", "footer")), new XElement(W + "pgSz", new XAttribute(W + "w", 11906), new XAttribute(W + "h", 16838)), new XElement(W + "pgMar", new XAttribute(W + "top", 1100), new XAttribute(W + "bottom", 1100), new XAttribute(W + "left", 1250), new XAttribute(W + "right", 1250), new XAttribute(W + "header", 600), new XAttribute(W + "footer", 600))));
            Put("word/document.xml", new XElement(W + "document", new XAttribute(XNamespace.Xmlns + "w", W), new XAttribute(XNamespace.Xmlns + "r", R), new XElement(W + "body", content)).ToString());
        }

        return stream.ToArray();
    }

    private static XElement ImageParagraph() => XElement.Parse("""
        <w:p xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main"><w:r><w:drawing><wp:inline xmlns:wp="http://schemas.openxmlformats.org/drawingml/2006/wordprocessingDrawing"><wp:extent cx="5100000" cy="963333"/><wp:docPr id="1" name="Publishing workflow" descr="Three stages: prepare the source, review the content, then publish the document."/><a:graphic xmlns:a="http://schemas.openxmlformats.org/drawingml/2006/main"><a:graphicData uri="http://schemas.openxmlformats.org/drawingml/2006/picture"><pic:pic xmlns:pic="http://schemas.openxmlformats.org/drawingml/2006/picture"><pic:nvPicPr><pic:cNvPr id="0" name="Publishing workflow" descr="Prepare, review and publish."/><pic:cNvPicPr/></pic:nvPicPr><pic:blipFill><a:blip xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships" r:embed="image"/><a:stretch><a:fillRect/></a:stretch></pic:blipFill><pic:spPr><a:xfrm><a:off x="0" y="0"/><a:ext cx="5100000" cy="963333"/></a:xfrm><a:prstGeom prst="rect"><a:avLst/></a:prstGeom></pic:spPr></pic:pic></a:graphicData></a:graphic></wp:inline></w:drawing></w:r></w:p>
        """);
}
