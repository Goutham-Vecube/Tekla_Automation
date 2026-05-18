using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;

using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;
using Tekla.Structures;
using Tekla.Structures.Model;

namespace Tekla_Auto_Connection
{
    internal class Reports
    {
        // SAVE PROFILE REPORT
        public static void SaveProfileReport(string filePath, IEnumerable<CombinedConnectionData> results)
        {
            if (File.Exists(filePath))
                File.Delete(filePath);

            using (SpreadsheetDocument document =
                SpreadsheetDocument.Create(filePath, SpreadsheetDocumentType.Workbook))
            {
                WorkbookPart workbookPart = document.AddWorkbookPart();
                workbookPart.Workbook = new Workbook();

                Sheets sheets = workbookPart.Workbook.AppendChild(new Sheets());

                WorksheetPart wsPart = workbookPart.AddNewPart<WorksheetPart>();
                SheetData sheetData = new SheetData();
                wsPart.Worksheet = new Worksheet(sheetData);

                sheets.Append(new Sheet()
                {
                    Id = workbookPart.GetIdOfPart(wsPart),
                    SheetId = 1,
                    Name = "ProfileCombinations"
                });

                // Header
                sheetData.Append(CreateRow(
                    "Type", "ProfileA", "ProfileB", "ProfileC",
                    "Quantity", "ConnectionNumber", "AttributeSaveAs"
                ));

                foreach (var item in results)
                {
                    var item_ProfileC = !string.IsNullOrEmpty(item.ProfileC) ? item.ProfileC : string.Empty;
                    sheetData.Append(CreateRow(
                        item.Type,
                        item.ProfileA,
                        item.ProfileB,
                        item_ProfileC,
                        item.Quantity.ToString(),
                        item.ConnectionNumber.ToString(),
                        item.AttributeSaveAs
                    ));
                }

                workbookPart.Workbook.Save();
            }
        }


        // LOAD PROFILE REPORT
        public ObservableCollection<CombinedConnectionData> LoadProfileReportWPF(string filePath)
        {
            var results = new ObservableCollection<CombinedConnectionData>();

            if (!File.Exists(filePath))
                return results;

            using (SpreadsheetDocument document =
                SpreadsheetDocument.Open(filePath, false))
            {
                WorkbookPart workbookPart = document.WorkbookPart;

                Sheet sheet = workbookPart.Workbook.Sheets
                    .Elements<Sheet>()
                    .FirstOrDefault(s => s.Name == "ProfileCombinations");

                if (sheet == null)
                    return results;

                WorksheetPart wsPart =
                    (WorksheetPart)workbookPart.GetPartById(sheet.Id);

                SheetData sheetData =
                    wsPart.Worksheet.GetFirstChild<SheetData>();

                foreach (var row in sheetData.Elements<Row>().Skip(1))
                {
                    var cells = row.Elements<Cell>().ToList();

                    results.Add(new CombinedConnectionData
                    {
                        Type = GetCellValue(cells, 0),
                        ProfileA = GetCellValue(cells, 1),
                        ProfileB = GetCellValue(cells, 2),
                        ProfileC = GetCellValue(cells, 3),
                        Quantity = int.TryParse(GetCellValue(cells, 4), out int q) ? q : 0,
                        ConnectionNumber = int.TryParse(GetCellValue(cells, 5), out int c) ? c : 0,
                        AttributeSaveAs = GetCellValue(cells, 6)
                    });
                }
            }

            return results;
        }

