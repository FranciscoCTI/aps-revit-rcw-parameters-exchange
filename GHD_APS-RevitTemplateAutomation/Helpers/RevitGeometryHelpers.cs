using Autodesk.Revit.DB;
using NPOI.SS.UserModel;
using System;
using System.Collections.Generic;
using System.Linq;
using GHD_RevitTemplateAutomation.RevitShared.Models;
using System.IO;
using System.Drawing.Text;
using GHD_RevitTemplateAutomation.Helpers;
using static GHD_RevitTemplateAutomation.Helpers.Enums;
using Autodesk.Revit.DB.Architecture;
using Autodesk.Revit.DB.Mechanical;
using System.Windows.Media;

using Autodesk.Revit.DB.Plumbing;

#if (REVIT2025)
using System.Drawing;
#endif

namespace GHD_RevitTemplateAutomation.RevitShared.Helpers
{
    internal static class RevitGeometryHelpers
    {
        public static bool IsRowEmpty(IRow row)
        {
            return row == null || row.GetCell(4) == null || string.IsNullOrWhiteSpace(row.GetCell(4).ToString()) ? true : false;
        }

        public static bool IsRowEmptyWorksets(IRow row)
        {
            return row == null || row.Cells.Count() < 5 ||
             (string.IsNullOrWhiteSpace(row.GetCell(1).ToString()) ||
             string.IsNullOrWhiteSpace(row.GetCell(2).ToString()) ||
             string.IsNullOrWhiteSpace(row.GetCell(3).ToString())) ? true : false;
        }

        public static bool IsRowEmptySimple(IRow row)
        {
            return row == null || row.GetCell(1) == null ? true : false;
        }

        public static Family GetFamilyByName(string familyName)
        {

            Document doc = BackGroundLayer.CurrentDoc;

            var list = new FilteredElementCollector(doc)
                .OfClass(typeof(Family))
                .Cast<Family>()
                .Where(x => x.Name.Equals(familyName, StringComparison.OrdinalIgnoreCase));

            if (list != null && list.Any())
            {
                return
                list.FirstOrDefault();
            }

            return null;
        }

        public static ICollection<string> GetInstalledFonts()
        {
#if (REVIT2024)
            var fonts = new InstalledFontCollection();

            return fonts.Families
                   .Select(f => f.Name)
                   .OrderBy(n => n)
                   .ToList();

#else
            // For Revit 2025 and later, use System.Drawing.Text.InstalledFontCollection
            return System.Windows.Media.Fonts.SystemFontFamilies
                .Select(f => f.Source)
                .OrderBy(n => n)
                .ToList();
#endif

        }

        public static IList<LinePatternElement> GetAllLinePatterns(Document doc)
        {
            return new FilteredElementCollector(doc)
                .OfClass(typeof(LinePatternElement))
                .Cast<LinePatternElement>()
                .ToList();
        }

