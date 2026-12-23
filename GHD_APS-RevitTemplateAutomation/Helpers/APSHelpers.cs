using Autodesk.Forge.DesignAutomation;
using Autodesk.Revit.ApplicationServices;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Events;
using GHD_RevitTemplateAutomation;
using GHD_RevitTemplateAutomation.RevitShared.Models.Detective;
using libxl;
using Newtonsoft.Json;
using NPOI.HPSF;
using NPOI.SS.Formula.Functions;
using NPOI.SS.UserModel;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;
using BL = GHD_RevitTemplateAutomation.BackGroundLayer;
using Enums = GHD_RevitTemplateAutomation.Helpers.Enums;

namespace GHD_APS_RevitTemplateAutomation.Helpers
{
    public static class APSHelpers
    {
        public static bool CreateExcel(Application rvtApp, Document doc, bool includeFireRating, bool includeComments, Action<string>? log = null, IReadOnlyList<(string FileName, string Url)>? contentFiles = null)
        {
            BL.Logger?.Debug("Step-11: Initialize export process");

            BL.CurrentDoc = doc;
            BackGroundLayer.GetUnitSystem();

            BackGroundLayer.DisciplinesToUse = new List<Enums.GHDDiscipline>();

            BL.Logger?.Debug("Step-12: Create Excel workbook.");
            Book book = new XmlBook(); // use XmlBook() for xlsx
            if (null == book)
            {
                throw new InvalidOperationException("Could not create XmlBook.");
            }

            BL.Logger?.Debug("Step-13: Create Excel sheet and write demo data.");
           
            #region GHD APS Revit Template Automation
            
            BL.Logger?.Debug("Step-14: Initialize BackGroundLayer properties.");

            BL.CurrentDoc = doc;
            BL.CurrentPBIData = new PowerBIData();
            BL.CurrentCheckResults = new CheckResults();
            BL.CheckAnalizer = new CheckAnalizer();
            
            BL.Logger?.Debug("Step-15: Prepare export file name.");
            string safeFileNumber = BL.CurrentPBIData.LocalProjectNumber.Replace("%", "pct");
            string exportingFileName ="GHD_PBI_DataFor_" + safeFileNumber + ".xlsx";

            BL.Logger?.Debug("Exporting file name is: " + exportingFileName);
            BL.CurrentPBIData.FileName = exportingFileName;

            ResolveContentExcelFiles(contentFiles, safeFileNumber);

            //Add values to the excel...
            BL.Logger?.Debug("Step-16: Creating root HierarchyNode");
            HierarchyNode rootNode = new HierarchyNode("Root");

            if (null == rootNode) {
                BL.Logger?.Error("The rootNode is null");
                return false;
            }

            BL.Logger?.Debug("Step-17: Setting up the hierarchy node structure");
            NodeCreator.SetNodeStructure(rootNode);

            BL.Logger?.Debug("Step-18: Resolving the nodes");
            rootNode.Resolve();

            //BL.CurrentPBIData.GetPagePointStore(BL.DisciplinesToUse.First());

            SetProjectInfoToExcel(book, rootNode, BL.CurrentPBIData);

            #endregion
            /*
            if (includeFireRating)
            {
                Sheet sheet = book.addSheet("Door Type FireRating");
                sheet.writeStr(1, 1, "Element ID");
                sheet.writeStr(1, 2, "Unique ID");
                sheet.writeStr(1, 3, "Family Name");
                sheet.writeStr(1, 4, "Family Type");
                sheet.writeStr(1, 5, "Fire Rating");

                List<Element> elems = GetTargetElements(doc, BuiltInCategory.OST_Doors, false);
                Log($"Found {elems.Count} door types.");
                // Loop through all elements and export each to an Excel row

                int row = 2;
                foreach (Element e in elems)
                {
                    sheet.writeNum(row, 1, e.Id.Value);
                    sheet.writeStr(row, 2, e.UniqueId);

                    FamilySymbol symbol = e as FamilySymbol;
                    if (null != symbol)
                    {
                        sheet.writeStr(row, 3, symbol.FamilyName);
                        sheet.writeStr(row, 4, symbol.Name);

                        // FireRating:
                        Parameter fireRatingParam = symbol.get_Parameter(BuiltInParameter.DOOR_FIRE_RATING);
                        if (fireRatingParam != null)
                        {
                            sheet.writeStr(row, 5, fireRatingParam.AsString());
                            Log("write row " + row.ToString() + ":" + e.Id.Value.ToString() + "," + e.UniqueId + "," + symbol.FamilyName + "," + symbol.Name + "," + fireRatingParam.AsString());
                        }
                    }
                    ++row;
                }
            }

            if (includeComments)
            {
                Sheet sheet = book.addSheet("Door Instance Comments");
                sheet.writeStr(1, 1, "Element ID");
                sheet.writeStr(1, 2, "Unique ID");
                sheet.writeStr(1, 3, "Instance Name");
                sheet.writeStr(1, 4, "Comments");

                Log("write comments");

                List<Element> elems = GetTargetElements(doc, BuiltInCategory.OST_Doors, true);
                // Loop through all elements and export each to an Excel row
                int row = 2;
                foreach (Element e in elems)
                {
                    sheet.writeNum(row, 1, e.Id.Value);
                    sheet.writeStr(row, 2, e.UniqueId);
                    sheet.writeStr(row, 3, e.Name);

                    // Comments:
                    Parameter commentsParam = e.get_Parameter(
                      BuiltInParameter.ALL_MODEL_INSTANCE_COMMENTS);
                    if (null != commentsParam)
                    {
                        sheet.writeStr(row, 4, commentsParam.AsString());
                        Log("write row " + row.ToString() + ":" + e.Id.Value.ToString() + "," + e.UniqueId + "," + e.Name + "," + commentsParam.AsString());
                    }
                    ++row;
                }
            }
            */

            BL.Logger?.Debug("Step-21: Saving Excel to: " + exportingFileName);
            book.save(exportingFileName);
            if (!string.Equals(exportingFileName, "result.xls", StringComparison.OrdinalIgnoreCase))
            {
                System.IO.File.Copy(exportingFileName, "result.xls", overwrite: true);
            }
            BL.Logger?.Debug("Step-22: Excel file saved.");
            return true;
        }

