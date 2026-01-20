using System;
using System.IO;
using System.Windows.Forms;
using VAGSuite.Helpers;

namespace VAGSuite.Services
{
    public class ExportService
    {
        private AppSettings _appSettings;

        public ExportService(AppSettings appSettings)
        {
            _appSettings = appSettings;
        }

        /// <summary>
        /// Starts Excel export for selected symbol
        /// </summary>
        public void StartExcelExport(string currentFile, SymbolCollection symbols, string mapName, int address, int length, byte[] mapdata, int columns, int rows, int[] xaxis, int[] yaxis, SymbolHelper sh)
        {
            try
            {
                ExcelInterface excelInterface = new ExcelInterface();
                if (xaxis != null && yaxis != null)
                {
                    string cleanMapName = mapName.Replace(",", "").Replace("[", "").Replace("]", "");
                    excelInterface.ExportToExcel(cleanMapName, address, length, mapdata, columns, rows, true, xaxis, yaxis, _appSettings.ShowTablesUpsideDown, sh.X_axis_descr, sh.Y_axis_descr, sh.Z_axis_descr);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Failed to export to Excel: {ex.Message}",
                    "Export Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        /// <summary>
        /// Starts CSV export for selected symbol
        /// </summary>
        public void StartCSVExport(string currentFile, SymbolCollection symbols, string mapName, int address, int length, byte[] mapdata, int columns, int rows, int[] xaxis, int[] yaxis, SymbolHelper sh)
        {
            try
            {
                ExcelInterface excelInterface = new ExcelInterface();
                if (xaxis != null && yaxis != null)
                {
                    string cleanMapName = mapName.Replace(",", "").Replace("[", "").Replace("]", "");
                    excelInterface.ExportToCSV(cleanMapName, address, length, mapdata, columns, rows, true, xaxis, yaxis, _appSettings.ShowTablesUpsideDown, sh.X_axis_descr, sh.Y_axis_descr, sh.Z_axis_descr);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Failed to export to CSV: {ex.Message}",
                    "Export Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        /// <summary>
        /// Starts XML export for selected symbol
        /// </summary>
        public void StartXMLExport(string currentFile, SymbolCollection symbols, string mapName, int address, int length, byte[] mapdata, int columns, int rows, int[] xaxis, int[] yaxis, SymbolHelper sh)
        {
            try
            {
                ExcelInterface excelInterface = new ExcelInterface();
                if (xaxis != null && yaxis != null)
                {
                    string cleanMapName = mapName.Replace(",", "").Replace("[", "").Replace("]", "");
                    excelInterface.ExportToXML(cleanMapName, address, length, mapdata, columns, rows, true, xaxis, yaxis, _appSettings.ShowTablesUpsideDown, sh.X_axis_descr, sh.Y_axis_descr, sh.Z_axis_descr);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Failed to export to XML: {ex.Message}",
                    "Export Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        /// <summary>
        /// Imports file in Excel format
        /// </summary>
        public byte[] ImportFileInExcelFormat(string currentFile, SymbolCollection symbols, out string importedSymbolName)
        {
            importedSymbolName = string.Empty;
            OpenFileDialog openFileDialog2 = new OpenFileDialog();
            openFileDialog2.Multiselect = false;
            openFileDialog2.Filter = "Excel files|*.xlsx;*.xls|All files|*.*";

            if (openFileDialog2.ShowDialog() == DialogResult.OK)
            {
                try
                {
                    string mapname = string.Empty;
                    string realmapname = string.Empty;
                    int tildeindex = openFileDialog2.FileName.LastIndexOf("~");
                    bool symbolfound = false;

                    if (tildeindex > 0)
                    {
                        tildeindex++;
                        mapname = openFileDialog2.FileName.Substring(tildeindex, openFileDialog2.FileName.Length - tildeindex);
                        mapname = mapname.Replace(".xlsx", "").Replace(".xls", "").Replace(".XLSX", "").Replace(".XLS", "");

                        // Look if it is a valid symbolname
                        foreach (SymbolHelper sh in symbols)
                        {
                            if (sh.Varname.Replace(",", "").Replace("[", "").Replace("]", "") == mapname ||
                                sh.Userdescription.Replace(",", "") == mapname)
                            {
                                symbolfound = true;
                                realmapname = sh.Varname;
                                break;
                            }
                        }

                        if (!symbolfound)
                        {
                            // Ask user for symbol designation
                            frmSymbolSelect frmselect = new frmSymbolSelect(symbols);
                            if (frmselect.ShowDialog() == DialogResult.OK)
                            {
                                mapname = frmselect.SelectedSymbol;
                                realmapname = frmselect.SelectedSymbol;
                            }
                        }
                    }
                    else
                    {
                        // No tilde in filename, ask user to select symbol
                        frmSymbolSelect frmselect = new frmSymbolSelect(symbols);
                        if (frmselect.ShowDialog() == DialogResult.OK)
                        {
                            realmapname = frmselect.SelectedSymbol;
                        }
                    }

                    if (!string.IsNullOrEmpty(realmapname))
                    {
                        importedSymbolName = realmapname;
                        return ImportExcelSymbol(realmapname, openFileDialog2.FileName, currentFile, symbols);
                    }
                }
                catch (Exception E)
                {
                    MessageBox.Show(
                        "Failed to import map from excel: " + E.Message,
                        "Import Error",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                }
            }

            return null;
        }

        /// <summary>
        /// Imports a symbol from Excel file
        /// </summary>
        public byte[] ImportExcelSymbol(string symbolname, string filename, string currentFile, SymbolCollection symbols)
        {
            ExcelInterface excelInterface = new ExcelInterface();
            bool issixteenbit = true;

            System.Data.DataTable dt = excelInterface.GetDataFromExcel(filename);
            if (dt == null || dt.Rows.Count == 0)
            {
                throw new Exception("No data found in Excel file");
            }

            int symbollength = SymbolQueryHelper.GetSymbolLength(symbols, symbolname);
            int datalength = symbollength;
            if (issixteenbit) datalength /= 2;
            int[] buffer = new int[datalength];
            int bcount = 0;

            // Read data from Excel table (skip first column - Y axis labels)
            for (int rtel = dt.Rows.Count; rtel >= 1; rtel--)
            {
                try
                {
                    int idx = 0;
                    foreach (object o in dt.Rows[rtel - 1].ItemArray)
                    {
                        if (idx > 0) // Skip first column (Y-axis values)
                        {
                            if (o != null && o != DBNull.Value && bcount < buffer.Length)
                            {
                                // Handle both integer and double values
                                double value = Convert.ToDouble(o);
                                buffer.SetValue((int)Math.Round(value), bcount++);
                            }
                        }
                        idx++;
                    }
                }
                catch (Exception E)
                {
                    Console.WriteLine("ImportExcelSymbol row error: " + E.Message);
                }
            }

            if (bcount < datalength)
            {
                throw new Exception($"Not enough data in Excel file. Expected {datalength} values, got {bcount}");
            }

            byte[] data = new byte[symbollength];
            int cellcount = 0;

            if (issixteenbit)
            {
                for (int dcnt = 0; dcnt < buffer.Length; dcnt++)
                {
                    int cellvalue = Convert.ToInt32(buffer.GetValue(dcnt));

                    // Handle negative values
                    bool isNegative = cellvalue < 0;
                    if (isNegative) cellvalue = Math.Abs(cellvalue);

                    string svalue = cellvalue.ToString("X4");

                    if (svalue.Length < 4) svalue = svalue.PadLeft(4, '0');

                    string bstr1 = svalue.Substring(0, 2);
                    string bstr2 = svalue.Substring(2, 2);

                    if (isNegative)
                    {
                        data.SetValue((byte)0xFF, cellcount++);
                        data.SetValue((byte)(0x100 - Convert.ToByte(bstr2, 16)), cellcount++);
                    }
                    else
                    {
                        data.SetValue(Convert.ToByte(bstr1, 16), cellcount++);
                        data.SetValue(Convert.ToByte(bstr2, 16), cellcount++);
                    }
                }
            }
            else
            {
                for (int dcnt = 0; dcnt < buffer.Length; dcnt++)
                {
                    int cellvalue = Convert.ToInt32(buffer.GetValue(dcnt));
                    data.SetValue(Convert.ToByte(cellvalue), cellcount++);
                }
            }

            // Save to binary file
            Tools.Instance.savedatatobinary(
                (int)SymbolQueryHelper.GetSymbolAddress(symbols, symbolname),
                symbollength,
                data,
                currentFile,
                true,
                Tools.Instance.m_currentFileType);

            Tools.Instance.UpdateChecksum(currentFile, false);

            // Return the imported data so caller can update the UI
            return data;
        }

        /// <summary>
        /// Exports to XDF format
        /// </summary>
        public void StartXDFExport(string currentFile, SymbolCollection symbols, long currentFileLength)
        {
            SaveFileDialog saveFileDialog2 = new SaveFileDialog();
            saveFileDialog2.Filter = "XDF files|*.xdf";

            if (saveFileDialog2.ShowDialog() == DialogResult.OK)
            {
                XDFWriter xdf = new XDFWriter();
                string filename = saveFileDialog2.FileName;

                xdf.CreateXDF(filename, currentFile, (int)currentFileLength, (int)currentFileLength);
                foreach (SymbolHelper sh in symbols)
                {
                    if (sh.Flash_start_address != 0)
                    {
                        int fileoffset = (int)sh.Flash_start_address;
                        while (fileoffset > (int)currentFileLength) fileoffset -= (int)currentFileLength;

                        int xaxisaddress = sh.X_axis_address;
                        int yaxisaddress = sh.Y_axis_address;
                        bool isxaxissixteenbit = true;
                        bool isyaxissixteenbit = true;
                        int columns = sh.X_axis_length;
                        int rows = sh.Y_axis_length;

                        xdf.AddTable(sh.Varname, sh.Description, XDFCategories.Fuel, sh.X_axis_descr, sh.Y_axis_descr, sh.Z_axis_descr, columns, rows, (int)fileoffset, true, xaxisaddress, yaxisaddress, isxaxissixteenbit, isyaxissixteenbit, 1.0F, 1.0F, 1.0F);
                    }
                }
                xdf.CloseFile();
            }
        }
    }
}