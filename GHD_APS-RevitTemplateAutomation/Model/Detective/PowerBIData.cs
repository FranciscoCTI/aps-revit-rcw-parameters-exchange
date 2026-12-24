using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Mechanical;
using Autodesk.Revit.UI;
using EnumsNET;
using GHD_RevitTemplateAutomation.RevitShared.Helpers;
using GHD_RevitTemplateAutomation.RevitShared.Models.Detective;
using MathNet.Numerics;
using NPOI.HPSF;
using NPOI.SS.UserModel;
using NPOI.XSSF.UserModel;
using Org.BouncyCastle.Asn1.Cms;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Windows.Shapes;
using static GHD_RevitTemplateAutomation.Helpers.Enums;

namespace GHD_RevitTemplateAutomation.RevitShared.Models.Detective
{
    public class PowerBIData
    {
        #region Properties
        public string ACCProjectName { get; set; }
        public string ACCProjectNumber { get; set; }
        public string LocalProjectName { get; set; }
        public string LocalProjectNumber { get; set; }

        public ArchitecturalData ArchitecturalData { get; set; } = new ArchitecturalData();

        public string FileName { get; set; }

        public ProjectLocationData PBPLocationData { get; set; }
        public ProjectLocationData SurveyLocationData { get; set; }

        public List<FailureMessage> Warnings { get; set; }

        public List<Element> DoubleCounting { get; set; }

        public List<Element> Mirrored { get; set; }

        public List<View> SheetViewsNotOnSheets { get; set; }
        public List<View> WorkViewsOnSheets { get; set; }
        public List<MonitoringElementData> MonitoringElements { get; set; }
        public List<(PointCloudInstance inst, PointCloudType type, string path)> PointClouds { get; set; }
        public double Filesize { get; internal set; }

        public int ElementCount { get; internal set; }

        #region LinkedElements
        public List<RevitModelData> LinkedModels { get; set; }
        public List<CadFileInfo> LinkedCADFiles { get; set; }
        public List<ImageInformation> Images { get; set; }
        public List<SkpInformation> SkpElements { get; set; }
        #endregion

        #region Levels
        public List<string> CompliantLevels { get; set; }
        public List<string> NotCompliantLevels { get; set; }

        public List<string> CurrentLevels { get; set; }

        public List<string> MissingLevels { get; set; }

        public List<LevelInstanceRowData> CurrentLevelInstances { get; set; }
        public List<string> CompliantLevelInstances { get; set; }
        public List<LevelInstanceRowData> NotCompliantLevelInstances { get; set; }

        public List<string> MissingLevelInstances { get; set; }
        #endregion

        #region Grids
        public List<string> CompliantGrids { get; set; }
        public List<string> NotCompliantGrids { get; set; }

        public List<string> CurrentGrids { get; set; }

        public List<string> MissingGrids { get; set; }

        public List<GridInstanceRowData> CurrentGridsInstances { get; set; }
        public List<string> CompliantGridInstances { get; set; }
        public List<GridInstanceRowData> NotCompliantGridInstances { get; set; }

        public List<string> MissingGridInstances { get; set; }
        #endregion

        #region Worksets
        public List<Workset> CurrentWorksets { get; set; }
        public List<string> CompliantWorksets { get; set; }
        public List<string> NonCompliantWorksets { get; set; }
        public List<string> MissingWorksets { get; set; }
        #endregion

        #region TextStyles
        public List<TextStyleRowData> CurrentTextTypes = new List<TextStyleRowData>();
        public List<TextStyleRowData> ExcelTextTypes { get; internal set; }
        public List<TextNoteType> TextTypes { get; internal set; }
        public List<TextStyleRowData> CompliantTextTypes { get; internal set; }
        public List<TextStyleRowData> NotCompliantTextTypes { get; internal set; }

        public List<TextStyleRowData> MissingTextTypes { get; internal set; }
        #endregion

        #region DimensionStyles
        public List<DimensionType> DimensionStyles { get; internal set; }
        public IEnumerable<DimensionRowData> CurrentDimensionTypes { get; internal set; }
        public List<DimensionRowData> NotCompliantDimensionStyles { get; internal set; }
        public List<DimensionRowData> CompliantDimensionTypes { get; internal set; }
        public List<DimensionRowData> MissingDimensionStyles { get; internal set; }
        #endregion

        #region Content
        public List<SwappingRowData> NotLoadedContent { get; internal set; }

        public List<SwappingRowData> LoadedContent { get; internal set; }
        public List<Family> NotCompliantContent { get; internal set; }
        public List<Family> CompliantContent { get; internal set; }
        public List<ElementType> NotCompliantSystemTypes { get; internal set; }
        public List<ElementType> CompliantSystemTypes { get; internal set; }
        #endregion

        #region LinePatterns
        public List<LinePatternRowData> CurrentLinePatterns { get; set; }
        public List<LinePatternRowData> NotCompliantLinePatterns { get; set; }
        public List<LinePatternRowData> CompliantLinePatterns { get; set; }
        public List<LinePatternRowData> MissingLinePatterns { get; set; }
        #endregion

        #region LineStyles
        public List<LineStyleRowData> CurrentLineStyles { get; set; }
        public List<LineStyleRowData> NotCompliantLineStyle { get; set; }
        public List<LineStyleRowData> CompliantLineStyles { get; set; }
        public List<LineStyleRowData> MissingLineStyles { get; set; }
        #endregion

        #region FillRegions
        public IList<FillRegionRowData> CurrentFilledRegionTypes { get; internal set; }
        public IList<FillRegionRowData> NonCompliantFilledRegionTypes { get; internal set; }
        public List<FillRegionRowData> CompliantFilledRegionTypes { get; internal set; }
        public List<FillRegionRowData> MissingFilledRegionTypes { get; internal set; }
        #endregion

        #region FillPatterns
        public IList<FillPatternRowData> CurrentFillPatternTypes { get; internal set; }

        public List<FillPatternRowData> CompliantFillPatternTypes { get; internal set; }
        public IList<FillPatternRowData> NonCompliantFillPatternTypes { get; internal set; }
        public List<FillPatternRowData> MissingFillPatternTypes { get; internal set; }
        #endregion

        #region ObjectStyles
        internal List<ObjectStyleRowData> CurrentObjectStyles { get; set; }

        internal List<ObjectStyleRowData> MissingObjectStyles { get; set; }

        internal List<ObjectStyleRowData> CompliantObjectStyles { get; set; }

        internal List<ObjectStyleRowData> NonCompliantObjectStyles { get; set; }
        internal List<CategoryCluster> CategoryClusters { get; set; }

        #endregion

        #region Families
        public List<ExternalFamilyData> FamiliesTooComplex { get; internal set; } = new List<ExternalFamilyData>();

        public List<Family> InPlaceFamilies { get; set; }
        #endregion

        public List<GroupData> Groups { get; internal set; }

        public List<Element> NonCompliantGenericModelElements { get; internal set; }

