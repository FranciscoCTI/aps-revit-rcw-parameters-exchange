using Autodesk.Forge.DesignAutomation;
using Autodesk.Revit.ApplicationServices;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Events;
using EnumsNET;
using GHD_RevitTemplateAutomation;
using GHD_RevitTemplateAutomation.RevitShared.Helpers;
using GHD_RevitTemplateAutomation.RevitShared.Models.Detective;
using ClosedXML.Excel;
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
            using var book = new XLWorkbook();
            AppendModelToWorkbook(book, doc, Enums.GHDDiscipline.AR.ToString(), Enums.GHDDiscipline.AR, contentFiles, out string exportingFileName);
            BL.Logger?.Debug("Step-21: Saving Excel to: " + exportingFileName);
            book.SaveAs(exportingFileName);
            if (!string.Equals(exportingFileName, "result.xls", StringComparison.OrdinalIgnoreCase))
            {
                File.Copy(exportingFileName, "result.xls", overwrite: true);
            }
            BL.Logger?.Debug("Step-22: Excel file saved.");
            return true;
        }

        internal static void AppendModelToWorkbook(
            XLWorkbook book,
            Document doc,
            string sheetNameInput,
            Enums.GHDDiscipline discipline,
            IReadOnlyList<(string FileName, string Url)>? contentFiles,
            out string exportingFileName)
        {
            BL.Logger?.Debug("Step-11: Initialize export process");

            BL.CurrentDoc = doc;
            BL.GetUnitSystem();
            BL.DisciplinesToUse = [discipline];

            BL.Logger?.Debug("Step-14: Initialize BackGroundLayer properties.");
            BL.CurrentPBIData = new PowerBIData();
            BL.CurrentCheckResults = new CheckResults();
            BL.CheckAnalizer = new CheckAnalizer();

            BL.Logger?.Debug("Step-15: Prepare export file name.");
            string safeFileNumber = BL.CurrentPBIData.LocalProjectNumber.Replace("%", "pct");
            exportingFileName = "GHD_PBI_DataFor_" + safeFileNumber + ".xlsx";

            BL.Logger?.Debug("Exporting file name is: " + exportingFileName);
            BL.CurrentPBIData.FileName = exportingFileName;

            ResolveContentExcelFiles(contentFiles, safeFileNumber);

            BL.Logger?.Debug("Step-16: Creating root HierarchyNode");
            HierarchyNode rootNode = new HierarchyNode("Root");
            BL.Logger?.Debug("Step-17: Setting up the hierarchy node structure");
            NodeCreator.SetNodeStructure(rootNode);

            BL.Logger?.Debug("Step-18: Resolving the nodes");
            rootNode.Resolve();

            BL.CurrentPBIData.GetPagePointStore(BL.DisciplinesToUse.First());

            string safeSheetName = SanitizeUniqueSheetName(book, sheetNameInput);
            SetProjectInfoToExcel(book, rootNode, safeSheetName);
        }

        private static string SanitizeUniqueSheetName(XLWorkbook book, string rawName)
        {
            char[] invalid = ['\\', '/', '?', '*', '[', ']', ':'];
            string cleaned = new string((rawName ?? "Sheet").Trim().Select(c => invalid.Contains(c) ? '_' : c).ToArray());
            if (string.IsNullOrWhiteSpace(cleaned)) cleaned = "Sheet";
            if (cleaned.Length > 31) cleaned = cleaned.Substring(0, 31);
            return cleaned;
        }

        private static void SetProjectInfoToExcel(XLWorkbook book, HierarchyNode rootNode, string discipline)
        {
            PowerBIData data = BL.CurrentPBIData;
            CheckResults cr = BL.CurrentCheckResults;

            BL.Logger.Debug("Step 19: Writing results to excel file");

            int row = 0;

            string sheetName = discipline;

            var existingWs = book.Worksheets.FirstOrDefault(w => string.Equals(w.Name, sheetName, StringComparison.OrdinalIgnoreCase));
            existingWs?.Delete();
            IXLWorksheet ws = book.Worksheets.Add(sheetName);
            
            #region Project identification
            SetCell(ws, row, 0, "Check ID");
            SetCell(ws, row, 1, "Check Name");
            SetCell(ws, row, 2, "Value");
            SetCell(ws, row, 3, "Column4");
            SetCell(ws, row, 4, "Column5");
            SetCell(ws, row, 5, "Column6");
            SetCell(ws, row, 6, "Column7");
            SetCell(ws, row, 7, "Column8");
            SetCell(ws, row, 8, "Column9");
            SetCell(ws, row, 9, "Column10");
            SetCell(ws, row, 10, "Column11");
            SetCell(ws, row, 11, "Column12");
            SetCell(ws, row, 12, "Column13");
            row++;

            SetCell(ws, row, 1, nameof(data.FileName));
            SetCell(ws, row, 2, data.FileName);
            SetCell(ws, row, 3, data.FileName.Length.ToString());
            row++;

            SetCell(ws, row, 1, nameof(data.ACCProjectName));
            SetCell(ws, row, 2, data.ACCProjectName);
            SetCell(ws, row, 3, data.ACCProjectName.Length.ToString());
            row++;

            SetCell(ws, row, 1, nameof(data.LocalProjectName));
            SetCell(ws, row, 2, data.LocalProjectName);
            row++;

            SetCell(ws, row, 1, nameof(data.ACCProjectNumber));
            SetCell(ws, row, 2, data.ACCProjectNumber);
            row++;

            SetCell(ws, row, 1, nameof(data.LocalProjectNumber));
            SetCell(ws, row, 2, data.LocalProjectNumber);
            row++;

            var revitYear = BackGroundLayer.RevitVersion;
            SetCell(ws, row, 1, "Software");
            SetCell(ws, row, 2, "Revit " + revitYear);
            row++;

            var assembly = Assembly.GetExecutingAssembly();
            var assVersion = assembly.GetName().Version;
            SetCell(ws, row, 1, "Version");

            var assVersionLastNum = assVersion.ToString().Split('.').LastOrDefault();

            string buildDate = assembly
                .GetCustomAttributes<AssemblyMetadataAttribute>()
                .FirstOrDefault(x => x.Key == "BuildDate")
                ?.Value;

            string concatVPlusDate = "v_" + buildDate + "_r" + assVersionLastNum;

            SetCell(ws, row, 2, concatVPlusDate);
            row++;
            SetCell(ws, row, 1, "ExtractionDate");
            string dateCan = DateTime.Now.ToString(
                    "yyyy/MM/dd h:mm:ss tt",
                    CultureInfo.GetCultureInfo("en-CA")
                );
            SetCell(ws, row, 2, dateCan);
            row++;

            SetCell(ws, row, 1, "UnitSystem");
            SetCell(ws, row, 2, BL.UnitSystemOfThisFile.ToString());
            row++;

            #endregion Project identification    

            #region Linked elements
            foreach (var item in data.LinkedModels)
            {
                SetCell(ws, row, 1, "Linked Revit Model");
                SetCell(ws, row, 2, item.Name);
                SetCell(ws, row, 3, item.Path);
                row++;

            }

            foreach (var item in data.LinkedCADFiles)
            {
                SetCell(ws, row, 1, "Linked CAD file");
                SetCell(ws, row, 2, item.Name);
                SetCell(ws, row, 3, item.Path);
                row++;
            }

            SetCell(ws, row, 0, "Imported Images");
            foreach (var im in data.Images)
            {
                SetCell(ws, row, 1, "ImportedImage");
                SetCell(ws, row, 2, im.Name);
                SetCell(ws, row, 3, Math.Round(im.Weight, 2).ToString());
                SetCell(ws, row, 4, Math.Round(im.Height, 2).ToString());

                if (im.Location != null)
                {
                    SetCell(ws, row, 5, "X: " + Math.Round(im.Location.X, 2));
                    SetCell(ws, row, 6, "Y: " + Math.Round(im.Location.Y, 2));
                }
                row++;
            }

            SetCell(ws, row, 0, "Skp elements");
            foreach (var skp in data.SkpElements.OrderBy(x => x.IsLink))
            {
                SetCell(ws, row, 1, "Skp element");
                SetCell(ws, row, 2, skp.Name);
                SetCell(ws, row, 3, skp.IsLink.ToString());
                row++;
            }

            SetCell(ws, row, 0, "Point Clouds:");
            row++;

            foreach ((PointCloudInstance inst, PointCloudType type, string path) item in data.PointClouds)
            {
                SetCell(ws, row, 1, "PointCloud");

                string mess = item.inst.Name + ": ID = " + item.inst.Id.ToString();
                SetCell(ws, row, 2, mess);
                row++;
            }
            row++;
            #endregion Linked elements

            #region Location Data
            SetCell(ws, row, 0, "PBP Location Data");
            row++;

            SetCell(ws, row, 1, "PBP" + nameof(data.PBPLocationData.EastWest));
            SetCell(ws, row, 2, data.PBPLocationData.EastWest.ToString());
            row++;

            SetCell(ws, row, 1, "PBP" + nameof(data.PBPLocationData.NorthSouth));
            SetCell(ws, row, 2, data.PBPLocationData.NorthSouth.ToString());
            row++;

            SetCell(ws, row, 1, "PBP" + nameof(data.PBPLocationData.Elevation));
            SetCell(ws, row, 2, data.PBPLocationData.Elevation.ToString());
            row++;

            SetCell(ws, row, 1, "PBP" + nameof(data.PBPLocationData.AngleToTN));
            SetCell(ws, row, 2, data.PBPLocationData.AngleToTN.ToString());
            row++;

            SetCell(ws, row, 0, "Survey Point Location Data");
            row++;

            SetCell(ws, row, 1, "Survey" + nameof(data.SurveyLocationData.EastWest));
            SetCell(ws, row, 2, data.SurveyLocationData.EastWest.ToString());
            row++;

            SetCell(ws, row, 1, "Survey" + nameof(data.SurveyLocationData.NorthSouth));
            SetCell(ws, row, 2, data.SurveyLocationData.NorthSouth.ToString());
            row++;

            SetCell(ws, row, 1, "Survey" + nameof(data.SurveyLocationData.Elevation));
            SetCell(ws, row, 2, data.SurveyLocationData.Elevation.ToString());
            row++;
            #endregion location Data

            #region Warnings
            SetCell(ws, row, 0, "Warnings");
            row++;

            BL.Logger.Debug("WARNINGS");
            BL.Logger.Debug(data.Warnings.Count().ToString());
            foreach (var item in data.Warnings)
            {
                FailureMessage fm = item as FailureMessage;
                if (fm == null) continue;
                try
                {
                    string mess = fm.GetDescriptionText();
                    string severity = fm.GetSeverity().ToString();
                    string failingElements = GetFailingElementsAsString(fm);
                    List<string> failingCategories = GetFailingCategories(fm);
                    string mainCat = failingCategories
                        .GroupBy(x => x)
                        .OrderByDescending(g => g.Count())
                        .FirstOrDefault()?.Key ?? string.Empty;
                    SetCell(ws, row, 1, "Warning");
                    SetCell(ws, row, 2, mess);

                    SetCell(ws, row, 3, severity);
                    SetCell(ws, row, 4, failingElements);
                    SetCell(ws, row, 5, mainCat);
                    SetCell(ws, row, 6, sheetName);
                    row++;
                }
                catch (System.Exception e)
                {
                    BL.Logger.Debug($"There was a problem with this warning: {e}");
                }
            }
            row++;
            #endregion Warnings

            #region Double Counting
            
            SetCell(ws, row, 0, "Double Counting Elements");
            row++;

            foreach (var item in data.DoubleCounting)
            {
                SetCell(ws, row, 1, "DoubleCounting");
                SetCell(ws, row, 2, item.Name);
                SetCell(ws, row, 3, item.Category.Name);
                row++;
            }

            row++;

            #endregion Double Counting

            #region Views
            //Sheet views not on sheets
            SetCell(ws, row, 0, "ViewsNotOnSheets");
            row++;
             
            foreach (var item in data.SheetViewsNotOnSheets)
            {
                SetCell(ws, row, 1, "View Not On Sheet");

                string mess = item.ViewType.GetName() + " - " + item.Name;
                SetCell(ws, row, 2, mess);
                SetCell(ws, row, 3, sheetName);
                row++;
            }

            //Work views on sheets
            SetCell(ws, row, 0, "Work Views On Sheets");
            row++;

            foreach (var item in data.WorkViewsOnSheets)
            {
                SetCell(ws, row, 1, "Work View On Sheet");

                string mess = item.ViewType.GetName() + " - " + item.Name;
                SetCell(ws, row, 2, mess);
                SetCell(ws, row, 3, sheetName);
                row++;
            }

            foreach (var item in data.ViewsWithoutTemplate)
            {
                SetCell(ws, row, 1, "View not using template");

                string mess = item.Name;
                SetCell(ws, row, 2, mess);
                row++;
            }
            row++;
            #endregion Views

            #region Levels
            SetCell(ws, row, 0, "Levels information:");
            row++;

            foreach (var item in data.CurrentLevelInstances)
            {
                SetCell(ws, row, 1, "Current Level");
                SetCell(ws, row, 2, item.GetName());
                row++;
            }

            foreach (var item in data.MissingLevelInstances)
            {
                SetCell(ws, row, 1, "Missing Level");
                SetCell(ws, row, 2, item);
                row++;
            }

            foreach (var item in data.NotCompliantLevelInstances)
            {
                SetCell(ws, row, 1, "Non Compliant Level");
                SetCell(ws, row, 2, item.GetName());
                SetCell(ws, row, 3, item.IsStructural.ToString());
                SetCell(ws, row, 4, item.IsBuildingStory.ToString());
                SetCell(ws, row, 5, item.InternalElevation.ToString());
                SetCell(ws, row, 6, item.SurveyElevation.ToString());
                SetCell(ws, row, 7, item.Description);
                SetCell(ws, row, 8, item.WrongInput);
                row++;
            }
            row++;
            #endregion Levels
            
            #region Grids
            SetCell(ws, row, 0, "Grids information:");
            row++;

            foreach (var item in data.CurrentGridsInstances)
            {
                SetCell(ws, row, 1, "Current Grid");
                SetCell(ws, row, 2, item.GetName());
                row++;
            }

            foreach (var item in data.MissingGridInstances)
            {
                SetCell(ws, row, 1, "Missing Grid");
                SetCell(ws, row, 2, item);
                row++;
            }

            foreach (var item in data.NotCompliantGridInstances)
            {
                SetCell(ws, row, 1, "Not Compliant Grid");
                SetCell(ws, row, 2, item.GetName());
                SetCell(ws, row, 3, "(" + item.StartX + " , " + item.StartY + ")");
                SetCell(ws, row, 4, "(" + item.EndX + " , " + item.EndY + ")");
                SetCell(ws, row, 5, item.WrongInput);
                row++;
            }
            row++;
            #endregion Grids

            #region Worksets
            SetCell(ws, row, 0, "Worksets information:");
            row++;

            foreach (var item in data.ElementsPerWorkset)
            {
                SetCell(ws, row, 1, "Current Workset");

                string mess = item.Key.Name;
                SetCell(ws, row, 2, mess);
                SetCell(ws, row, 3, item.Value.ToString());
                row++;
            }

            foreach (var item in data.NonCompliantWorksets)
            {
                SetCell(ws, row, 1, "Non Compliant Workset");

                string mess = item;
                SetCell(ws, row, 2, mess);
                row++;
            }
            foreach (var item in data.MissingWorksets)
            {
                SetCell(ws, row, 1, "Missing Workset");

                string mess = item;
                SetCell(ws, row, 2, mess);
                row++;
            }
            row++;
            #endregion Worksets

            #region Monitoring elements
            SetCell(ws, row, 0, "Monitored elements:");
            row++;

            foreach (var item in data.MonitoringElements)
            {
                SetCell(ws, row, 1, "Monitoring Element");

                string mess = item.Element.Name + ": ID = " + item.Element.Id.ToString();
                SetCell(ws, row, 2, mess);

                string monitored = item.LinkInstance.Name;
                string justName = monitored.Split(':').First();
                SetCell(ws, row, 3, justName);

                string category = item.Category.Name;
                SetCell(ws, row, 4, category);

                SetCell(ws, row, 5, sheetName);

                row++;
            }
            row++;
            #endregion Monitoring elements

            #region Mirrored elements
            SetCell(ws, row, 0, "Mirrored elements:");
            row++;

            foreach (var item in data.Mirrored)
            {
                SetCell(ws, row, 1, "Mirrored Element");
                SetCell(ws, row, 2, item.Name);
                SetCell(ws, row, 3, item.Category.Name);
                row++;
            }
            row++;
            #endregion Mirrored elements

            #region Families
            SetCell(ws, row, 0, "Itemized too big Families:");

            foreach (var item in data.FamiliesTooComplex)
            {
                SetCell(ws, row, 1, "Too Big Family");

                string mess = item.Element.Name;
                SetCell(ws, row, 2, mess);

                SetCell(ws, row, 3, item.Complexity.ToString());

                SetCell(ws, row, 4, item.Element.FamilyCategory.Name);

                SetCell(ws, row, 5, sheetName);
                row++;
            }

            SetCell(ws, row, 0, "Not Loaded Content");
            foreach (var nl in data.NotLoadedContent)
            {
                SetCell(ws, row, 1, "NotLoadedContent");
                SetCell(ws, row, 2, nl.NewFamilyName);
                SetCell(ws, row, 3, StringHelpers.GetPrefix(nl.NewFamilyName));
                row++;
            }

            SetCell(ws, row, 0, "Not Compliant Content");
            foreach (var nl in data.NotCompliantContent)
            {
                SetCell(ws, row, 1, "NotCompliantContent");
                SetCell(ws, row, 2, nl.Name);
                SetCell(ws, row, 3, nl.Category != null ? nl.Category.Name : nl.FamilyCategory.Name);
                SetCell(ws, row, 4, Enums.ContentType.ExternalFamily.ToString());
                row++;
            }

            SetCell(ws, row, 0, "Not Compliant System Types");
            foreach (var nl in data.NotCompliantSystemTypes)
            {
                SetCell(ws, row, 1, "NotCompliantContent");
                SetCell(ws, row, 2, nl.Name);
                SetCell(ws, row, 3, nl.Category != null ? nl.Category.Name : "None");
                SetCell(ws, row, 4, "SystemType");
                row++;
            }

            SetCell(ws, row, 0, "Non complaint Generic Models");
            foreach (var gen in data.NonCompliantGenericModelElements)
            {
                SetCell(ws, row, 1, "GenericModel");
                SetCell(ws, row, 2, gen.Name);
                string inPlace = (gen as FamilyInstance).Symbol.Family.IsInPlace ? "In-PlaceComponent" : "LoadableComponent";
                SetCell(ws, row, 3, inPlace);
                row++;
            }

            SetCell(ws, row, 0, "In-Place Families");
            row++;

            foreach (var item in data.InPlaceFamilies)
            {
                SetCell(ws, row, 1, "InPlaceFamily");

                string cat = item.FamilyCategory.Name;

                string mess = item.Name;
                SetCell(ws, row, 2, mess);
                SetCell(ws, row, 3, cat);
                SetCell(ws, row, 4, sheetName);
                row++;
            }

            row++;
            #endregion Families

            #region TextTypes
            SetCell(ws, row, 0, "CurrentTextTypes");
            foreach (var nc in data.CurrentTextTypes)
            {
                SetCell(ws, row, 1, "CurrentTextType");
                SetCell(ws, row, 2, nc.GetName());
                SetCell(ws, row, 3, nc.WrongInput);
                row++;
            }

            SetCell(ws, row, 0, "NotCompliantTextType");
            foreach (var nc in data.NotCompliantTextTypes)
            {
                SetCell(ws, row, 1, "NotCompliantTextType");
                SetCell(ws, row, 2, nc.GetName());
                SetCell(ws, row, 3, nc.WrongInput);
                SetCell(ws, row, 4, "TextStyle");
                row++;
            }

            SetCell(ws, row, 0, "MissingTextType");
            foreach (var mts in data.MissingTextTypes)
            {
                SetCell(ws, row, 1, "MissingTextType");
                SetCell(ws, row, 2, mts.GetName());
                row++;
            }
            row++;
            #endregion TextTypes

            #region DimensionTypes
            SetCell(ws, row, 0, "CurrentDimensionTypes");
            foreach (var cd in data.DimensionStyles)
            {
                SetCell(ws, row, 1, "CurrentDimensionType");
                SetCell(ws, row, 2, cd.Name);
                SetCell(ws, row, 3, cd.StyleType.ToString());
                row++;
            }

            SetCell(ws, row, 0, "Not compliant dimension types");
            foreach (var nc in data.NotCompliantDimensionStyles)
            {
                SetCell(ws, row, 1, "NotCompliantDimensionStyles");
                SetCell(ws, row, 2, nc.GetName());
                SetCell(ws, row, 3, nc.WrongInput);
                SetCell(ws, row, 4, nc.DimensionType.ToString());
                row++;
            }

            SetCell(ws, row, 0, "MissingDimensionStyles");
            foreach (var mts in data.MissingDimensionStyles)
            {
                SetCell(ws, row, 1, "MissingDimensionStyle");
                SetCell(ws, row, 2, mts.GetName());
                SetCell(ws, row, 3, mts.DimensionType.ToString());
                row++;
            }
            row++;
            #endregion DimensionTypes

            #region Lines patterns and styles
            SetCell(ws, row, 0, "Current Line patterns");
            foreach (var nclp in data.CurrentLinePatterns)
            {
                SetCell(ws, row, 1, "CurrentLinePatterns");
                SetCell(ws, row, 2, nclp.GetName());
                row++;
            }

            SetCell(ws, row, 0, "Line patterns Not compliant");
            foreach (var nclp in data.NotCompliantLinePatterns)
            {
                SetCell(ws, row, 1, "NotCompliantLinePatterns");
                SetCell(ws, row, 2, nclp.GetName());
                SetCell(ws, row, 3, nclp.WrongInput);
                SetCell(ws, row, 4, "Line Patterns");
                row++;
            }

            SetCell(ws, row, 0, "Line patterns missing");
            foreach (var mlp in data.MissingLinePatterns)
            {
                SetCell(ws, row, 1, "MissingLinePatterns");
                SetCell(ws, row, 2, mlp.GetName());
                row++;
            }

            SetCell(ws, row, 0, "Current Line styles");
            foreach (var nclp in data.CurrentLineStyles)
            {
                SetCell(ws, row, 1, "CurrentLineStyles");
                SetCell(ws, row, 2, nclp.GetName());
                row++;
            }

            SetCell(ws, row, 0, "Not compliant Line styles");
            foreach (var nclp in data.NotCompliantLineStyle)
            {
                SetCell(ws, row, 1, "NotCompliantLineStyles");
                SetCell(ws, row, 2, nclp.GetName());
                SetCell(ws, row, 3, nclp.WrongInput);
                SetCell(ws, row, 4, "Line Style");
                row++;
            }

            SetCell(ws, row, 0, "Line styles missing");
            foreach (var mlp in data.MissingLineStyles)
            {
                SetCell(ws, row, 1, "MissingLineStyles");
                SetCell(ws, row, 2, mlp.GetName());
                row++;
            }
            row++;
            #endregion Lines patterns and styles

            #region Fill Patterns and Regions
            SetCell(ws, row, 0, "Current Fill Region Types");
            foreach (var frt in data.CurrentFilledRegionTypes)
            {
                SetCell(ws, row, 1, "FillRegionType");
                SetCell(ws, row, 2, frt.GetName());
                row++;
            }

            SetCell(ws, row, 0, "Non compliant Fill Region Type");
            foreach (var ncfrt in data.NonCompliantFilledRegionTypes)
            {
                SetCell(ws, row, 1, "NonCompliantFillRegionType");
                SetCell(ws, row, 2, ncfrt.GetName());
                SetCell(ws, row, 3, ncfrt.WrongInput);
                SetCell(ws, row, 4, "Fill Region Type");
                row++;
            }

            SetCell(ws, row, 0, "Missing Fill Region Type");
            foreach (var mfrt in data.MissingFilledRegionTypes)
            {
                SetCell(ws, row, 1, "MissingFillRegionType");
                SetCell(ws, row, 2, mfrt.GetName());
                row++;
            }

            SetCell(ws, row, 0, "Current Fill Pattern Types");
            foreach (var fpt in data.CurrentFillPatternTypes)
            {
                SetCell(ws, row, 1, "FillPatternType");
                SetCell(ws, row, 2, fpt.GetName());
                row++;
            }

            SetCell(ws, row, 0, "Non Compliant Fill Pattern Type");
            foreach (var ncfpt in data.NonCompliantFillPatternTypes)
            {
                SetCell(ws, row, 1, "NonCompliantFillPatternType");
                SetCell(ws, row, 2, ncfpt.GetName());
                SetCell(ws, row, 3, ncfpt.WrongInput);
                SetCell(ws, row, 4, "Fill Pattern Type");
                row++;
            }

            SetCell(ws, row, 0, "Missing Fill Pattern Type");
            foreach (var mfpt in data.MissingFillPatternTypes)
            {
                SetCell(ws, row, 1, "MissingFillPatternType");
                SetCell(ws, row, 2, mfpt.GetName());
                row++;
            }
            row++;
            #endregion Fill Patterns and Regions

            #region Groups
            BL.Logger.Debug("DEBUG-Groups");
            SetCell(ws, row, 0, "Groups");
            foreach (var gr in data.Groups.OrderBy(x => x.GroupType))
            {
                SetCell(ws, row, 1, "Group");
                SetCell(ws, row, 2, gr.GroupType);
                SetCell(ws, row, 3, gr.Name);
                SetCell(ws, row, 4, gr.ElementCount.ToString());
                row++;
            }
            row++;
            #endregion

            #region ObjectStyles
            BL.Logger.Debug("DEBUG-Object styles");
            SetCell(ws, row, 0, "Object styles Data:");

            foreach (var item in data.CurrentObjectStyles)
            {
                SetCell(ws, row, 1, "Current Object Style");
                SetCell(ws, row, 2, item.Parent);
                SetCell(ws, row, 3, item.Subcategory);
                row++;
            }

            foreach (var item in data.MissingObjectStyles)
            {
                SetCell(ws, row, 1, "Missing Object Style");
                SetCell(ws, row, 2, item.Parent);
                SetCell(ws, row, 3, item.Subcategory);
                row++;
            }

            foreach (var item in data.NonCompliantObjectStyles)
            {
                SetCell(ws, row, 1, "Not Compliant Object Style");
                SetCell(ws, row, 2, item.Parent);
                SetCell(ws, row, 3, item.Subcategory == "" || item.Subcategory == null ? "Parent" : item.Subcategory);
                SetCell(ws, row, 4, item.WrongInput);
                row++;
            }

            row++;
            #endregion

            #region General checks sumups
            BL.Logger.Debug("DEBUG-Check sum ups");
            row++;
            SetCell(ws, row, 0, "Checks sum up");
            SetCell(ws, row, 1, "File Size");
            SetCell(ws, row, 2, data.Filesize.ToString());
            SetCell(ws, row, 3, sheetName);
            row++;

            SetCell(ws, row, 0, "Checks sum up");
            SetCell(ws, row, 1, DetectiveHelpers.CheckVisibleName(nameof(cr.ProjectNameIsConsistent)));
            SetCell(ws, row, 2, DetectiveHelpers.FromBoolToPass(cr.ProjectNameIsConsistent));
            SetCell(ws, row, 3, data.FileName);
            row++;

            SetCell(ws, row, 0, "Checks sum up");
            SetCell(ws, row, 1, DetectiveHelpers.CheckVisibleName(nameof(cr.ProjectNumberIsConsistent)));
            SetCell(ws, row, 2, DetectiveHelpers.FromBoolToPass(cr.ProjectNumberIsConsistent));
            SetCell(ws, row, 3, data.FileName);
            row++;

            SetCell(ws, row, 0, "Checks sum up");
            SetCell(ws, row, 1, DetectiveHelpers.CheckVisibleName(nameof(cr.HasNoErrorsOrWarnings)));
            SetCell(ws, row, 2, DetectiveHelpers.FromBoolToPass(cr.HasNoErrorsOrWarnings));
            SetCell(ws, row, 3, data.FileName);
            row++;

            SetCell(ws, row, 0, "Checks sum up");
            SetCell(ws, row, 1, DetectiveHelpers.CheckVisibleName(nameof(cr.LevelsComplyWithStandard)));
            SetCell(ws, row, 2, DetectiveHelpers.FromBoolToPass(cr.LevelsComplyWithStandard));
            SetCell(ws, row, 3, data.FileName);
            row++;

            SetCell(ws, row, 0, "Checks sum up");
            SetCell(ws, row, 1, DetectiveHelpers.CheckVisibleName(nameof(cr.HasNoInPlaceFamilies)));
            SetCell(ws, row, 2, DetectiveHelpers.FromBoolToPass(cr.HasNoInPlaceFamilies));
            SetCell(ws, row, 3, data.FileName);
            row++;

            SetCell(ws, row, 0, "Checks sum up");
            SetCell(ws, row, 1, DetectiveHelpers.CheckVisibleName(nameof(cr.BPBCoordinatesAreSet)));
            SetCell(ws, row, 2, DetectiveHelpers.FromBoolToPass(cr.BPBCoordinatesAreSet));
            SetCell(ws, row, 3, data.FileName);
            row++;

            SetCell(ws, row, 0, "Checks sum up");
            SetCell(ws, row, 1, DetectiveHelpers.CheckVisibleName(nameof(cr.SurveyCoordinatesAreSet)));
            SetCell(ws, row, 2, DetectiveHelpers.FromBoolToPass(cr.SurveyCoordinatesAreSet));
            SetCell(ws, row, 3, data.FileName);
            row++;

            SetCell(ws, row, 0, "Checks sum up");
            SetCell(ws, row, 1, DetectiveHelpers.CheckVisibleName(nameof(cr.PointCloudsAreInTheCorrectWS)));
            SetCell(ws, row, 2, DetectiveHelpers.FromBoolToPass(cr.PointCloudsAreInTheCorrectWS));
            SetCell(ws, row, 3, data.FileName);
            row++;

            SetCell(ws, row, 0, "Checks sum up");
            SetCell(ws, row, 1, DetectiveHelpers.CheckVisibleName(nameof(cr.RevitLinksCheck)));
            SetCell(ws, row, 2, DetectiveHelpers.FromBoolToPass(cr.RevitLinksCheck));
            SetCell(ws, row, 3, data.FileName);
            row++;

            SetCell(ws, row, 0, "Checks sum up");
            SetCell(ws, row, 1, DetectiveHelpers.CheckVisibleName(nameof(cr.AllSheetViewsAreOnSheets)));
            SetCell(ws, row, 2, DetectiveHelpers.FromBoolToPass(cr.AllSheetViewsAreOnSheets));
            SetCell(ws, row, 3, data.FileName);
            row++;

            SetCell(ws, row, 0, "Checks sum up");
            SetCell(ws, row, 1, DetectiveHelpers.CheckVisibleName(nameof(cr.ThereAreNoWorkViewsOnSheets)));
            SetCell(ws, row, 2, DetectiveHelpers.FromBoolToPass(cr.ThereAreNoWorkViewsOnSheets));
            SetCell(ws, row, 3, data.FileName);
            row++;

            SetCell(ws, row, 0, "Checks sum up");
            SetCell(ws, row, 1, DetectiveHelpers.CheckVisibleName(nameof(cr.AreWorksetsCompliantWithStandard)));
            SetCell(ws, row, 2, DetectiveHelpers.FromBoolToPass(cr.AreWorksetsCompliantWithStandard));
            SetCell(ws, row, 3, data.FileName);
            row++;

            SetCell(ws, row, 0, "Checks sum up");
            SetCell(ws, row, 1, DetectiveHelpers.CheckVisibleName(nameof(cr.ThereAreNoMissingWorksets)));
            SetCell(ws, row, 2, DetectiveHelpers.FromBoolToPass(cr.ThereAreNoMissingWorksets));
            SetCell(ws, row, 3, data.FileName);
            row++;

            SetCell(ws, row, 0, "Checks sum up");
            SetCell(ws, row, 1, DetectiveHelpers.CheckVisibleName(nameof(cr.AreThereElementsBeingMonitored)));
            SetCell(ws, row, 2, DetectiveHelpers.FromBoolToPass(cr.AreThereElementsBeingMonitored));
            SetCell(ws, row, 3, data.FileName);
            row++;

            SetCell(ws, row, 0, "Checks sum up");
            SetCell(ws, row, 1, DetectiveHelpers.CheckVisibleName(nameof(cr.IsViewBrowserOrganizationCompliant)));
            SetCell(ws, row, 2, DetectiveHelpers.FromBoolToPass(cr.IsViewBrowserOrganizationCompliant));
            SetCell(ws, row, 3, data.FileName);
            row++;

            SetCell(ws, row, 0, "Checks sum up");
            SetCell(ws, row, 1, DetectiveHelpers.CheckVisibleName(nameof(cr.IsSheetBrowserOrganizationCompliant)));
            SetCell(ws, row, 2, DetectiveHelpers.FromBoolToPass(cr.IsSheetBrowserOrganizationCompliant));
            SetCell(ws, row, 3, data.FileName);
            row++;

            SetCell(ws, row, 0, "Checks sum up");
            SetCell(ws, row, 1, DetectiveHelpers.CheckVisibleName(nameof(cr.IsScheduleBrowserOrganizationCompliant)));
            SetCell(ws, row, 2, DetectiveHelpers.FromBoolToPass(cr.IsScheduleBrowserOrganizationCompliant));
            SetCell(ws, row, 3, data.FileName);
            row++;

            SetCell(ws, row, 0, "Checks sum up");
            SetCell(ws, row, 1, DetectiveHelpers.CheckVisibleName(nameof(cr.DWGPass)));
            SetCell(ws, row, 2, DetectiveHelpers.FromBoolToPass(cr.DWGPass));
            SetCell(ws, row, 3, data.FileName);
            row++;

            SetCell(ws, row, 0, "Checks sum up");
            SetCell(ws, row, 1, DetectiveHelpers.CheckVisibleName(nameof(cr.FamiliesNotTooComplex)));
            SetCell(ws, row, 2, DetectiveHelpers.FromBoolToPass(cr.FamiliesNotTooComplex));
            SetCell(ws, row, 3, data.FileName);
            row++;

            SetCell(ws, row, 0, "Checks sum up");
            SetCell(ws, row, 1, "TooBigFamiliesCheck");
            SetCell(ws, row, 2, data.FamiliesTooComplex.Count().ToString());
            SetCell(ws, row, 3, sheetName);
            row++;

            SetCell(ws, row, 0, "Checks sum up");
            SetCell(ws, row, 1, DetectiveHelpers.CheckVisibleName("AllOverlaysCheck"));
            var allRevitLinksOverlays = DetectiveHelpers.FromBoolToPass(data.LinkedModels.All(x => x.IsOverlay));
            SetCell(ws, row, 2, allRevitLinksOverlays.ToString());
            SetCell(ws, row, 3, data.FileName);
            row++;

            SetCell(ws, row, 0, "Checks sum up");
            SetCell(ws, row, 1, "NonCompliantObjectStylesCheck");
            SetCell(ws, row, 2, data.NonCompliantObjectStyles.Count().ToString());
            SetCell(ws, row, 3, sheetName);
            row++;

            SetCell(ws, row, 0, "Checks sum up");
            SetCell(ws, row, 1, "ViewsUsingTemplateCheck");
            SetCell(ws, row, 2, cr.PercentajeOfViewsUsingTemplate.ToString());
            SetCell(ws, row, 3, sheetName);
            row++;

            SetCell(ws, row, 0, "Checks sum up");
            SetCell(ws, row, 1, "WarningsOnThisFile");
            SetCell(ws, row, 2, data.Warnings.Count().ToString());
            SetCell(ws, row, 3, sheetName);
            row++;

            SetCell(ws, row, 0, "Checks sum up");
            SetCell(ws, row, 1, "MonitoringOnThisFile");
            SetCell(ws, row, 2, data.MonitoringElements.Count().ToString());
            SetCell(ws, row, 3, sheetName);
            row++;

            SetCell(ws, row, 1, "Element Count");
            SetCell(ws, row, 2, data.ElementCount.ToString());
            row++;


            SetCell(ws, row, 1, DetectiveHelpers.CheckVisibleName(nameof(cr.AreTextNotesTypesCompliant)));
            SetCell(ws, row, 2, DetectiveHelpers.FromBoolToPass(cr.AreTextNotesTypesCompliant));
            row++;
            SetCell(ws, row, 1, DetectiveHelpers.CheckVisibleName(nameof(cr.AreDimensionsTypesCompliant)));
            SetCell(ws, row, 2, DetectiveHelpers.FromBoolToPass(cr.AreDimensionsTypesCompliant));
            row++;
            SetCell(ws, row, 1, DetectiveHelpers.CheckVisibleName(nameof(cr.IsTheAnnotationContentLoaded)));
            SetCell(ws, row, 2, DetectiveHelpers.FromBoolToPass(cr.IsTheAnnotationContentLoaded));
            row++;
            SetCell(ws, row, 1, DetectiveHelpers.CheckVisibleName(nameof(cr.AreLinePatternsCompliant)));
            SetCell(ws, row, 2, DetectiveHelpers.FromBoolToPass(cr.AreLinePatternsCompliant));
            row++;
            SetCell(ws, row, 1, DetectiveHelpers.CheckVisibleName(nameof(cr.AreLineStylesCompliant)));
            SetCell(ws, row, 2, DetectiveHelpers.FromBoolToPass(cr.AreLineStylesCompliant));
            row++;
            SetCell(ws, row, 1, DetectiveHelpers.CheckVisibleName(nameof(cr.AreFillRegionTypesCompliant)));
            SetCell(ws, row, 2, DetectiveHelpers.FromBoolToPass(cr.AreFillRegionTypesCompliant));
            row++;
            SetCell(ws, row, 1, DetectiveHelpers.CheckVisibleName(nameof(cr.AreFillPatternsTypesCompliant)));
            SetCell(ws, row, 2, DetectiveHelpers.FromBoolToPass(cr.AreFillPatternsTypesCompliant));
            row++;
            SetCell(ws, row, 1, DetectiveHelpers.CheckVisibleName(nameof(cr.ImagesCheckResult)));
            SetCell(ws, row, 2, DetectiveHelpers.FromBoolToPass(cr.ImagesCheckResult));
            row++;
            SetCell(ws, row, 1, DetectiveHelpers.CheckVisibleName(nameof(cr.SkpCheckResult)));
            SetCell(ws, row, 2, DetectiveHelpers.FromBoolToPass(cr.SkpCheckResult));
            row++;
            SetCell(ws, row, 1, DetectiveHelpers.CheckVisibleName(nameof(cr.AllGenericModelsAreCompliant)));
            SetCell(ws, row, 2, DetectiveHelpers.FromBoolToPass(cr.AllGenericModelsAreCompliant));
            row++;

            SetCell(ws, row, 1, DetectiveHelpers.CheckVisibleName(nameof(cr.AreModelGroupsCompliant)));
            SetCell(ws, row, 2, DetectiveHelpers.FromBoolToPass(cr.AreModelGroupsCompliant));
            row++;

            SetCell(ws, row, 1, DetectiveHelpers.CheckVisibleName(nameof(cr.AreDetailGroupsCompliant)));
            SetCell(ws, row, 2, DetectiveHelpers.FromBoolToPass(cr.AreDetailGroupsCompliant));
            row++;

            SetCell(ws, row, 1, DetectiveHelpers.CheckVisibleName(nameof(cr.HasNoDuplicatedElements)));
            SetCell(ws, row, 2, DetectiveHelpers.FromBoolToPass(cr.HasNoDuplicatedElements));
            row++;

            SetCell(ws, row, 1, DetectiveHelpers.CheckVisibleName(nameof(cr.HasNoMirroredElements)));
            SetCell(ws, row, 2, DetectiveHelpers.FromBoolToPass(cr.HasNoMirroredElements));
            row++;

            SetCell(ws, row, 1, "Amount of non complaint families");
            SetCell(ws, row, 2, data.FamiliesTooComplex.Count().ToString());
            SetCell(ws, row, 3, data.FileName);
            row++;

            SetCell(ws, row, 1, "Non Compliant WS");
            SetCell(ws, row, 2, data.NonCompliantWorksets.Count().ToString());
            SetCell(ws, row, 3, data.FileName);
            row++;

            SetCell(ws, row, 1, "Views Without Template");
            var viewsWithoutTemplate = data.ViewsWithoutTemplate.Count();
            SetCell(ws, row, 2, viewsWithoutTemplate.ToString());
            SetCell(ws, row, 3, data.FileName);
            row++;

            #endregion General Checks sumups
            
            BL.Logger.Debug("Step-20: Finished writing information to excel");
        }

        private static void SetCell(IXLWorksheet ws, int row, int col, string? value)
        {
            ws.Cell(row + 1, col + 1).Value = value ?? "Null";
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

        private static string GetFailingElementsAsString(FailureMessage item)
        {
            string s = string.Empty;

            var failingElements = item.GetFailingElements();

            foreach (var failingElement in failingElements)
            { s += failingElement.ToString() + ", "; }
            return s;
        }

        private static List<string> GetFailingCategories(FailureMessage item)
        {
            List<string> result = new List<string>();
            var failingElements = item.GetFailingElements();

            if (failingElements == null || failingElements.Count() == 0)
            {
                result.Add("Generic");
                return result;
            }

            foreach (var failingElement in failingElements)
            {
                var elem = BackGroundLayer.CurrentDoc.GetElement(failingElement);
                if (elem != null && elem.Category != null && elem.Category.Name != null)
                {
                    result.Add(elem.Category.Name);
                }
            }

            return result;
        }
    }
}