        private static void SetProjectInfoToExcel(Book book, HierarchyNode rootNode, PowerBIData data)
        {
            BL.Logger.Debug("Step 19: Writing results to excel file");

            int row = 3;

            string sheetName = "AR";

            Sheet sheet = book.addSheet(sheetName);
            
            #region Project identification
            SetCell(sheet, row, 0, "Check ID");
            SetCell(sheet, row, 1, "Check Name");
            SetCell(sheet, row, 2, "Value");
            SetCell(sheet, row, 3, "Column4");
            SetCell(sheet, row, 4, "Column5");
            SetCell(sheet, row, 5, "Column6");
            SetCell(sheet, row, 6, "Column7");
            SetCell(sheet, row, 7, "Column8");
            SetCell(sheet, row, 8, "Column9");
            SetCell(sheet, row, 9, "Column10");
            SetCell(sheet, row, 10, "Column11");
            SetCell(sheet, row, 11, "Column12");
            SetCell(sheet, row, 12, "Column13");
            row++;

            SetCell(sheet, row, 1, nameof(data.FileName));
            SetCell(sheet, row, 2, data.FileName);
            SetCell(sheet, row, 3, data.FileName.Length.ToString());
            row++;

            SetCell(sheet, row, 1, nameof(data.ACCProjectName));
            SetCell(sheet, row, 2, data.ACCProjectName);
            SetCell(sheet, row, 3, data.ACCProjectName.Length.ToString());
            row++;

            SetCell(sheet, row, 1, nameof(data.LocalProjectName));
            SetCell(sheet, row, 2, data.LocalProjectName);
            row++;

            SetCell(sheet, row, 1, nameof(data.ACCProjectNumber));
            SetCell(sheet, row, 2, data.ACCProjectNumber);
            row++;

            SetCell(sheet, row, 1, nameof(data.LocalProjectNumber));
            SetCell(sheet, row, 2, data.LocalProjectNumber);
            row++;

            var revitYear = BackGroundLayer.RevitVersion;
            SetCell(sheet, row, 1, "Software");
            SetCell(sheet, row, 2, "Revit " + revitYear);
            row++;

            var assembly = Assembly.GetExecutingAssembly();
            var assVersion = assembly.GetName().Version;
            SetCell(sheet, row, 1, "Version");

            var assVersionLastNum = assVersion.ToString().Split('.').LastOrDefault();

            string buildDate = assembly
                .GetCustomAttributes<AssemblyMetadataAttribute>()
                .FirstOrDefault(x => x.Key == "BuildDate")
                ?.Value;

            string concatVPlusDate = "v_" + buildDate + "_r" + assVersionLastNum;

            SetCell(sheet, row, 2, concatVPlusDate);
            row++;
            SetCell(sheet, row, 1, "ExtractionDate");
            string dateCan = DateTime.Now.ToString(
                    "yyyy/MM/dd h:mm:ss tt",
                    CultureInfo.GetCultureInfo("en-CA")
                );
            SetCell(sheet, row, 2, dateCan);
            row++;

            SetCell(sheet, row, 1, "UnitSystem");
            SetCell(sheet, row, 2, BL.UnitSystemOfThisFile.ToString());
            row++;

            #endregion Project identification    

            BL.Logger.Debug("Step-20: Finished writing information to excel");
        }