        public List<View> ViewsWithoutTemplate { get; internal set; }

        public Dictionary<Workset, int> ElementsPerWorkset = new Dictionary<Workset, int>();

        string exportingPath = @"C:\Users\fcontreras3\OneDrive - GHD\ET -  Canada Central(Ontario) - BIM - PowerBI_Dashboards\Data\";

        string exportingPathNew = "C:\\Users\\fcontreras3\\OneDrive - GHD\\ET -  Canada Central(Ontario) - BIM - PowerBI_Dashboards\\Data\\";

        string exportingPath1 = @"C:\Users\fcontreras3\OneDrive - GHD\Desktop\Francisco\";

        string exportingPath2 = @"C:\Users\fcontreras3\OneDrive - GHD\ET-NA-DDTS - Americas - Documents\Project Health Check\Revit\12733871-Diagnostic Imaging T24\";

        string exportingPath3 = @"C:\Users\fcontreras3\OneDrive - GHD\ET -  Canada Central (Ontario) - BIM - PowerBI_Dashboards\Data\";

        string desktopFolder = $@"{Environment.GetFolderPath(Environment.SpecialFolder.Desktop)}\";

        public PagePointStore PointStore;

        #endregion Properties   
        public PowerBIData()
        {
            LinkedModels = new List<RevitModelData>();
            LinkedCADFiles = new List<CadFileInfo>();
            Warnings = new List<FailureMessage>();
            InPlaceFamilies = new List<Family>();
            SheetViewsNotOnSheets = new List<View>();
            CompliantLevels = new List<string>();
            NotCompliantLevels = new List<string>();
            CompliantLevelInstances = new List<string>();
            NotCompliantLevelInstances = new List<LevelInstanceRowData>();
            CurrentGrids = new List<string>();
            CompliantGrids = new List<string>();
            NotCompliantGrids = new List<string>();
            NotCompliantGridInstances = new List<GridInstanceRowData>();
            CompliantGridInstances = new List<string>();
            MissingGridInstances = new List<string>();
            NonCompliantWorksets = new List<string>();
            CompliantWorksets = new List<string>();
            MissingWorksets = new List<string>();
            MonitoringElements = new List<MonitoringElementData>();
            NotLoadedContent = new List<SwappingRowData>();
            LoadedContent = new List<SwappingRowData>();
            NotCompliantContent = new List<Family>();
            NotCompliantSystemTypes = new List<ElementType>();
            Mirrored = new List<Element>();
            NonCompliantObjectStyles = new List<ObjectStyleRowData>();
            CompliantContent = new List<Family>();
            CompliantSystemTypes = new List<ElementType>();

            var nameData = DetectiveHelpers.GetProjectNameAndNumber();
            LocalProjectName = nameData.Item1;
            LocalProjectNumber = nameData.Item2;
        }