        public static void SaveConnectionReport(string filePath, IEnumerable<CombinedConnectionData> results)
        {
            if (File.Exists(filePath))
                File.Delete(filePath);

            using (SpreadsheetDocument document =
                SpreadsheetDocument.Create(filePath, SpreadsheetDocumentType.Workbook))
            {
                WorkbookPart workbookPart = document.AddWorkbookPart();
                workbookPart.Workbook = new Workbook();

                Sheets sheets = workbookPart.Workbook.AppendChild(new Sheets());

                WorksheetPart wsPart = workbookPart.AddNewPart<WorksheetPart>();
                SheetData sheetData = new SheetData();
                wsPart.Worksheet = new Worksheet(sheetData);

                sheets.Append(new Sheet()
                {
                    Id = workbookPart.GetIdOfPart(wsPart),
                    SheetId = 1,
                    Name = "Connections"
                });

                // ✔ HEADER (UPDATED FOR 3-BEAM SYSTEM)
                sheetData.Append(CreateRow(
                    "PrimaryGuid",
                    "SecondaryLeftGuid",
                    "SecondaryRightGuid",
                    "ProfileA",
                    "ProfileBLeft",
                    "ProfileBRight",
                    "ConnectionNumber",
                    "AttributeSaveAs",
                    "ComponentGuid",
                    "Type",
                    "Side",
                    "FlWE",
                    "Reason"
                ));

                foreach (var item in results)
                {
                    var item_ProfileC = !string.IsNullOrEmpty(item.ProfileC) ? item.ProfileC : string.Empty ;
                    var item_SecondaryGuidT = !string.IsNullOrEmpty(item.SecondaryGuidT) ? item.SecondaryGuidT : string.Empty;

                    sheetData.Append(CreateRow(
                        item.PrimaryGuid,
                        item.SecondaryGuid,
                        item_SecondaryGuidT,
                        item.ProfileA,
                        item.ProfileB,
                        item_ProfileC,
                        item.ConnectionNumber.ToString(),
                        item.AttributeSaveAs,
                        item.ComponentGuid,
                        item.Type,
                        item.connectionsideLeft,
                        item.FlWE,
                        item.Reason
                    ));
                }

                workbookPart.Workbook.Save();
            }
        }

        public static ObservableCollection<CombinedConnectionData> LoadConnectionReport(string filePath)
        {
            var results = new ObservableCollection<CombinedConnectionData>();

            if (!File.Exists(filePath))
                return results;

            using (SpreadsheetDocument document =
                SpreadsheetDocument.Open(filePath, false))
            {
                var workbookPart = document.WorkbookPart;

                var sheet = workbookPart.Workbook.Sheets
                    .Elements<Sheet>()
                    .FirstOrDefault(s => s.Name == "Connections");

                if (sheet == null)
                    return results;

                var wsPart = (WorksheetPart)workbookPart.GetPartById(sheet.Id);
                var sheetData = wsPart.Worksheet.GetFirstChild<SheetData>();

                foreach (var row in sheetData.Elements<Row>().Skip(1))
                {
                    var cells = row.Elements<Cell>().ToList();

                    results.Add(new CombinedConnectionData
                    {
                        PrimaryGuid = GetCellValue(cells, 0),
                        SecondaryGuid = GetCellValue(cells, 1),
                        SecondaryGuidT = GetCellValue(cells, 2),

                        //Identifying the members
                        PrimaryBeam = GetDesignFromGuid(GetCellValue(cells, 0)),
                        SecondaryBeam = GetDesignFromGuid(GetCellValue(cells, 1)),
                        SecondaryBeamT = GetDesignFromGuid(GetCellValue(cells, 2)),

                        ProfileA = GetCellValue(cells, 3),
                        ProfileB = GetCellValue(cells, 4),
                        ProfileC = GetCellValue(cells, 5),

                        ConnectionNumber = ParseInt(GetCellValue(cells, 6)),
                        AttributeSaveAs = GetCellValue(cells, 7),
                        ComponentGuid = GetCellValue(cells, 8),
                        Type = GetCellValue(cells, 9),
                        connectionsideLeft = GetCellValue(cells, 10),
                        FlWE = GetCellValue(cells, 11),
                        Reason = GetCellValue(cells, 12)
                    });
                }
            }

            return results;
        }

        private static Design GetDesignFromGuid(string guidString)
        {
            if (string.IsNullOrWhiteSpace(guidString))
                return null;

            Guid guid;
            if (!Guid.TryParse(guidString, out guid))
                return null;

            try
            {
                var model = new Model();
                var modelObject = model.SelectModelObject(new Identifier(guid));

                var beam = modelObject as Beam;
                if (beam == null)
                    return null;

                return new Design
                {
                    _beam = beam
                };
            }
            catch (Exception ex)
            {
                // Consider logging ex
                return null;
            }
        }

        // HELPERS
        private static Row CreateRow(params string[] values)
        {
            var row = new Row();

            foreach (var val in values)
            {
                row.Append(new Cell
                {
                    DataType = CellValues.String,
                    CellValue = new CellValue(val ?? "")
                });
            }

            return row;
        }

        private static string GetCellValue(List<Cell> cells, int index)
        {
            return index < cells.Count ? cells[index].InnerText : "";
        }

        private static int ParseInt(string value)
        {
            return int.TryParse(value, out int result) ? result : 0;
        }
    }
}