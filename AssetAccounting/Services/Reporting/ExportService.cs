using AssetAccounting.DTO;
using AssetAccounting.Models;
using ClosedXML.Excel;
using System.Globalization;
using System.IO;
using System.Text;

namespace AssetAccounting.Services.Reporting
{
    public static class ExportService
    {
        private static readonly UTF8Encoding Utf8Bom = new(encoderShouldEmitUTF8Identifier: true);
        private const string NumberFormat = "#,##0.00";
        private const string DateFormat = "yyyy-mm-dd";
        private const string DateTimeFormat = "yyyy-mm-dd hh:mm:ss";

        public static void ExportAssetsToCsv(IEnumerable<AssetReportItem> data, string filePath)
        {
            ArgumentNullException.ThrowIfNull(data);
            ValidateFilePath(filePath);

            var lines = new List<string> { "Інв№;Назва;Первісна;Залишкова;Місце" };

            lines.AddRange(data.Select(d => string.Join(";",
                EscapeCsv(d.InventoryNumber),
                EscapeCsv(d.Name),
                d.InitialCost.ToString("0.00", CultureInfo.InvariantCulture),
                d.ResidualValue.ToString("0.00", CultureInfo.InvariantCulture),
                EscapeCsv(d.Location))));

            File.WriteAllLines(filePath, lines, Utf8Bom);
        }

        public static void ExportAssetsToExcel(IEnumerable<AssetReportItem> data, string filePath)
        {
            ArgumentNullException.ThrowIfNull(data);
            ValidateFilePath(filePath);

            var items = data.ToList();

            using var workbook = new XLWorkbook();
            var worksheet = workbook.Worksheets.Add("Основні засоби");

            worksheet.Cell(1, 1).Value = "Інв№";
            worksheet.Cell(1, 2).Value = "Назва";
            worksheet.Cell(1, 3).Value = "Первісна";
            worksheet.Cell(1, 4).Value = "Залишкова";
            worksheet.Cell(1, 5).Value = "Місце";

            StyleHeader(worksheet.Range(1, 1, 1, 5));

            int row = 2;
            foreach (var item in items)
            {
                worksheet.Cell(row, 1).Value = item.InventoryNumber;
                worksheet.Cell(row, 2).Value = item.Name;
                worksheet.Cell(row, 3).Value = item.InitialCost;
                worksheet.Cell(row, 4).Value = item.ResidualValue;
                worksheet.Cell(row, 5).Value = item.Location;

                worksheet.Cell(row, 3).Style.NumberFormat.Format = NumberFormat;
                worksheet.Cell(row, 4).Style.NumberFormat.Format = NumberFormat;
                row++;
            }

            if (items.Count > 0)
            {
                int lastDataRow = row - 1;
                worksheet.Cell(row, 2).Value = "Разом:";
                worksheet.Cell(row, 2).Style.Font.Bold = true;
                worksheet.Cell(row, 2).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;

                worksheet.Cell(row, 3).FormulaA1 = $"=SUM(C2:C{lastDataRow})";
                worksheet.Cell(row, 4).FormulaA1 = $"=SUM(D2:D{lastDataRow})";
                worksheet.Range(row, 3, row, 4).Style.Font.Bold = true;
                worksheet.Range(row, 3, row, 4).Style.NumberFormat.Format = NumberFormat;
            }

            worksheet.Columns().AdjustToContents();
            workbook.SaveAs(filePath);
        }

        public static void ExportDepreciationToCsv(IEnumerable<DepreciationRecord> records, string filePath)
        {
            ArgumentNullException.ThrowIfNull(records);
            ValidateFilePath(filePath);

            var lines = new List<string> { "Період;Сума амортизації;Залишкова вартість" };

            lines.AddRange(records.Select(r => string.Join(";",
                EscapeCsv(r.Period.ToString("yyyy-MM-dd")),
                r.DepreciationAmount.ToString("0.00", CultureInfo.InvariantCulture),
                r.RemainingValue.ToString("0.00", CultureInfo.InvariantCulture))));

            File.WriteAllLines(filePath, lines, Utf8Bom);
        }