        internal void ExportToExcel(HierarchyNode rootNode)
        {
            CheckResults cr = BackGroundLayer.CurrentCheckResults;

            IWorkbook wb;

            string sheetName = BackGroundLayer.DisciplinesToUse.First().ToString();

            string safeFileName = LocalProjectNumber.Replace("%", "pct");

            string exportingPathWithProject = BackGroundLayer.OutputFolder + "GHD_PBI_DataFor_" + safeFileName + ".xlsx";

            if (!File.Exists(exportingPathWithProject))
            {
                wb = new XSSFWorkbook();

                try
                {
                    using (var fs = new FileStream(exportingPathWithProject, FileMode.Create, FileAccess.Write))
                    {
                        wb.Write(fs);
                    }
                }
                catch (Exception)
                {

                }

            }
            else
            {
                using (var fs = new FileStream(exportingPathWithProject, FileMode.Open, FileAccess.Read))
                {
                    wb = new XSSFWorkbook(fs);
                }
            }

            ISheet ws = wb.GetSheet(sheetName) ?? wb.CreateSheet(sheetName);

            ClearSheetValues(ws);

            #region General checks 
            int row = 0;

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

            SetCell(ws, row, 1, nameof(FileName));
            SetCell(ws, row, 2, FileName);
            SetCell(ws, row, 3, FileName.Length.ToString());
            row++;

            SetCell(ws, row, 1, nameof(ACCProjectName));
            SetCell(ws, row, 2, ACCProjectName);
            SetCell(ws, row, 3, ACCProjectName.Length.ToString());
            row++;

            SetCell(ws, row, 1, nameof(LocalProjectName));
            SetCell(ws, row, 2, LocalProjectName);
            row++;

            SetCell(ws, row, 1, nameof(ACCProjectNumber));
            SetCell(ws, row, 2, ACCProjectNumber);
            row++;

            SetCell(ws, row, 1, nameof(LocalProjectNumber));
            SetCell(ws, row, 2, LocalProjectNumber);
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
            SetCell(ws, row, 2, BackGroundLayer.UnitSystemOfThisFile.ToString());
            row++;

            #endregion Project identification    

            #region Linked elements
            foreach (var item in LinkedModels)
            {
                SetCell(ws, row, 1, "Linked Revit Model");
                SetCell(ws, row, 2, item.Name);
                SetCell(ws, row, 3, item.Path);
                row++;

            }

            foreach (var item in LinkedCADFiles)
            {
                SetCell(ws, row, 1, "Linked CAD file");
                SetCell(ws, row, 2, item.Name);
                SetCell(ws, row, 3, item.Path);
                row++;
            }

            SetCell(ws, row, 0, "Imported Images");
            foreach (var im in Images)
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
            foreach (var skp in SkpElements.OrderBy(x => x.IsLink))
            {
                SetCell(ws, row, 1, "Skp element");
                SetCell(ws, row, 2, skp.Name);
                SetCell(ws, row, 3, skp.IsLink.ToString());
                row++;
            }

            SetCell(ws, row, 0, "Point Clouds:");
            row++;

            foreach ((PointCloudInstance inst, PointCloudType type, string path) item in PointClouds)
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

            SetCell(ws, row, 1, "PBP" + nameof(PBPLocationData.EastWest));
            SetCell(ws, row, 2, PBPLocationData.EastWest.ToString());
            row++;

            SetCell(ws, row, 1, "PBP" + nameof(PBPLocationData.NorthSouth));
            SetCell(ws, row, 2, PBPLocationData.NorthSouth.ToString());
            row++;

            SetCell(ws, row, 1, "PBP" + nameof(PBPLocationData.Elevation));
            SetCell(ws, row, 2, PBPLocationData.Elevation.ToString());
            row++;

            SetCell(ws, row, 1, "PBP" + nameof(PBPLocationData.AngleToTN));
            SetCell(ws, row, 2, PBPLocationData.AngleToTN.ToString());
            row++;

            SetCell(ws, row, 0, "Survey Point Location Data");
            row++;

            SetCell(ws, row, 1, "Survey" + nameof(SurveyLocationData.EastWest));
            SetCell(ws, row, 2, SurveyLocationData.EastWest.ToString());
            row++;

            SetCell(ws, row, 1, "Survey" + nameof(SurveyLocationData.NorthSouth));
            SetCell(ws, row, 2, SurveyLocationData.NorthSouth.ToString());
            row++;

            SetCell(ws, row, 1, "Survey" + nameof(SurveyLocationData.Elevation));
            SetCell(ws, row, 2, SurveyLocationData.Elevation.ToString());
            row++;
            #endregion location Data

            #region Warnings
            SetCell(ws, row, 0, "Warnings");
            row++;

            foreach (var item in Warnings)
            {
                try
                {
                    SetCell(ws, row, 1, "Warning");

                    string mess = item.GetDescriptionText();
                    SetCell(ws, row, 2, mess);

                    string severity = item.GetSeverity().ToString();
                    SetCell(ws, row, 3, severity);

                    string failingElements = GetFailingElementsAsString(item);

                    List<string> failingCategories = GetFailingCategories(item);

                    var mainCat = failingCategories.GroupBy(x => x).ToList().OrderBy(y => y.Count()).ToList().Last().Key;

                    SetCell(ws, row, 4, failingElements);
                    SetCell(ws, row, 5, mainCat);
                    SetCell(ws, row, 6, sheetName);
                    row++;
                }
                catch (Exception e)
                {
                    Debug.WriteLine(e.Message);
                    Debug.WriteLine(e.InnerException);
                    Debug.WriteLine(item.GetDescriptionText());
                }
            }

            row++;
            #endregion Warnings

            #region Double Counting
            //
            SetCell(ws, row, 0, "Double Counting Elements");
            row++;

            foreach (var item in DoubleCounting)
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

            foreach (var item in SheetViewsNotOnSheets)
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

            foreach (var item in WorkViewsOnSheets)
            {
                SetCell(ws, row, 1, "Work View On Sheet");

                string mess = item.ViewType.GetName() + " - " + item.Name;
                SetCell(ws, row, 2, mess);
                SetCell(ws, row, 3, sheetName);
                row++;
            }

            foreach (var item in ViewsWithoutTemplate)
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

            foreach (var item in CurrentLevelInstances)
            {
                SetCell(ws, row, 1, "Current Level");
                SetCell(ws, row, 2, item.GetName());
                row++;
            }

            foreach (var item in MissingLevelInstances)
            {
                SetCell(ws, row, 1, "Missing Level");
                SetCell(ws, row, 2, item);
                row++;
            }

            foreach (var item in NotCompliantLevelInstances)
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

            foreach (var item in CurrentGridsInstances)
            {
                SetCell(ws, row, 1, "Current Grid");
                SetCell(ws, row, 2, item.GetName());
                row++;
            }

            foreach (var item in MissingGridInstances)
            {
                SetCell(ws, row, 1, "Missing Grid");
                SetCell(ws, row, 2, item);
                row++;
            }

            foreach (var item in NotCompliantGridInstances)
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

            foreach (var item in ElementsPerWorkset)
            {
                SetCell(ws, row, 1, "Current Workset");

                string mess = item.Key.Name;
                SetCell(ws, row, 2, mess);
                SetCell(ws, row, 3, item.Value.ToString());
                row++;
            }

            foreach (var item in NonCompliantWorksets)
            {
                SetCell(ws, row, 1, "Non Compliant Workset");

                string mess = item;
                SetCell(ws, row, 2, mess);
                row++;
            }
            foreach (var item in MissingWorksets)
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

            foreach (var item in MonitoringElements)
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

            foreach (var item in Mirrored)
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

            foreach (var item in FamiliesTooComplex)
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
            foreach (var nl in NotLoadedContent)
            {
                SetCell(ws, row, 1, "NotLoadedContent");
                SetCell(ws, row, 2, nl.NewFamilyName);
                SetCell(ws, row, 3, Helpers.StringHelpers.GetPrefix(nl.NewFamilyName));
                row++;
            }

            SetCell(ws, row, 0, "Not Compliant Content");
            foreach (var nl in NotCompliantContent)
            {
                SetCell(ws, row, 1, "NotCompliantContent");
                SetCell(ws, row, 2, nl.Name);
                SetCell(ws, row, 3, nl.Category != null ? nl.Category.Name : nl.FamilyCategory.Name);
                SetCell(ws, row, 4, ContentType.ExternalFamily.ToString());
                row++;
            }

            SetCell(ws, row, 0, "Not Compliant System Types");
            foreach (var nl in NotCompliantSystemTypes)
            {
                SetCell(ws, row, 1, "NotCompliantContent");
                SetCell(ws, row, 2, nl.Name);
                SetCell(ws, row, 3, nl.Category != null ? nl.Category.Name : "None");
                SetCell(ws, row, 4, "SystemType");
                row++;
            }

            SetCell(ws, row, 0, "Non complaint Generic Models");
            foreach (var gen in NonCompliantGenericModelElements)
            {
                SetCell(ws, row, 1, "GenericModel");
                SetCell(ws, row, 2, gen.Name);
                string inPlace = (gen as FamilyInstance).Symbol.Family.IsInPlace ? "In-PlaceComponent" : "LoadableComponent";
                SetCell(ws, row, 3, inPlace);
                row++;
            }

            SetCell(ws, row, 0, "In-Place Families");
            row++;

            foreach (var item in InPlaceFamilies)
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
            foreach (var nc in CurrentTextTypes)
            {
                SetCell(ws, row, 1, "CurrentTextType");
                SetCell(ws, row, 2, nc.GetName());
                SetCell(ws, row, 3, nc.WrongInput);
                row++;
            }

            SetCell(ws, row, 0, "NotCompliantTextType");
            foreach (var nc in NotCompliantTextTypes)
            {
                SetCell(ws, row, 1, "NotCompliantTextType");
                SetCell(ws, row, 2, nc.GetName());
                SetCell(ws, row, 3, nc.WrongInput);
                SetCell(ws, row, 4, "TextStyle");
                row++;
            }

            SetCell(ws, row, 0, "MissingTextType");
            foreach (var mts in MissingTextTypes)
            {
                SetCell(ws, row, 1, "MissingTextType");
                SetCell(ws, row, 2, mts.GetName());
                row++;
            }
            row++;
            #endregion TextTypes

            #region DimensionTypes
            SetCell(ws, row, 0, "CurrentDimensionTypes");
            foreach (var cd in DimensionStyles)
            {
                SetCell(ws, row, 1, "CurrentDimensionType");
                SetCell(ws, row, 2, cd.Name);
                SetCell(ws, row, 3, cd.StyleType.ToString());
                row++;
            }

            SetCell(ws, row, 0, "Not compliant dimension types");
            foreach (var nc in NotCompliantDimensionStyles)
            {
                SetCell(ws, row, 1, "NotCompliantDimensionStyles");
                SetCell(ws, row, 2, nc.GetName());
                SetCell(ws, row, 3, nc.WrongInput);
                SetCell(ws, row, 4, nc.DimensionType.ToString());
                row++;
            }

            SetCell(ws, row, 0, "MissingDimensionStyles");
            foreach (var mts in MissingDimensionStyles)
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
            foreach (var nclp in CurrentLinePatterns)
            {
                SetCell(ws, row, 1, "CurrentLinePatterns");
                SetCell(ws, row, 2, nclp.GetName());
                row++;
            }

            SetCell(ws, row, 0, "Line patterns Not compliant");
            foreach (var nclp in NotCompliantLinePatterns)
            {
                SetCell(ws, row, 1, "NotCompliantLinePatterns");
                SetCell(ws, row, 2, nclp.GetName());
                SetCell(ws, row, 3, nclp.WrongInput);
                SetCell(ws, row, 4, "Line Patterns");
                row++;
            }

            SetCell(ws, row, 0, "Line patterns missing");
            foreach (var mlp in MissingLinePatterns)
            {
                SetCell(ws, row, 1, "MissingLinePatterns");
                SetCell(ws, row, 2, mlp.GetName());
                row++;
            }

            SetCell(ws, row, 0, "Current Line styles");
            foreach (var nclp in CurrentLineStyles)
            {
                SetCell(ws, row, 1, "CurrentLineStyles");
                SetCell(ws, row, 2, nclp.GetName());
                row++;
            }

            SetCell(ws, row, 0, "Not compliant Line styles");
            foreach (var nclp in NotCompliantLineStyle)
            {
                SetCell(ws, row, 1, "NotCompliantLineStyles");
                SetCell(ws, row, 2, nclp.GetName());
                SetCell(ws, row, 3, nclp.WrongInput);
                SetCell(ws, row, 4, "Line Style");
                row++;
            }

            SetCell(ws, row, 0, "Line styles missing");
            foreach (var mlp in MissingLineStyles)
            {
                SetCell(ws, row, 1, "MissingLineStyles");
                SetCell(ws, row, 2, mlp.GetName());
                row++;
            }
            row++;
            #endregion Lines patterns and styles

            #region Fill Patterns and Regions
            SetCell(ws, row, 0, "Current Fill Region Types");
            foreach (var frt in CurrentFilledRegionTypes)
            {
                SetCell(ws, row, 1, "FillRegionType");
                SetCell(ws, row, 2, frt.GetName());
                row++;
            }

            SetCell(ws, row, 0, "Non compliant Fill Region Type");
            foreach (var ncfrt in NonCompliantFilledRegionTypes)
            {
                SetCell(ws, row, 1, "NonCompliantFillRegionType");
                SetCell(ws, row, 2, ncfrt.GetName());
                SetCell(ws, row, 3, ncfrt.WrongInput);
                SetCell(ws, row, 4, "Fill Region Type");
                row++;
            }

            SetCell(ws, row, 0, "Missing Fill Region Type");
            foreach (var mfrt in MissingFilledRegionTypes)
            {
                SetCell(ws, row, 1, "MissingFillRegionType");
                SetCell(ws, row, 2, mfrt.GetName());
                row++;
            }

            SetCell(ws, row, 0, "Current Fill Pattern Types");
            foreach (var fpt in CurrentFillPatternTypes)
            {
                SetCell(ws, row, 1, "FillPatternType");
                SetCell(ws, row, 2, fpt.GetName());
                row++;
            }

            SetCell(ws, row, 0, "Non Compliant Fill Pattern Type");
            foreach (var ncfpt in NonCompliantFillPatternTypes)
            {
                SetCell(ws, row, 1, "NonCompliantFillPatternType");
                SetCell(ws, row, 2, ncfpt.GetName());
                SetCell(ws, row, 3, ncfpt.WrongInput);
                SetCell(ws, row, 4, "Fill Pattern Type");
                row++;
            }

            SetCell(ws, row, 0, "Missing Fill Pattern Type");
            foreach (var mfpt in MissingFillPatternTypes)
            {
                SetCell(ws, row, 1, "MissingFillPatternType");
                SetCell(ws, row, 2, mfpt.GetName());
                row++;
            }
            row++;
            #endregion Fill Patterns and Regions

            #region Groups
            SetCell(ws, row, 0, "Groups");
            foreach (var gr in Groups.OrderBy(x => x.GroupType))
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
            SetCell(ws, row, 0, "Object styles Data:");

            foreach (var item in CurrentObjectStyles)
            {
                SetCell(ws, row, 1, "Current Object Style");
                SetCell(ws, row, 2, item.Parent);
                SetCell(ws, row, 3, item.Subcategory);
                row++;
            }

            foreach (var item in MissingObjectStyles)
            {
                SetCell(ws, row, 1, "Missing Object Style");
                SetCell(ws, row, 2, item.Parent);
                SetCell(ws, row, 3, item.Subcategory);
                row++;
            }

            foreach (var item in NonCompliantObjectStyles)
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

            row++;
            SetCell(ws, row, 0, "Checks sum up");
            SetCell(ws, row, 1, "File Size");
            SetCell(ws, row, 2, Filesize.ToString());
            SetCell(ws, row, 3, sheetName);
            row++;

            SetCell(ws, row, 0, "Checks sum up");
            SetCell(ws, row, 1, DetectiveHelpers.CheckVisibleName(nameof(cr.ProjectNameIsConsistent)));
            SetCell(ws, row, 2, DetectiveHelpers.FromBoolToPass(cr.ProjectNameIsConsistent));
            SetCell(ws, row, 3, FileName);
            row++;

            SetCell(ws, row, 0, "Checks sum up");
            SetCell(ws, row, 1, DetectiveHelpers.CheckVisibleName(nameof(cr.ProjectNumberIsConsistent)));
            SetCell(ws, row, 2, DetectiveHelpers.FromBoolToPass(cr.ProjectNumberIsConsistent));
            SetCell(ws, row, 3, FileName);
            row++;

            SetCell(ws, row, 0, "Checks sum up");
            SetCell(ws, row, 1, DetectiveHelpers.CheckVisibleName(nameof(cr.HasNoErrorsOrWarnings)));
            SetCell(ws, row, 2, DetectiveHelpers.FromBoolToPass(cr.HasNoErrorsOrWarnings));
            SetCell(ws, row, 3, FileName);
            row++;

            SetCell(ws, row, 0, "Checks sum up");
            SetCell(ws, row, 1, DetectiveHelpers.CheckVisibleName(nameof(cr.LevelsComplyWithStandard)));
            SetCell(ws, row, 2, DetectiveHelpers.FromBoolToPass(cr.LevelsComplyWithStandard));
            SetCell(ws, row, 3, FileName);
            row++;

            SetCell(ws, row, 0, "Checks sum up");
            SetCell(ws, row, 1, DetectiveHelpers.CheckVisibleName(nameof(cr.HasNoInPlaceFamilies)));
            SetCell(ws, row, 2, DetectiveHelpers.FromBoolToPass(cr.HasNoInPlaceFamilies));
            SetCell(ws, row, 3, FileName);
            row++;

            SetCell(ws, row, 0, "Checks sum up");
            SetCell(ws, row, 1, DetectiveHelpers.CheckVisibleName(nameof(cr.BPBCoordinatesAreSet)));
            SetCell(ws, row, 2, DetectiveHelpers.FromBoolToPass(cr.BPBCoordinatesAreSet));
            SetCell(ws, row, 3, FileName);
            row++;

            SetCell(ws, row, 0, "Checks sum up");
            SetCell(ws, row, 1, DetectiveHelpers.CheckVisibleName(nameof(cr.SurveyCoordinatesAreSet)));
            SetCell(ws, row, 2, DetectiveHelpers.FromBoolToPass(cr.SurveyCoordinatesAreSet));
            SetCell(ws, row, 3, FileName);
            row++;

            SetCell(ws, row, 0, "Checks sum up");
            SetCell(ws, row, 1, DetectiveHelpers.CheckVisibleName(nameof(cr.PointCloudsAreInTheCorrectWS)));
            SetCell(ws, row, 2, DetectiveHelpers.FromBoolToPass(cr.PointCloudsAreInTheCorrectWS));
            SetCell(ws, row, 3, FileName);
            row++;

            SetCell(ws, row, 0, "Checks sum up");
            SetCell(ws, row, 1, DetectiveHelpers.CheckVisibleName(nameof(cr.RevitLinksCheck)));
            SetCell(ws, row, 2, DetectiveHelpers.FromBoolToPass(cr.RevitLinksCheck));
            SetCell(ws, row, 3, FileName);
            row++;

            SetCell(ws, row, 0, "Checks sum up");
            SetCell(ws, row, 1, DetectiveHelpers.CheckVisibleName(nameof(cr.AllSheetViewsAreOnSheets)));
            SetCell(ws, row, 2, DetectiveHelpers.FromBoolToPass(cr.AllSheetViewsAreOnSheets));
            SetCell(ws, row, 3, FileName);
            row++;

            SetCell(ws, row, 0, "Checks sum up");
            SetCell(ws, row, 1, DetectiveHelpers.CheckVisibleName(nameof(cr.ThereAreNoWorkViewsOnSheets)));
            SetCell(ws, row, 2, DetectiveHelpers.FromBoolToPass(cr.ThereAreNoWorkViewsOnSheets));
            SetCell(ws, row, 3, FileName);
            row++;

            SetCell(ws, row, 0, "Checks sum up");
            SetCell(ws, row, 1, DetectiveHelpers.CheckVisibleName(nameof(cr.AreWorksetsCompliantWithStandard)));
            SetCell(ws, row, 2, DetectiveHelpers.FromBoolToPass(cr.AreWorksetsCompliantWithStandard));
            SetCell(ws, row, 3, FileName);
            row++;

            SetCell(ws, row, 0, "Checks sum up");
            SetCell(ws, row, 1, DetectiveHelpers.CheckVisibleName(nameof(cr.ThereAreNoMissingWorksets)));
            SetCell(ws, row, 2, DetectiveHelpers.FromBoolToPass(cr.ThereAreNoMissingWorksets));
            SetCell(ws, row, 3, FileName);
            row++;

            SetCell(ws, row, 0, "Checks sum up");
            SetCell(ws, row, 1, DetectiveHelpers.CheckVisibleName(nameof(cr.AreThereElementsBeingMonitored)));
            SetCell(ws, row, 2, DetectiveHelpers.FromBoolToPass(cr.AreThereElementsBeingMonitored));
            SetCell(ws, row, 3, FileName);
            row++;

            SetCell(ws, row, 0, "Checks sum up");
            SetCell(ws, row, 1, DetectiveHelpers.CheckVisibleName(nameof(cr.IsViewBrowserOrganizationCompliant)));
            SetCell(ws, row, 2, DetectiveHelpers.FromBoolToPass(cr.IsViewBrowserOrganizationCompliant));
            SetCell(ws, row, 3, FileName);
            row++;

            SetCell(ws, row, 0, "Checks sum up");
            SetCell(ws, row, 1, DetectiveHelpers.CheckVisibleName(nameof(cr.IsSheetBrowserOrganizationCompliant)));
            SetCell(ws, row, 2, DetectiveHelpers.FromBoolToPass(cr.IsSheetBrowserOrganizationCompliant));
            SetCell(ws, row, 3, FileName);
            row++;

            SetCell(ws, row, 0, "Checks sum up");
            SetCell(ws, row, 1, DetectiveHelpers.CheckVisibleName(nameof(cr.IsScheduleBrowserOrganizationCompliant)));
            SetCell(ws, row, 2, DetectiveHelpers.FromBoolToPass(cr.IsScheduleBrowserOrganizationCompliant));
            SetCell(ws, row, 3, FileName);
            row++;

            SetCell(ws, row, 0, "Checks sum up");
            SetCell(ws, row, 1, DetectiveHelpers.CheckVisibleName(nameof(cr.DWGPass)));
            SetCell(ws, row, 2, DetectiveHelpers.FromBoolToPass(cr.DWGPass));
            SetCell(ws, row, 3, FileName);
            row++;

            SetCell(ws, row, 0, "Checks sum up");
            SetCell(ws, row, 1, DetectiveHelpers.CheckVisibleName(nameof(cr.FamiliesNotTooComplex)));
            SetCell(ws, row, 2, DetectiveHelpers.FromBoolToPass(cr.FamiliesNotTooComplex));
            SetCell(ws, row, 3, FileName);
            row++;

            SetCell(ws, row, 0, "Checks sum up");
            SetCell(ws, row, 1, "TooBigFamiliesCheck");
            SetCell(ws, row, 2, FamiliesTooComplex.Count().ToString());
            SetCell(ws, row, 3, sheetName);
            row++;

            SetCell(ws, row, 0, "Checks sum up");
            SetCell(ws, row, 1, DetectiveHelpers.CheckVisibleName("AllOverlaysCheck"));
            var allRevitLinksOverlays = DetectiveHelpers.FromBoolToPass(LinkedModels.All(x => x.IsOverlay));
            SetCell(ws, row, 2, allRevitLinksOverlays.ToString());
            SetCell(ws, row, 3, FileName);
            row++;

            SetCell(ws, row, 0, "Checks sum up");
            SetCell(ws, row, 1, "NonCompliantObjectStylesCheck");
            SetCell(ws, row, 2, NonCompliantObjectStyles.Count().ToString());
            SetCell(ws, row, 3, sheetName);
            row++;

            SetCell(ws, row, 0, "Checks sum up");
            SetCell(ws, row, 1, "ViewsUsingTemplateCheck");
            SetCell(ws, row, 2, cr.PercentajeOfViewsUsingTemplate.ToString());
            SetCell(ws, row, 3, sheetName);
            row++;

            SetCell(ws, row, 0, "Checks sum up");
            SetCell(ws, row, 1, "WarningsOnThisFile");
            SetCell(ws, row, 2, Warnings.Count().ToString());
            SetCell(ws, row, 3, sheetName);
            row++;

            SetCell(ws, row, 0, "Checks sum up");
            SetCell(ws, row, 1, "MonitoringOnThisFile");
            SetCell(ws, row, 2, MonitoringElements.Count().ToString());
            SetCell(ws, row, 3, sheetName);
            row++;

            SetCell(ws, row, 1, "Element Count");
            SetCell(ws, row, 2, ElementCount.ToString());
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
            SetCell(ws, row, 2, FamiliesTooComplex.Count().ToString());
            SetCell(ws, row, 3, FileName);
            row++;

            SetCell(ws, row, 1, "Non Compliant WS");
            SetCell(ws, row, 2, NonCompliantWorksets.Count().ToString());
            SetCell(ws, row, 3, FileName);
            row++;

            SetCell(ws, row, 1, "Views Without Template");
            var viewsWithoutTemplate = ViewsWithoutTemplate.Count();
            SetCell(ws, row, 2, viewsWithoutTemplate.ToString());
            SetCell(ws, row, 3, FileName);
            row++;

            #endregion General Checks sumups

            #endregion

            #region Architectural checks
            row++;
            SetCell(ws, row, 0, "Room Information");
            row++;

            SetCell(ws, row, 1, "Area-Volume setting");
            SetCell(ws, row, 2, ArchitecturalData.RoomComputationSetting.ToString());
            row++;

            foreach (var item in ArchitecturalData.Rooms)
            {
                SetCell(ws, row, 1, "Room");
                string mess = item.Name + ": ID = " + item.Id.ToString();
                SetCell(ws, row, 2, mess);
                SetCell(ws, row, 3, item.Number);
                SetCell(ws, row, 4, item.Area.ToString());
                SetCell(ws, row, 5, item.Volume.ToString());
                SetCell(ws, row, 6, item.Level);
                SetCell(ws, row, 7, item.UnboundedHeight.ToString());
                SetCell(ws, row, 8, item.IsPlaced ? "Placed" : "Not Placed");
                SetCell(ws, row, 9, item.IsEnclosed ? "Enclosed" : "Not Encolosed");
                SetCell(ws, row, 10, item.HasBoundedHeight ? "Bounded Height" : "Not Bounded Height");
                row++;
            }

            SetCell(ws, row, 1, "AllRoomsArePlaced");
            SetCell(ws, row, 2, ArchitecturalData.HasUnplacedRooms ? "Fail" : "Pass");
            row++;

            SetCell(ws, row, 1, "AllRoomsAreEnclosed");
            SetCell(ws, row, 2, ArchitecturalData.HasUnenclosedRooms ? "Fail" : "Pass");
            row++;

            SetCell(ws, row, 1, "AllRoomsHaveBoundedHeight");
            SetCell(ws, row, 2, ArchitecturalData.HasRoomsWithUnboundHeight ? "Fail" : "Pass");
            row++;

            #endregion //Architectural checks

            #region Grading

            List<KeyValuePair<AECDiscipline, double>> gradesByDiscipline = getAllGradesByDiscipline(rootNode);

            row++;

            SetCell(ws, row, 0, "ChecksSumUp");
            SetCell(ws, row, 1, "Overall Grade");
            SetCell(ws, row, 2, Math.Round(rootNode.Grade, 0).ToString());
            SetCell(ws, row, 3, sheetName);
            string result = rootNode.Grade >= 99 ? "Pass" : "Fail";
            SetCell(ws, row, 4, result);


            //Grade by page
            foreach (var item in PointStore.PagePointEntries)
            {
                row++;
                SetCell(ws, row, 0, "Partial Grade");
                SetCell(ws, row, 1, item.Discipline.ToString());
                SetCell(ws, row, 2, item.PageType.ToString());
                SetCell(ws, row, 3, item.Compliant.ToString());
                SetCell(ws, row, 4, item.NonCompliant.ToString());
            }
            #endregion

            using (var fsWrite = new FileStream(exportingPathWithProject, FileMode.Create, FileAccess.Write))
            {
                wb.Write(fsWrite);
            }

            BackGroundLayer.PowerBIDataRecord.DataRecord = exportingPathWithProject;
            BackGroundLayer.PowerBIDataRecord.ProjectNumber = ACCProjectNumber;
            BackGroundLayer.PowerBIDataRecord.ProjectName = ACCProjectName;

            ExportPersistentInfo(rootNode, wb, sheetName);

            //ExportPBIParameters();
            
        }