        internal static List<ElementType> GetAllThickMarks()
        {
            var dimTypes = GetAllDimensionTypes();

            HashSet<ElementId> thickmarkIds = new HashSet<ElementId>();

            foreach (DimensionType dimType in dimTypes)
            {
                Parameter p = dimType.get_Parameter(
                    BuiltInParameter.DIM_STYLE_LEADER_TICK_MARK);

                if (p != null && p.StorageType == StorageType.ElementId)
                {
                    ElementId id = p.AsElementId();
                    if (id != ElementId.InvalidElementId)
                    {
                        thickmarkIds.Add(id);
                    }
                }

                p = dimType.get_Parameter(
                    BuiltInParameter.DIM_LEADER_ARROWHEAD);

                if (p != null && p.StorageType == StorageType.ElementId)
                {
                    ElementId id = p.AsElementId();
                    if (id != ElementId.InvalidElementId)
                    {
                        thickmarkIds.Add(id);
                    }
                }

                p = dimType.get_Parameter(
                  BuiltInParameter.WITNS_LINE_TICK_MARK);

                if (p != null && p.StorageType == StorageType.ElementId)
                {
                    ElementId id = p.AsElementId();
                    if (id != ElementId.InvalidElementId)
                    {
                        thickmarkIds.Add(id);
                    }
                }

                p = dimType.get_Parameter(
                  BuiltInParameter.DIM_STYLE_CENTERLINE_TICK_MARK);

                if (p != null && p.StorageType == StorageType.ElementId)
                {
                    ElementId id = p.AsElementId();
                    if (id != ElementId.InvalidElementId)
                    {
                        thickmarkIds.Add(id);
                    }
                }

                p = dimType.get_Parameter(
                  BuiltInParameter.DIM_STYLE_INTERIOR_TICK_MARK);

                if (p != null && p.StorageType == StorageType.ElementId)
                {
                    ElementId id = p.AsElementId();
                    if (id != ElementId.InvalidElementId)
                    {
                        thickmarkIds.Add(id);
                    }
                }

                if (dimType.StyleType == DimensionStyleType.SpotCoordinate ||
                dimType.StyleType == DimensionStyleType.SpotElevation ||
                dimType.StyleType == DimensionStyleType.SpotSlope)
                {
                    try
                    {
                        //Spot elevation leader arrowhead
                        p = dimType.get_Parameter(BuiltInParameter.SPOT_ELEV_LEADER_ARROWHEAD);

                        if (p != null && p.StorageType == StorageType.ElementId)
                        {
                            ElementId id = p.AsElementId();
                            if (id != ElementId.InvalidElementId)
                            {
                                thickmarkIds.Add(id);
                            }
                        }

                    }
                    catch (Exception) { }
                }

            }
            return thickmarkIds.ToList().Select(x => BackGroundLayer.CurrentDoc.GetElement(x) as ElementType).Where(y => y != null).Distinct().ToList();
        }

        internal static int StringToArrowHeadType(string arrowStyle)
        {
            switch (arrowStyle)
            {
                case "Dot":
                    return 3;
                case "Tick":
                    return 0;
                case "Arrow":
                    return 8;
                case "Elevation Target":
                    return 11;
                case "Box":
                    return 10;
                case "Diagonal":
                    return 0;
                case "Triangle":
                    return 9;
                default:
                    return 0;
            }
        }

        public static List<ElementType> GetAllArrowHeads()
        {
            var dimTypes = new FilteredElementCollector(BackGroundLayer.CurrentDoc)
            .OfClass(typeof(ElementType))
            .Cast<ElementType>()
            .Where(x => x.FamilyName == "Arrowhead")
            .ToList();

            return dimTypes;
        }


        public static bool LinetypeExistsInLinFile(string linFilePath, string linetypeName)
        {
            if (!File.Exists(linFilePath))
                throw new FileNotFoundException("LIN file not found", linFilePath);

            string[] lines = File.ReadAllLines(linFilePath);

            string token = "*" + linetypeName.Trim().ToUpper() + ",";

            foreach (string line in lines)
            {
                string clean = line.Trim().ToUpper();
                if (clean.StartsWith(token))
                    return true;
            }

            return false;
        }

        internal static int GetRevitIntColor(Autodesk.Revit.DB.Color color)
        {
            return color.Red + (color.Green << 8) + (color.Blue << 16);
        }

        internal static PageOrientationType GetPageOrientation(string arrowSPageOrientation)
        {
            PageOrientationType pageOrientation = PageOrientationType.Landscape;

            switch (StringHelpers.GetCompressedName(arrowSPageOrientation))
            {
                case "PORTRAIT":
                    pageOrientation = PageOrientationType.Portrait;
                    break;
                case "LANDSCAPE":
                    pageOrientation = PageOrientationType.Landscape;
                    break;
                case "AUTO":
                    pageOrientation = PageOrientationType.Auto;
                    break;
                default:
                    pageOrientation = PageOrientationType.Landscape;
                    break;
            }

            return pageOrientation;
        }