        public static void ExportDepreciationToExcel(IEnumerable<DepreciationRecord> records, string filePath)
        {
            ArgumentNullException.ThrowIfNull(records);
            ValidateFilePath(filePath);

            var items = records.ToList();

            using var workbook = new XLWorkbook();
            var worksheet = workbook.Worksheets.Add("Амортизація");

            worksheet.Cell(1, 1).Value = "Період";
            worksheet.Cell(1, 2).Value = "Сума амортизації";
            worksheet.Cell(1, 3).Value = "Залишкова вартість";

            StyleHeader(worksheet.Range(1, 1, 1, 3));

            int row = 2;
            foreach (var item in items)
            {
                worksheet.Cell(row, 1).Value = item.Period;
                worksheet.Cell(row, 1).Style.DateFormat.Format = DateFormat;

                worksheet.Cell(row, 2).Value = item.DepreciationAmount;
                worksheet.Cell(row, 3).Value = item.RemainingValue;

                worksheet.Cell(row, 2).Style.NumberFormat.Format = NumberFormat;
                worksheet.Cell(row, 3).Style.NumberFormat.Format = NumberFormat;
                row++;
            }

            if (items.Count > 0)
            {
                int lastDataRow = row - 1;
                worksheet.Cell(row, 1).Value = "Разом нараховано:";
                worksheet.Cell(row, 1).Style.Font.Bold = true;
                worksheet.Cell(row, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;

                worksheet.Cell(row, 2).FormulaA1 = $"=SUM(B2:B{lastDataRow})";
                worksheet.Cell(row, 2).Style.Font.Bold = true;
                worksheet.Cell(row, 2).Style.NumberFormat.Format = NumberFormat;
            }

            worksheet.Columns().AdjustToContents();
            workbook.SaveAs(filePath);
        }

        public static void ExportLogsToCsv(IEnumerable<LogEntry> logs, string filePath)
        {
            ArgumentNullException.ThrowIfNull(logs);
            ValidateFilePath(filePath);

            var lines = new List<string> { "Час;Користувач;Дія" };

            lines.AddRange(logs.Select(l => string.Join(";",
                EscapeCsv(l.Timestamp.ToString("yyyy-MM-dd HH:mm:ss")),
                EscapeCsv(l.Username),
                EscapeCsv(l.Action))));

            File.WriteAllLines(filePath, lines, Utf8Bom);
        }

        public static void ExportLogsToExcel(IEnumerable<LogEntry> logs, string filePath)
        {
            ArgumentNullException.ThrowIfNull(logs);
            ValidateFilePath(filePath);

            var items = logs.ToList();

            using var workbook = new XLWorkbook();
            var worksheet = workbook.Worksheets.Add("Журнал змін");

            worksheet.Cell(1, 1).Value = "Час";
            worksheet.Cell(1, 2).Value = "Користувач";
            worksheet.Cell(1, 3).Value = "Дія";

            StyleHeader(worksheet.Range(1, 1, 1, 3));

            int row = 2;
            foreach (var item in items)
            {
                worksheet.Cell(row, 1).Value = item.Timestamp;
                worksheet.Cell(row, 1).Style.DateFormat.Format = DateTimeFormat;

                worksheet.Cell(row, 2).Value = item.Username;
                worksheet.Cell(row, 3).Value = item.Action;
                row++;
            }

            worksheet.Columns().AdjustToContents();
            workbook.SaveAs(filePath);
        }

        private static void StyleHeader(IXLRange range)
        {
            range.Style.Font.Bold = true;
            range.Style.Fill.BackgroundColor = XLColor.LightGray;
            range.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        }

        private static string EscapeCsv(string? value)
        {
            if (string.IsNullOrEmpty(value))
                return string.Empty;

            // Захист від CSV Injection (якщо рядок починається з =, +, -, @)
            if (value.StartsWith('=') || value.StartsWith('+') || value.StartsWith('-') || value.StartsWith('@'))
            {
                value = "'" + value;
            }

            if (value.Contains(';') || value.Contains('"') || value.Contains('\n') || value.Contains('\r'))
                return $"\"{value.Replace("\"", "\"\"")}\"";

            return value;
        }

        private static void ValidateFilePath(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath))
                throw new ArgumentException("Вкажіть шлях до файлу для збереження.", nameof(filePath));
        }
    }
}