        private void ExportPBIParameters()
        {
            IWorkbook wb;
            ISheet ws;

            var dr = BackGroundLayer.PowerBIDataRecord;

            if (!File.Exists(dr.ExcelFilePath))
            {
                wb = new XSSFWorkbook();

                try
                {
                    using (var fs = new FileStream(dr.ExcelFilePath, FileMode.Create, FileAccess.Write))
                    {
                        wb.Write(fs);
                    }
                }
                catch (Exception)
                {

                }

            }
            else
            {
                using (var fs = new FileStream(dr.ExcelFilePath, FileMode.Open, FileAccess.Read))
                {
                    wb = new XSSFWorkbook(fs);
                    
                }
            }

            var sheetExists = wb.GetSheet("Data") != null;
            ws = wb.GetSheet("Data") ?? wb.CreateSheet("Data");

            //Row
            int rowIndex = ws.LastRowNum + 1;
            IRow row = ws.CreateRow(rowIndex);

            //This file Data
            bool projectExists = false;

            for (int i = ws.FirstRowNum; i <= ws.LastRowNum; i++)
            {
                IRow existingRow = ws.GetRow(i);

                if (existingRow == null)
                    continue;

                ICell cell = existingRow.GetCell(0);

                if (cell == null)
                    continue;

                string existingProjectNumber = cell.ToString().Trim();

                if (existingProjectNumber.Equals(
                    dr.ProjectNumber?.Trim(),
                    StringComparison.OrdinalIgnoreCase))
                {
                    projectExists = true;
                    break;
                }
            }

            // Skip this record
            if (projectExists)
                return;
            row = ws.CreateRow(rowIndex);

            // This file data
            SetCell(ws, rowIndex, 0, dr.ProjectNumber);
            SetCell(ws, rowIndex, 1, dr.ProjectName);
            SetCell(ws, rowIndex, 2, dr.DataRecord);
            SetCell(ws, rowIndex, 3, dr.PersistentRecord);

            using (var fsWrite = new FileStream(dr.ExcelFilePath, FileMode.Create, FileAccess.Write))
            {
                wb.Write(fsWrite);
            }
        }