        internal static PaperPlacementType GetPaperPlacement(string paperPlacementString)
        {
            switch (StringHelpers.GetCompressedName(paperPlacementString))
            {
                case "CENTER":
                    return PaperPlacementType.Center;

                case "LOWERLEFT":
                    return PaperPlacementType.LowerLeft;

                case "MARGINS":
                    return PaperPlacementType.Margins;

                default:
                    return PaperPlacementType.Center;
            }
        }

        internal static ZoomType GetZoomType(string zoomTypeValue)
        {
            ZoomType zoomType = ZoomType.FitToPage;

            switch (StringHelpers.GetCompressedName(zoomTypeValue))
            {
                case "FITTOPAGE":
                    zoomType = ZoomType.FitToPage;
                    break;
                case "ZOOM":
                    zoomType = ZoomType.Zoom;
                    break;
                default:
                    break;
            }

            return zoomType;
        }

        internal static ColorDepthType GetColorDepthType(string colorDepthString)
        {
            ColorDepthType colorDepth = ColorDepthType.Color;

            switch (StringHelpers.GetCompressedName(colorDepthString))
            {
                case "COLOR":
                    colorDepth = ColorDepthType.Color;
                    break;
                case "GRAYSCALE":
                    colorDepth = ColorDepthType.GrayScale;
                    break;
                case "BLACKANDWHITE":
                    colorDepth = ColorDepthType.BlackLine;
                    break;
                default:
                    break;
            }

            return colorDepth;
        }

        internal static RasterQualityType GetRasterQualityType(string rasterQualityString)
        {
            RasterQualityType rasterQuality = RasterQualityType.Medium;

            switch (StringHelpers.GetCompressedName(rasterQualityString))
            {
                case "HIGH":
                    rasterQuality = RasterQualityType.High;
                    break;
                case "LOW":
                    rasterQuality = RasterQualityType.Low;
                    break;
                case "MEDIUM":
                    rasterQuality = RasterQualityType.Medium;
                    break;
                case "PRESENTATION":
                    rasterQuality = RasterQualityType.Presentation;
                    break;
                default:
                    break;
            }

            return rasterQuality;
        }

        internal static HiddenLineViewsType GetHiddenLineViewsType(string hiddenLineViewsString)
        {
            HiddenLineViewsType hiddenLineViews = HiddenLineViewsType.VectorProcessing;

            if (StringHelpers.GetCompressedName(hiddenLineViewsString) == "RASTERPROCESSING")
            {
                hiddenLineViews = HiddenLineViewsType.RasterProcessing;
            }

            return hiddenLineViews;
        }

        internal static IPrintSetting GetPrintSetting(string settingName)
        {
            PrintSetting targetSetting =
        new FilteredElementCollector(BackGroundLayer.CurrentDoc)
        .OfClass(typeof(PrintSetting))
        .Cast<PrintSetting>()
        .First(x => x.Name == settingName);

            return targetSetting;
        }

