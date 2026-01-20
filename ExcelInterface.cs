using System;
using System.Collections.Generic;
using System.Data.OleDb;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using OfficeOpenXml;
using OfficeOpenXml.Drawing.Chart;
using OfficeOpenXml.Style;
using CsvHelper;
using System.Net.NetworkInformation;

namespace VAGSuite
{
    public class ExcelInterface
    {
        public ExcelInterface()
        {
            // EPPlus (5+)
            // ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
        }

        /// <summary>
        /// Exports data to Excel (.xlsx) format
        /// </summary>
        public void ExportToExcel(string mapname, int address, int length, byte[] mapdata, int cols, int rows,
            bool isSixteenbit, int[] xaxisvalues, int[] yaxisvalues, bool isupsidedown,
            string xaxisdescr, string yaxisdescr, string zaxisdescr)
        {
            try
            {
                if (isupsidedown)
                {
                    mapdata = TurnMapUpsideDown(mapdata, cols, rows, isSixteenbit);
                }

                string filePath = Tools.Instance.m_currentfile + "~" + mapname + ".xlsx";

                using (var package = new ExcelPackage())
                {
                    var worksheet = package.Workbook.Worksheets.Add("symboldata");

                    // Header
                    worksheet.Cells[1, 1].Value = "Data for " + mapname;
                    worksheet.Cells[1, 1].Style.Font.Bold = true;
                    worksheet.Cells[1, 1].Style.Font.Size = 14;

                    // X-axis values (columns)
                    for (int i = 0; i < cols; i++)
                    {
                        double xValue = xaxisvalues.Length > i ? xaxisvalues[i] : i;
                        worksheet.Cells[2, 2 + i].Value = xValue;
                        worksheet.Cells[2, 2 + i].Style.Font.Bold = true;
                    }

                    // Y-axis values (rows)
                    for (int i = 0; i < rows; i++)
                    {
                        double yValue = i;
                        if (yaxisvalues.Length > i)
                        {
                            yValue = isupsidedown
                                ? yaxisvalues[rows - 1 - i]
                                : yaxisvalues[i];
                        }
                        worksheet.Cells[3 + i, 1].Value = yValue;
                        worksheet.Cells[3 + i, 1].Style.Font.Bold = true;
                    }

                    // Map data
                    var dataArray = ConvertMapDataToArray(rows, cols, mapdata, isSixteenbit);
                    for (int i = 0; i < rows; i++)
                    {
                        for (int j = 0; j < cols; j++)
                        {
                            worksheet.Cells[3 + i, 2 + j].Value = dataArray[i, j];
                        }
                    }

                    // Auto-fit columns
                    worksheet.Cells[worksheet.Dimension.Address].AutoFitColumns();

                    // Add chart if we have 2D data
                    if (rows > 1 && cols > 1)
                    {
                        AddSurfaceChart(worksheet, mapname, rows, cols, xaxisdescr, yaxisdescr, zaxisdescr);
                    }

                    // Save file
                    FileInfo file = new FileInfo(filePath);
                    package.SaveAs(file);
                }

                Console.WriteLine($"Excel exported successfully to: {filePath}");
            }
            catch (Exception ex)
            {
                Console.WriteLine("Failed to export to Excel: " + ex.Message);
                throw new Exception($"Failed to export to Excel: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// Exports data to CSV format
        /// </summary>
        public void ExportToCSV(string mapname, int address, int length, byte[] mapdata, int cols, int rows,
            bool isSixteenbit, int[] xaxisvalues, int[] yaxisvalues, bool isupsidedown,
            string xaxisdescr, string yaxisdescr, string zaxisdescr)
        {
            try
            {
                if (isupsidedown)
                {
                    mapdata = TurnMapUpsideDown(mapdata, cols, rows, isSixteenbit);
                }

                string filePath = Tools.Instance.m_currentfile + "~" + mapname + ".csv";
                var dataArray = ConvertMapDataToArray(rows, cols, mapdata, isSixteenbit);

                using (var writer = new StreamWriter(filePath))
                {
                    // Header row with X-axis values
                    writer.Write(",");
                    var xValues = Enumerable.Range(0, cols)
                        .Select(i => xaxisvalues.Length > i ? xaxisvalues[i].ToString() : i.ToString());
                    writer.WriteLine(string.Join(",", xValues));

                    // Data rows with Y-axis values
                    for (int i = 0; i < rows; i++)
                    {
                        double yValue = i;
                        if (yaxisvalues.Length > i)
                        {
                            yValue = isupsidedown
                                ? yaxisvalues[rows - 1 - i]
                                : yaxisvalues[i];
                        }

                        writer.Write($"{yValue},");

                        var rowValues = new double[cols];
                        for (int j = 0; j < cols; j++)
                        {
                            rowValues[j] = dataArray[i, j];
                        }
                        writer.WriteLine(string.Join(",", rowValues));
                    }
                }

                Console.WriteLine($"CSV exported successfully to: {filePath}");
            }
            catch (Exception ex)
            {
                Console.WriteLine("Failed to export to CSV: " + ex.Message);
                throw new Exception($"Failed to export to CSV: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// Exports data to XML format (Excel OpenXML)
        /// </summary>
        public void ExportToXML(string mapname, int address, int length, byte[] mapdata, int cols, int rows,
            bool isSixteenbit, int[] xaxisvalues, int[] yaxisvalues, bool isupsidedown,
            string xaxisdescr, string yaxisdescr, string zaxisdescr)
        {
            try
            {
                if (isupsidedown)
                {
                    mapdata = TurnMapUpsideDown(mapdata, cols, rows, isSixteenbit);
                }

                string filePath = Tools.Instance.m_currentfile + "~" + mapname + ".xml";

                using (var package = new ExcelPackage())
                {
                    var worksheet = package.Workbook.Worksheets.Add("symboldata");

                    // Header
                    worksheet.Cells[1, 1].Value = "Data for " + mapname;
                    worksheet.Cells[1, 1].Style.Font.Bold = true;

                    // X-axis values
                    for (int i = 0; i < cols; i++)
                    {
                        double xValue = xaxisvalues.Length > i ? xaxisvalues[i] : i;
                        worksheet.Cells[2, 2 + i].Value = xValue;
                    }

                    // Y-axis values and data
                    var dataArray = ConvertMapDataToArray(rows, cols, mapdata, isSixteenbit);
                    for (int i = 0; i < rows; i++)
                    {
                        double yValue = i;
                        if (yaxisvalues.Length > i)
                        {
                            yValue = isupsidedown
                                ? yaxisvalues[rows - 1 - i]
                                : yaxisvalues[i];
                        }
                        worksheet.Cells[3 + i, 1].Value = yValue;

                        for (int j = 0; j < cols; j++)
                        {
                            worksheet.Cells[3 + i, 2 + j].Value = dataArray[i, j];
                        }
                    }

                    worksheet.Cells[worksheet.Dimension.Address].AutoFitColumns();

                    // Save as .xlsx (Excel already uses XML format internally)
                    FileInfo file = new FileInfo(filePath);
                    package.SaveAs(file);
                }

                Console.WriteLine($"XML exported successfully to: {filePath}");
            }
            catch (Exception ex)
            {
                Console.WriteLine("Failed to export to XML: " + ex.Message);
                throw new Exception($"Failed to export to XML: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// Imports data from Excel file
        /// </summary>
        public System.Data.DataTable GetDataFromExcel(string filePath)
        {
            try
            {
                var dataTable = new System.Data.DataTable();

                FileInfo fileInfo = new FileInfo(filePath);

                using (var package = new ExcelPackage(fileInfo))
                {
                    if (package.Workbook.Worksheets.Count == 0)
                    {
                        throw new Exception("No worksheets found in Excel file");
                    }

                    // Try to find "symboldata" worksheet, otherwise use first worksheet
                    var worksheet = package.Workbook.Worksheets["symboldata"]
                        ?? package.Workbook.Worksheets[0];

                    if (worksheet.Dimension == null)
                    {
                        throw new Exception("Worksheet is empty");
                    }

                    // Create columns based on first row
                    int colCount = worksheet.Dimension.End.Column;
                    for (int col = 1; col <= colCount; col++)
                    {
                        dataTable.Columns.Add($"Column{col}");
                    }

                    // Read data rows (skip first 2 rows - header and axis labels)
                    int startRow = 3;
                    for (int row = startRow; row <= worksheet.Dimension.End.Row; row++)
                    {
                        var dataRow = dataTable.NewRow();
                        bool hasData = false;

                        for (int col = 1; col <= colCount; col++)
                        {
                            var cellValue = worksheet.Cells[row, col].Value;
                            if (cellValue != null)
                            {
                                dataRow[col - 1] = cellValue;
                                hasData = true;
                            }
                        }

                        if (hasData)
                        {
                            dataTable.Rows.Add(dataRow);
                        }
                    }
                }

                return dataTable;
            }
            catch (Exception ex)
            {
                Console.WriteLine("Failed to read Excel file: " + ex.Message);
                return null;
            }
        }

        /// <summary>
        /// Converts byte array map data to 2D double array
        /// </summary>
        private double[,] ConvertMapDataToArray(int rows, int cols, byte[] mapdata, bool isSixteenbit)
        {
            double[,] dataArray = new double[rows, cols];
            int mapindex = 0;

            for (int i = 0; i < rows; i++)
            {
                for (int j = 0; j < cols; j++)
                {
                    if (isSixteenbit)
                    {
                        byte val1 = mapdata[mapindex++];
                        byte val2 = mapdata[mapindex++];

                        bool isNegative = (val1 == 0xff);
                        if (isNegative)
                        {
                            val1 = 0;
                            val2 = (byte)(0x100 - val2);
                        }

                        double value = (val1 * 256) + val2;
                        dataArray[i, j] = isNegative ? -value : value;
                    }
                    else
                    {
                        dataArray[i, j] = mapdata[mapindex++];
                    }
                }
            }
            return dataArray;
        }

        /// <summary>
        /// Turns map data upside down
        /// </summary>
        private byte[] TurnMapUpsideDown(byte[] mapdata, int numcolumns, int numrows, bool issixteenbit)
        {
            byte[] mapdatanew = new byte[mapdata.Length];
            if (issixteenbit) numcolumns *= 2;
            int internal_rows = mapdata.Length / numcolumns;

            for (int tel = 0; tel < internal_rows; tel++)
            {
                for (int ctel = 0; ctel < numcolumns; ctel++)
                {
                    int orgoffset = ((internal_rows - 1 - tel) * numcolumns) + ctel;
                    mapdatanew[tel * numcolumns + ctel] = mapdata[orgoffset];
                }
            }
            return mapdatanew;
        }

        /// <summary>
        /// Adds 3D surface chart to worksheet
        /// </summary>
        private void AddSurfaceChart(ExcelWorksheet worksheet, string mapname, int rows, int cols,
            string xaxisdescr, string yaxisdescr, string zaxisdescr)
        {
            try
            {
                // Define data range (including axis labels)
                var dataRange = worksheet.Cells[2, 1, 2 + rows, 1 + cols];

                // Add chart - EPPlus supports Surface3D chart
                var chart = worksheet.Drawings.AddChart("Chart_" + mapname, eChartType.Surface);
                chart.SetPosition(400, 100);
                chart.SetSize(400, 300);

                // Set data source
                var series = chart.Series.Add(dataRange, dataRange);

                // Set title
                chart.Title.Text = mapname;
                chart.Title.Font.Bold = true;
                chart.Title.Font.Size = 12;

                // Remove legend
                chart.Legend.Remove();

                // Note: EPPlus has limited support for axis customization on 3D charts
                // If you need more advanced 3D visualization, consider exporting raw data
                // and using specialized charting tools
            }
            catch (Exception ex)
            {
                // Chart creation is not critical, log and continue
                Console.WriteLine("Failed to create chart: " + ex.Message);
            }
        }
    }
}