        private List<string> GetFailingCategories(FailureMessage item)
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

        private List<KeyValuePair<AECDiscipline, double>> getAllGradesByDiscipline(HierarchyNode rootNode)
        {
            List<KeyValuePair<AECDiscipline, double>> result = new List<KeyValuePair<AECDiscipline, double>>();

            List<HierarchyNode> allNodes = new List<HierarchyNode>();

            if (rootNode != null)
            {
                allNodes.AddRange(GetAllNodesOnNode(rootNode));
            }

            var groupedByDiscipline = allNodes.GroupBy(x => x.Discipline);

            foreach (IGrouping<AECDiscipline, HierarchyNode> item in groupedByDiscipline)
            {
                var elements = item.ToList();
                double average = elements.Select(x => x.Grade).Average();

                result.Add(new KeyValuePair<AECDiscipline, double>(item.Key, average));
            }


            return result;
        }

        private List<HierarchyNode> GetAllNodesOnNode(HierarchyNode rootNode)
        {
            List<HierarchyNode> result = new List<HierarchyNode>();

            result.AddRange(rootNode.Children);

            foreach (var item in rootNode.Children)
            {
                var nodesOnSubNode = GetAllNodesOnNode(item);
                result.AddRange(nodesOnSubNode);
            }

            return result;
        }