        internal static List<string> GetListFromCommaSeparatedString(string excludePrefixesString)
        {
            var items = excludePrefixesString.Split(new char[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(x => x.Trim())
                .Where(x => !string.IsNullOrEmpty(x))
                .ToList();

            return items.Select(x => StringHelpers.GetCompressedName(x.Trim())).ToList();
        }

        public static List<View> Get2DViews()
        {
            List<ViewPlan> plans = new FilteredElementCollector(BackGroundLayer.CurrentDoc)
                        .OfClass(typeof(ViewPlan)).Cast<ViewPlan>().ToList();
            List<ViewSection> secAndElev = new FilteredElementCollector(BackGroundLayer.CurrentDoc)
                       .OfClass(typeof(ViewSection)).Cast<ViewSection>().ToList();
            List<View> All2DViewsOnFile = new List<View>();
            All2DViewsOnFile.AddRange(plans);
            All2DViewsOnFile.AddRange(secAndElev);

            return All2DViewsOnFile;
        }

        public static List<View> Get3DViews()
        {
            List<View> views3D = new FilteredElementCollector(BackGroundLayer.CurrentDoc)
                        .OfClass(typeof(View3D)).Cast<View>().ToList();
            List<View> All3DViewsOnFile = views3D;

            return All3DViewsOnFile;
        }

        public static List<View> GetSheets()
        {
            List<View> sheets = new FilteredElementCollector(BackGroundLayer.CurrentDoc)
                        .OfClass(typeof(ViewSheet)).Cast<View>().ToList();
            List<View> AllSheetsOnFile = sheets;
            return AllSheetsOnFile;
        }

        public static int GetLineColorFromSystemColor(Autodesk.Revit.DB.Color c)
        {
            System.Drawing.Color color;

            if (c == null)
            {
                color = System.Drawing.Color.Black;
            }
            else
            {
                color = System.Drawing.Color.FromArgb(c.Red, c.Green, c.Blue);
            }

            return (int)color.R + (int)color.G * (int)Math.Pow(2, 8) + (int)color.B * (int)Math.Pow(2, 16);
        }

        public static List<FamilySymbol> GetAllGridHeads()
        {
            var gridTypes = new FilteredElementCollector(BackGroundLayer.CurrentDoc)
            .OfCategory(BuiltInCategory.OST_GridHeads)
            .Select(x => x as FamilySymbol)
            .ToList();

            return gridTypes;

        }

        public static FamilySymbol GetFamilySymbolByName(string fsName, string famName)
        {
            var symbols = new FilteredElementCollector(BackGroundLayer.CurrentDoc)
                .WhereElementIsElementType()
                .Where(y => y is FamilySymbol)
            .Select(x => x as FamilySymbol)
            .ToList();

            var selected = symbols.FirstOrDefault(x => x.Name == fsName && x.Family.Name == famName);

            return selected;
        }

        internal static bool FitCategory(ViewTemplateRowData viewTemplateRowData)
        {
            var selectedCats = BackGroundLayer.DisciplinesToUse;

            if (selectedCats.Contains(viewTemplateRowData.Discipline))
            {
                return true;
            }
            return false;
        }

        internal static bool FitCategory(ViewTypeRowData viewTypeRowData)
        {
            var selectedCats = BackGroundLayer.DisciplinesToUse;

            if (selectedCats.Contains(viewTypeRowData.Discipline))
            {
                return true;
            }
            return false;
        }

        public static List<FamilySymbol> GetAllFamilySymbols()
        {
            var symbols = new FilteredElementCollector(BackGroundLayer.CurrentDoc)
                .WhereElementIsElementType()
                .Where(y => y is FamilySymbol)
            .Select(x => x as FamilySymbol)
            .ToList();

            return symbols;
        }
        public static DimensionStyleType GetDimensionStyleType(DimensionRowData rd)
        {
            switch (rd.DimensionType)
            {
                case Enums.GHDDimensionType.Linear:
                    return DimensionStyleType.Linear;

                case Enums.GHDDimensionType.Angular:
                    return DimensionStyleType.Angular;

                case Enums.GHDDimensionType.Radial:
                    return DimensionStyleType.Radial;

                case Enums.GHDDimensionType.Diameter:
                    return DimensionStyleType.Diameter;

                case Enums.GHDDimensionType.SpotElevation:
                    return DimensionStyleType.SpotElevation;

                case Enums.GHDDimensionType.SpotCoordinate:
                    return DimensionStyleType.SpotCoordinate;

                case Enums.GHDDimensionType.SpotSlope:
                    return DimensionStyleType.SpotSlope;
                default:
                    break;
            }

            return DimensionStyleType.Linear;
        }

        public static Enums.GHDDimensionType GetDimensionTypeGHD(DimensionStyleType dst)
        {
            switch (dst)
            {
                case DimensionStyleType.Linear:
                    return Enums.GHDDimensionType.Linear;
                case DimensionStyleType.Angular:
                    return Enums.GHDDimensionType.Angular;
                case DimensionStyleType.Radial:
                    return Enums.GHDDimensionType.Radial;
                case DimensionStyleType.Diameter:
                    return Enums.GHDDimensionType.Diameter;
                case DimensionStyleType.SpotElevation:
                    return Enums.GHDDimensionType.SpotElevation;
                case DimensionStyleType.SpotCoordinate:
                    return Enums.GHDDimensionType.SpotCoordinate;
                case DimensionStyleType.SpotSlope:
                    return Enums.GHDDimensionType.SpotSlope;
                default:
                    return Enums.GHDDimensionType.Linear;
            }

        }

        public static List<TextNoteType> GetAllTextNoteTypes()
        {
            Document doc = BackGroundLayer.CurrentDoc;
            return new FilteredElementCollector(doc)
                .OfClass(typeof(TextNoteType))
                .Cast<TextNoteType>().ToList();

        }

        public static List<DimensionType> GetAllDimensionTypes()
        {
            Document doc = BackGroundLayer.CurrentDoc;

            if (doc == null) throw new ArgumentNullException(nameof(doc));
            return new FilteredElementCollector(doc)
                .OfClass(typeof(DimensionType))
                .Cast<DimensionType>()
                .Where(di => di.FamilyName != di.Name)
                .Where(al => al.StyleType != DimensionStyleType.AlignmentStationLabel)
                .ToList();
        }

        public static bool CheckIfFamilyExists(string newFamilyName)
        {
            var familyExists = RevitGeometryHelpers.GetFamilyByName(newFamilyName);

            if (familyExists == null)
            {
                return false;
            }
            return true;
        }

        public static List<ImportInstance> GetAllSkpLinks()
        {
            List<ImportInstance> result = new List<ImportInstance>();

            FilteredElementCollector collector =
        new FilteredElementCollector(BackGroundLayer.CurrentDoc)
            .OfClass(typeof(ImportInstance));

            var skpLinks = collector
                .Cast<ImportInstance>()
                .ToList();

            foreach (var item in skpLinks)
            {
                Parameter p = item.get_Parameter(BuiltInParameter.IMPORT_SYMBOL_NAME);
                string name = p.AsString();

                ElementType type = item.Document.GetElement(item.GetTypeId()) as ElementType;
                string typeName = type?.Name;

                bool isSkp = name?.EndsWith(".skp", StringComparison.OrdinalIgnoreCase) == true ||
                typeName?.EndsWith(".skp", StringComparison.OrdinalIgnoreCase) == true;

                if (isSkp)
                {
                    result.Add(item);
                }
            }

            return result;
        }

        internal static List<Grid> GetAllGridInstances()
        {
            return new FilteredElementCollector(BackGroundLayer.CurrentDoc)
                .OfClass(typeof(Grid))
                .WhereElementIsNotElementType()
                .Cast<Grid>()
                .ToList();

        }

        internal static List<Level> GetAllLevelInstances()
        {
            return new FilteredElementCollector(BackGroundLayer.CurrentDoc)
                .OfClass(typeof(Level))
                .WhereElementIsNotElementType()
                .Cast<Level>()
                .ToList();
        }

        internal static List<Element> GetAllGenericModelInstances()
        {

            IList<FamilyInstance> genericModelInstances =
                new FilteredElementCollector(BackGroundLayer.CurrentDoc)
                    .OfClass(typeof(FamilyInstance))
                    .OfCategory(BuiltInCategory.OST_GenericModel)
                    .WhereElementIsNotElementType()
                    .Cast<FamilyInstance>()
                    .ToList();

            return genericModelInstances.Cast<Element>().ToList();
        }

        internal static double GetImageWeight(ImageInstance item)
        {
            Document doc = BackGroundLayer.CurrentDoc;
            ImageType imgType = doc.GetElement(item.GetTypeId()) as ImageType;
            if (imgType == null) return 0;

            ExternalFileReference extRef = imgType.GetExternalFileReference();


            if (extRef != null)
            {
                ModelPath modelPath = extRef.GetAbsolutePath();
                string filePath = ModelPathUtils.ConvertModelPathToUserVisiblePath(modelPath);

                if (File.Exists(filePath))
                {
                    long fileSizeBytes = new FileInfo(filePath).Length;

                    // Optional conversions
                    double fileSizeKB = fileSizeBytes / 1024.0;
                    double fileSizeMB = fileSizeKB / 1024.0;

                    return fileSizeMB;
                }
            }

            return 0;
        }

        internal static double GetImageApproximateWeight(ImageInstance item)
        {
            ImageType imgType = BackGroundLayer.CurrentDoc.GetElement(item.GetTypeId()) as ImageType;

            ImageCompressionType ct = GetCompression(imgType.Name);

            var res = imgType.Resolution;
            double width = UnitUtils.ConvertFromInternalUnits(imgType.WidthInPixels, UnitTypeId.Inches);
            double height = UnitUtils.ConvertFromInternalUnits(imgType.HeightInPixels, UnitTypeId.Inches);

            var weight = EstimateImageFileSizeBytes((int)width, (int)height, ct);

            return weight/1000000000; // Convert to MB
        }

        private static ImageCompressionType GetCompression(string name)
        {
            if (name.Contains("jpg"))
            {
                return ImageCompressionType.Jpeg;
            }
            else if (name.Contains("png"))
            {
                return ImageCompressionType.Png;
            }
            else
                return ImageCompressionType.Uncompressed;
                
        }


        public static double EstimateImageFileSizeBytes(
            int widthPx,
            int heightPx,
            ImageCompressionType compression,
            int bitsPerPixel = 24)
        {
            long uncompressedBytes =
                (long)widthPx * heightPx * bitsPerPixel / 8;

            double compressionRatio = 0;

            switch (compression)
            {
                case ImageCompressionType.Jpeg:
                    compressionRatio = 10.0;
                    break;
                case ImageCompressionType.Png:
                    compressionRatio = 2.5;
                    break;
                case ImageCompressionType.TiffLzw:
                    compressionRatio = 3.0;
                    break;
                default:
                    return 1;
            }
            
            return (uncompressedBytes / compressionRatio);
        }

        internal static List<Family> GetAllExternalFamilies()
        {
            var onlyFEC = new FilteredElementCollector(BackGroundLayer.CurrentDoc)
                .OfClass(typeof(Family))
                .ToList();

            var allFamilies = onlyFEC
                        .Cast<Family>()
                        .Where(x => x.IsEditable)
                        .Where(x => x.FamilyCategory != null);


            return allFamilies.ToList();
        }

        public static List<ElementType> GetAllInternalTypes()
        {

            List<ElementType> systemTypes =
    new FilteredElementCollector(BackGroundLayer.CurrentDoc)
        .WhereElementIsElementType()
        .OfType<ElementType>()
        .Where(x =>
            x is WallType wt &&
                (wt.Kind == WallKind.Basic ||
                wt.Kind == WallKind.Curtain ||
                wt.Kind == WallKind.Stacked)
            ||
            x is FloorType ft && !ft.IsFoundationSlab ||
            (x is CeilingType ct && ct.FamilyName != "Roof Soffit") ||
            x is RoofType rt && (!rt.FamilyName.ToUpper().Contains("SOFFIT")) ||
            x is RailingType ||
            x is WallFoundationType ||
            x is MEPSystemType ||
            x is PipingSystemType ||
            x is DuctType ||
            x is PipeType)
        .OrderBy(x => x.Category?.Name)
        .ToList();

            return systemTypes;
        }
    }
}
