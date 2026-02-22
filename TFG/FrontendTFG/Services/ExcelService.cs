using ClosedXML.Excel;
using Microsoft.JSInterop;
using System.Text.RegularExpressions; 


namespace FrontendTFG.Services
{
    public class ExcelService
    {
        private readonly IJSRuntime _jsRuntime;

        private readonly HttpClient _httpClient; //Never used, obsolete

        /// <summary>
        /// ExcelService constructor
        /// </summary>
        /// <param name="jsRuntime"></param>
        /// <param name="httpClient"></param>
        public ExcelService(IJSRuntime jsRuntime, HttpClient httpClient)
        {
            _jsRuntime = jsRuntime;
            _httpClient = httpClient; //Never used, obsolete
        }

        private string FormatHeader(string propertyName)
        {
            // Converts PascalCase to "Pascal Case" and replaces underscores
            return Regex.Replace(propertyName, "(\\B[A-Z])", " $1").Replace("_", " ");
        }

        /// <summary>
        /// Exports report data as an excel file
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="data"></param>
        /// <param name="fileName"></param>
        /// <returns></returns>
        /// <exception cref="InvalidOperationException"></exception>
        public async Task Export<T>(IEnumerable<T> data, string fileName)
        {
            if (data == null || !data.Any())
            {
                Console.WriteLine("No data provided to export.");
                return;
            }

            try
            {
                using (var workbook = new XLWorkbook())
                {
                    var worksheet = workbook.Worksheets.Add("Sheet1");
                    var properties = typeof(T).GetProperties();

                    // Write header row with formatted names
                    for (int i = 0; i < properties.Length; i++)
                    {
                        worksheet.Cell(1, i + 1).Value = FormatHeader(properties[i].Name);
                    }

                    // Write data rows
                    var rowData = data.ToList();
                    for (int rowIndex = 0; rowIndex < rowData.Count; rowIndex++)
                    {
                        for (int colIndex = 0; colIndex < properties.Length; colIndex++)
                        {
                            var propertyValue = properties[colIndex].GetValue(rowData[rowIndex]);
                            worksheet.Cell(rowIndex + 2, colIndex + 1).Value = XLCellValue.FromObject(propertyValue);
                        }
                    }

                    // Auto-adjust column widths and create table for better readability
                    worksheet.Columns().AdjustToContents();
                    worksheet.RangeUsed().CreateTable();  //Try commenting this if Excel download stops working

                    using (var stream = new MemoryStream())
                    {
                        workbook.SaveAs(stream);
                        var content = stream.ToArray();
                        string contentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

                        await _jsRuntime.InvokeVoidAsync("saveAsFile", fileName, contentType, content);
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error exporting to Excel: {ex.ToString()}");
                throw new InvalidOperationException("An error occurred while generating the Excel file.", ex);
            }
        }
    }
}