        private void ExportPersistentInfo(HierarchyNode rootNode, IWorkbook disciplinesWb, string discipline)
        {
            IWorkbook wb;
            string sheetName = ACCProjectNumber;

            string exportingPathPersistent = BackGroundLayer.OutputFolder + "GHD_PBI_" + sheetName + "_Persistent.xlsx";

            ISheet ws;

            try
            {

                bool sheetExists;

                if (!File.Exists(exportingPathPersistent))
                {
                    wb = new XSSFWorkbook();

                    using (var fs = new FileStream(exportingPathPersistent, FileMode.Create, FileAccess.Write))
                    {
                        wb.Write(fs);
                    }

                    sheetExists = wb.GetSheet(sheetName) != null;

                    ws = wb.GetSheet(sheetName) ?? wb.CreateSheet(sheetName);

                }
                else
                {
                    using (var fs = new FileStream(exportingPathPersistent, FileMode.Open, FileAccess.Read))
                    {
                        wb = new XSSFWorkbook(fs);
                        sheetExists = wb.GetSheet(sheetName) != null;
                        ws = wb.GetSheet(sheetName) ?? wb.CreateSheet(sheetName);
                    }
                }

                //Headings for new sheets
                if (!sheetExists)
                {
                    SetCell(ws, 0, 0, "MeasureTime");
                    SetCell(ws, 0, 1, "AmmountOfErrors");
                    SetCell(ws, 0, 2, "ErrorsOnThisRun");
                    SetCell(ws, 0, 3, "MonitoringElements");
                    SetCell(ws, 0, 4, "MonitoringOnThisRun");
                    SetCell(ws, 0, 5, "Grade");
                    SetCell(ws, 0, 6, "Points_Compliant");
                    SetCell(ws, 0, 7, "Points_NotCompliant");
                    SetCell(ws, 0, 8, "TooBigFams");
                    SetCell(ws, 0, 9, "NonComplaintObjectStyles");
                    SetCell(ws, 0, 10, "ViewsUsingTemplates");
                    SetCell(ws, 0, 11, "LevelsComply");
                    SetCell(ws, 0, 12, "WSComply");
                    SetCell(ws, 0, 13, "RevitLinksOverlay");
                    SetCell(ws, 0, 14, "NoMissingWS");
                    SetCell(ws, 0, 15, "NameConsistent");
                    SetCell(ws, 0, 16, "PCCorrectWS");
                    SetCell(ws, 0, 17, "AutocadPass");
                    SetCell(ws, 0, 18, "Discipline");
                    SetCell(ws, 0, 19, "ExportingDate");
                    SetCell(ws, 0, 20, "AppVersion");

                }

                //Row
                int rowIndex = ws.LastRowNum + 1;
                IRow row = ws.CreateRow(rowIndex);

                //1- Measure time 
                string dateCan = DateTime.Now.ToString(
                    "yyyy/MM/dd h:mm:ss tt",
                    CultureInfo.GetCultureInfo("en-CA")
                );
                SetCell(ws, rowIndex, 0, dateCan);

                var ammountOfWarnings = GetOverallValueBasedOnMessage(disciplinesWb, "WarningsOnThisFile");
                string warningsOnThisRun = Warnings.Count().ToString();

                //2- Ammount of errors
                SetCell(ws, rowIndex, 1, ammountOfWarnings.ToString());
                //3- Warnings on this run
                SetCell(ws, rowIndex, 2, warningsOnThisRun);

                var ammountOfMonitoring = GetOverallValueBasedOnMessage(disciplinesWb, "MonitoringOnThisFile");

                //4- Ammount of monitoring
                SetCell(ws, rowIndex, 3, ammountOfMonitoring.ToString());

                string monitoringOnThisRun = MonitoringElements.Count().ToString();
                //5- Monitoring on this run
                SetCell(ws, rowIndex, 4, monitoringOnThisRun);

                var overallGrade = GetNextCellBasedOnMessageInEachWsPercent(disciplinesWb, "Overall Grade");
                //6- Grade
                SetCell(ws, rowIndex, 5, Math.Round(overallGrade).ToString());

                //7- Points compliant
                var pointsCompliant = PointStore.PagePointEntries.Sum(x => x.Compliant);
                SetCell(ws, rowIndex, 6, pointsCompliant.ToString());

                //8- Points not compliant
                var pointsNotCompliant = PointStore.PagePointEntries.Sum(x => x.NonCompliant);
                SetCell(ws, rowIndex, 7, pointsNotCompliant.ToString());

                //9- Families too big
                var ammountOfFamsTooBigInAllDisciplines = GetOverallValueBasedOnMessage(disciplinesWb, "TooBigFamiliesCheck");
                SetCell(ws, rowIndex, 8, ammountOfFamsTooBigInAllDisciplines.ToString());
                var ammountOfNonCompliantObjectStylesInAllDisciplines = GetOverallValueBasedOnMessage(disciplinesWb, "NonCompliantObjectStylesCheck");

                //10- Non complaint object styles
                SetCell(ws, rowIndex, 9, ammountOfNonCompliantObjectStylesInAllDisciplines.ToString());

                var percentageOfViewsUsingTemplate = GetNextCellBasedOnMessageInEachWsPercent(disciplinesWb, "ViewsUsingTemplateCheck");

                //11- Views using templates
                SetCell(ws, rowIndex, 10, Math.Round(Math.Round(percentageOfViewsUsingTemplate), 2).ToString());

                //Levels comply with standard
                string lcws = GetBoolCollectiveValue(disciplinesWb, "LevelsComplyWithStandard");
                //12- Levels comply
                SetCell(ws, rowIndex, 11, lcws);

                //Are worksets compliant
                string awc = GetBoolCollectiveValue(disciplinesWb, "AreWorksetsCompliantWithStandard");
                //13- WS comply
                SetCell(ws, rowIndex, 12, awc);

                //All revit files are overlays
                string arfo = GetBoolCollectiveValue(disciplinesWb, "AllOverlaysCheck");
                //14- allRevitlinksoverlay
                SetCell(ws, rowIndex, 13, arfo);

                //No missing WS
                string nmws = GetBoolCollectiveValue(disciplinesWb, "ThereAreNoMissingWorksets");
                //15- MissingWS
                SetCell(ws, rowIndex, 14, nmws);

                //Project name consistent
                string pnc = GetBoolCollectiveValue(disciplinesWb, "ProjectNameIsConsistent");
                //16- Name is consistent
                SetCell(ws, rowIndex, 15, pnc);

                //Point clouds in correct WS
                string pccws = GetBoolCollectiveValue(disciplinesWb, "PointCloudsAreInTheCorrectWS");
                //17- PC in correct WS
                SetCell(ws, rowIndex, 16, pccws);

                //AutoCAD
                string aCad = GetBoolCollectiveValue(disciplinesWb, "AutoCAD");
                //18- Autocad comply
                SetCell(ws, rowIndex, 17, pccws);

                //19- Discipline
                SetCell(ws, rowIndex, 18, discipline);

                //20- Exporting date
                SetCell(ws, rowIndex, 19, dateCan);

                //21- App version
                var assembly = Assembly.GetExecutingAssembly();
                var assVersion = assembly.GetName().Version;

                var assVersionLastNum = assVersion.ToString().Split('.').LastOrDefault();

                string buildDate = assembly
                    .GetCustomAttributes<AssemblyMetadataAttribute>()
                    .FirstOrDefault(x => x.Key == "BuildDate")
                    ?.Value;

                string concatVPlusDate = "v." + buildDate + "."+assVersionLastNum;
                SetCell(ws, rowIndex, 20, concatVPlusDate);

                using (var fsWrite = new FileStream(exportingPathPersistent, FileMode.Create, FileAccess.Write))
                {
                    wb.Write(fsWrite);
                }

                BackGroundLayer.PowerBIDataRecord.PersistentRecord = exportingPathPersistent;

            }
            catch (Exception ex)
            {
                TaskDialog.Show("Information", "Could not export persistent information. " + ex.InnerException);
            }
        }

