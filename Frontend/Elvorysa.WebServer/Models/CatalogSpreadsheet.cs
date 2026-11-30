using System.IO.Compression;
using System.Text;
using System.Xml;
using System.Xml.Linq;

namespace Elvorysa.WebServer.Models;
public static class CatalogSpreadsheet
{
    public static string ReadFirstWorksheet(Stream input)
    {
        using var zip = new ZipArchive(input, ZipArchiveMode.Read, true);
        XDocument Read(ZipArchiveEntry entry)
        {
            if (entry.Length > 8 * 1024 * 1024)
                throw new InvalidOperationException("Spreadsheet XML exceeds the size limit.");
            using var stream = entry.Open();
            using var reader = XmlReader.Create(stream, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 8 * 1024 * 1024 });
            return XDocument.Load(reader);
        }

        var workbook = Read(zip.GetEntry("xl/workbook.xml") ?? throw new InvalidOperationException("Invalid XLSX workbook."));
        var sheet = workbook.Descendants().FirstOrDefault(x => x.Name.LocalName == "sheet") ?? throw new InvalidOperationException("Workbook has no sheets.");
        var relId = sheet.Attributes().FirstOrDefault(a => a.Name.LocalName == "id")?.Value;
        var relationships = Read(zip.GetEntry("xl/_rels/workbook.xml.rels") ?? throw new InvalidOperationException("Missing workbook relationships."));
        var target = relationships.Descendants().FirstOrDefault(x => x.Name.LocalName == "Relationship" && (string? )x.Attribute("Id") == relId && (string? )x.Attribute("TargetMode") != "External")?.Attribute("Target")?.Value ?? throw new InvalidOperationException("Missing worksheet.");
        var path = target.StartsWith('/') ? target.TrimStart('/') : "xl/" + target;
        if (!path.StartsWith("xl/worksheets/", StringComparison.Ordinal) || path.Contains(".."))
            throw new InvalidOperationException("Unsupported worksheet path.");
        var sharedEntry = zip.GetEntry("xl/sharedStrings.xml");
        var shared = sharedEntry is null ? Array.Empty<string>() : Read(sharedEntry).Descendants().Where(x => x.Name.LocalName == "si").Select(x => string.Concat(x.Descendants().Where(t => t.Name.LocalName == "t").Select(t => t.Value))).ToArray();
        var doc = Read(zip.GetEntry(path) ?? throw new InvalidOperationException("Worksheet not found."));
        var rows = doc.Descendants().Where(x => x.Name.LocalName == "row").ToList();
        if (rows.Count > 501)
            throw new InvalidOperationException("Maximum 500 data rows.");
        var csv = new StringBuilder();
        var width = 0;
        foreach (var row in rows)
        {
            var cells = new SortedDictionary<int, string>();
            var next = 0;
            foreach (var cell in row.Elements().Where(x => x.Name.LocalName == "c"))
            {
                var reference = (string? )cell.Attribute("r");
                var col = next;
                if (!string.IsNullOrEmpty(reference))
                {
                    col = 0;
                    foreach (var ch in reference.TakeWhile(char.IsAsciiLetter))
                    {
                        col = checked(col * 26 + char.ToUpperInvariant(ch) - 'A' + 1);
                        if (col > 9)
                            break;
                    }

                    col--;
                }

                if (col < 0 || col > 8)
                    throw new InvalidOperationException("Unexpected spreadsheet column.");
                next = col + 1;
                if (cell.Elements().Any(x => x.Name.LocalName == "f"))
                    throw new InvalidOperationException("Replace formulas with values before import.");
                var type = (string? )cell.Attribute("t");
                var value = cell.Elements().FirstOrDefault(x => x.Name.LocalName == "v")?.Value ?? "";
                if (type == "s")
                {
                    if (!int.TryParse(value, out var index) || index < 0 || index >= shared.Length)
                        throw new InvalidOperationException("Invalid shared string.");
                    value = shared[index];
                }
                else if (type == "inlineStr")
                    value = string.Concat(cell.Descendants().Where(x => x.Name.LocalName == "t").Select(x => x.Value));
                else if (type == "e")
                    throw new InvalidOperationException("Worksheet contains an error cell.");
                if (value != "")
                    cells[col] = value;
            }

            if (cells.Count == 0)
                continue;
            if (width == 0)
            {
                width = cells.Keys.Max() + 1;
                if (width is not (7 or 9))
                    throw new InvalidOperationException("Use the supplied template columns.");
            }

            if (cells.Keys.Any(x => x >= width))
                throw new InvalidOperationException("Unexpected spreadsheet column.");
            csv.AppendLine(string.Join(",", Enumerable.Range(0, width).Select(i => Quote(cells.GetValueOrDefault(i, "")))));
        }

        return csv.ToString();
    }

    private static string Quote(string value) => "\"" + value.Replace("\"", "\"\"") + "\"";
}