        private static void SetCell(Sheet ws, int row, int col, string value)
        {
            ws.writeStr(row, col, value);
        }

        /// <summary>
        /// Helper to get all Elements for a given category,
        /// identified either by a built-in category or by a category name.
        /// </summary>
        private static void ResolveContentExcelFiles(IReadOnlyList<(string FileName, string Url)>? contentFiles, string projectNumber)
        {
            if (contentFiles == null || contentFiles.Count == 0)
            {
                BL.Logger?.Warn("No contentFiles provided in params.json.");
                return;
            }

            string unitTag = BL.UnitSystemOfThisFile.ToString(); // "MET" or "IMP"
            BL.Logger?.Debug($"Resolving Content Excel files for UnitSystem={unitTag}, ProjectNumber={projectNumber}");

            var templateEntry = contentFiles.FirstOrDefault(f =>
                !string.IsNullOrWhiteSpace(f.FileName) &&
                !f.FileName.Contains("_Proj_", StringComparison.OrdinalIgnoreCase) &&
                f.FileName.Contains(unitTag, StringComparison.OrdinalIgnoreCase));

            if (!string.IsNullOrWhiteSpace(templateEntry.Url))
            {
                BL.TemplateCorrectExcelFile = DownloadContentFile(templateEntry.FileName, templateEntry.Url);
                BL.Logger?.Debug("TemplateCorrectExcelFile set to: " + BL.TemplateCorrectExcelFile);
            }

            var projEntry = contentFiles.FirstOrDefault(f =>
                !string.IsNullOrWhiteSpace(f.FileName) &&
                f.FileName.Contains("_Proj_", StringComparison.OrdinalIgnoreCase) &&
                f.FileName.Contains(unitTag, StringComparison.OrdinalIgnoreCase) &&
                (string.IsNullOrWhiteSpace(projectNumber) || f.FileName.Contains(projectNumber, StringComparison.OrdinalIgnoreCase)));

            if (string.IsNullOrWhiteSpace(projEntry.Url))
            {
                projEntry = contentFiles.FirstOrDefault(f =>
                    !string.IsNullOrWhiteSpace(f.FileName) &&
                    f.FileName.Contains("_Proj_", StringComparison.OrdinalIgnoreCase) &&
                    f.FileName.Contains(unitTag, StringComparison.OrdinalIgnoreCase));
            }

            if (!string.IsNullOrWhiteSpace(projEntry.Url))
            {
                BL.CurrentProjectExcelFile = DownloadContentFile(projEntry.FileName, projEntry.Url);
                BL.Logger?.Debug("CurrentProjectExcelFile set to: " + BL.CurrentProjectExcelFile);
            }
        }

        private static string DownloadContentFile(string fileName, string url)
        {
            string localPath = Path.Combine(Directory.GetCurrentDirectory(), fileName);
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(60) };
            byte[] bytes = http.GetByteArrayAsync(url).GetAwaiter().GetResult();
            File.WriteAllBytes(localPath, bytes);
            return localPath;
        }

        public static List<Element> GetTargetElements(
          Document doc,
          object targetCategory,
          bool isInstance)
        {
            List<Element> elements;

            bool isName = targetCategory.GetType().Equals(typeof(string));

            if (isName)
            {
                Category cat = doc.Settings.Categories.get_Item(targetCategory as string);
                FilteredElementCollector collector = new FilteredElementCollector(doc);
                collector.OfCategoryId(cat.Id);
                elements = new List<Element>(collector);
            }
            else
            {
                FilteredElementCollector collector = null;
                if (isInstance)
                {
                    collector = new FilteredElementCollector(doc).WhereElementIsNotElementType();
                }
                else
                {
                    collector = new FilteredElementCollector(doc).WhereElementIsElementType();
                }

                collector.OfCategory((BuiltInCategory)targetCategory);
                elements = collector.ToList<Element>();
            }
            return elements;
        }
    }
}