        private int GetOverallValueBasedOnMessage(IWorkbook wb, string mess)
        {
            var allTheSheets = GetAllTheSheetsOnAWorkBook(wb);
            int sum = 0;

            foreach (ISheet ws in allTheSheets)
            {
                var cell = FindCellWithString(ws, mess);
                if (cell != null)
                {
                    int count = GetNextCellValue(cell);
                    sum += count;
                }
            }

            return sum;
        }

        private string GetBoolCollectiveValue(IWorkbook wb, string boolName)
        {
            var allTheSheets = GetAllTheSheetsOnAWorkBook(wb);

            foreach (ISheet ws in allTheSheets)
            {
                var cell = FindCellWithString(ws, boolName);
                if (cell != null)
                {
                    bool value = GetNextCellBoolValue(cell);
                    if (!value)
                    {
                        return "Fail";
                    }
                }
            }

            return "Pass";
        }

        private double GetNextCellBasedOnMessageInEachWsPercent(IWorkbook wb, string mess)
        {
            var allTheSheets = GetAllTheSheetsOnAWorkBook(wb);

            List<double> values = new List<double>();

            foreach (ISheet ws in allTheSheets)
            {
                var cell = FindCellWithString(ws, mess);
                if (cell != null)
                {
                    double percentage = GetNextCellValueDouble(cell);
                    values.Add(percentage);
                }
            }

            return values.Average();
        }

        private List<ISheet> GetAllTheSheetsOnAWorkBook(IWorkbook wb)
        {

            List<ISheet> result = new List<ISheet>();

            for (int i = 0; i < wb.NumberOfSheets; i++)
            {
                ISheet sheet = wb.GetSheetAt(i);
                if (sheet != null)
                {
                    result.Add(sheet);
                }
            }

            return result;

        }

        private int GetNextCellValue(ICell cell)
        {
            IRow row = cell.Row;
            int nextColumnIndex = cell.ColumnIndex + 1;
            ICell nextCell = row.GetCell(nextColumnIndex);
            int result = 0;
            try
            {
                var value = int.TryParse(nextCell.StringCellValue, out result) ? result : 0;
            }
            catch
            {
                result = (int)nextCell.NumericCellValue;
            }

            return result;
        }

        private bool GetNextCellBoolValue(ICell cell)
        {
            IRow row = cell.Row;
            int nextColumnIndex = cell.ColumnIndex + 1;
            ICell nextCell = row.GetCell(nextColumnIndex);
            try
            {
                string stringValue = nextCell.StringCellValue;
                return stringValue.ToUpper() == "PASS" ? true : false;
            }
            catch
            {
                return false;
            }
        }

        private double GetNextCellValueDouble(ICell cell)
        {
            IRow row = cell.Row;
            int nextColumnIndex = cell.ColumnIndex + 1;
            ICell nextCell = row.GetCell(nextColumnIndex);
            double result = 0;
            try
            {
                var value = double.TryParse(nextCell.StringCellValue, out double doubleResult) ? doubleResult : 0;
                result = value;
            }
            catch
            {
                result = (double)nextCell.NumericCellValue;
            }

            return result;
        }

        private ICell FindCellWithString(ISheet sheet, string searchText)
        {
            for (int r = sheet.FirstRowNum; r <= sheet.LastRowNum; r++)
            {
                IRow row = sheet.GetRow(r);
                if (row == null) continue;

                for (int c = row.FirstCellNum; c < row.LastCellNum; c++)
                {
                    ICell cell = row.GetCell(c);
                    if (cell == null) continue;

                    if (cell.CellType == NPOI.SS.UserModel.CellType.String &&
                        cell.StringCellValue.Contains(searchText))
                    {
                        return cell;
                    }
                }
            }
            return null;
        }

        private string GetFailingElementsAsString(FailureMessage item)
        {
            string s = string.Empty;

            var failingElements = item.GetFailingElements();

            foreach (var failingElement in failingElements)
            { s += failingElement.ToString() + ", "; }
            return s;
        }

        private static void SetCell(ISheet sheet, int rowIndex, int colIndex, string value)
        {
            IRow row = sheet.GetRow(rowIndex) ?? sheet.CreateRow(rowIndex);
            ICell cell = row.GetCell(colIndex) ?? row.CreateCell(colIndex);
            cell.SetCellValue(value);
        }

        public static void ClearSheetValues(ISheet sheet)
        {
            for (int r = sheet.FirstRowNum; r <= sheet.LastRowNum; r++)
            {
                IRow row = sheet.GetRow(r);
                if (row == null) continue;

                for (int c = row.FirstCellNum; c < row.LastCellNum; c++)
                {
                    ICell cell = row.GetCell(c);
                    if (cell != null)
                    {
                        cell.SetCellType(NPOI.SS.UserModel.CellType.Blank);
                    }
                }
            }
        }

        internal void GetPagePointStore(GHDDiscipline gHDDiscipline)
        {
            PointStore = new PagePointStore(this);
            PointStore.CreateSet(gHDDiscipline);
        }
    }
}
