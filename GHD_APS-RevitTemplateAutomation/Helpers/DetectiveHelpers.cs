using Autodesk.Revit.DB;
using GHD_RevitTemplateAutomation.EventHandlers;
using GHD_RevitTemplateAutomation.Helpers;
using GHD_RevitTemplateAutomation.Models;
using GHD_RevitTemplateAutomation.RevitShared.Interfaces;
using GHD_RevitTemplateAutomation.RevitShared.Models;
using GHD_RevitTemplateAutomation.RevitShared.Models.Detective;
using GHD_RevitTemplateAutomation.RevitShared.Models.SettingDefiners;
using NPOI.SS.Formula.Functions;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Controls;
using System.Windows.Media;
using static NPOI.HSSF.Record.UnicodeString;
using static NPOI.HSSF.Util.HSSFColor;
using static System.Net.WebRequestMethods;
using AECDiscipline = GHD_RevitTemplateAutomation.Helpers.Enums.AECDiscipline;
using BL = GHD_RevitTemplateAutomation.BackGroundLayer;
using File = System.IO.File;

namespace GHD_RevitTemplateAutomation.RevitShared.Helpers
{
    internal static class DetectiveHelpers
    {
        private static HashSet<ElementId> GetPlacedViews()
        {
            HashSet<ElementId> placedViewIds = new HashSet<ElementId>();

            var sheets = new FilteredElementCollector(BL.CurrentDoc)
                .OfClass(typeof(ViewSheet))
                .Cast<ViewSheet>();

            foreach (var sheet in sheets)
            {
                foreach (var vid in sheet.GetAllPlacedViews())
                    placedViewIds.Add(vid);
            }

            return placedViewIds;
        }

        private static List<View> GetAllViewsOnProject()
        {
            var allViews = new FilteredElementCollector(BL.CurrentDoc)
         .OfClass(typeof(View))
         .Cast<View>()
         .Where(v => !v.IsTemplate)
         .Where(v => !(v is ViewSheet))
         .Where(v => v.ViewType != ViewType.SystemBrowser &&
                         v.ViewType != ViewType.ProjectBrowser)
         .ToList();

            return allViews;
        }

        internal static void ResolveByName(HierarchyNode hierarchyNode)
        {
            switch (hierarchyNode.Name)
            {
                case "RevitLinks":
                    BL.Logger?.Debug("Solving node Revit Links");
                    ResolveRevitLinks(hierarchyNode);
                    break;
                case "DWGLinks":
                    BL.Logger?.Debug("Solving node DWG Links");
                    ResolveDWG(hierarchyNode);
                    break;
                case "PointClouds":
                    BL.Logger?.Debug("Solving node Point Clouds");
                    ResolvePointClouds(hierarchyNode);
                    break;
                case "NameAndNumber":
                    BL.Logger?.Debug("Solving node Name And Number");
                    ResolveNameAndNumber(hierarchyNode);
                    break;
                case "ProjectBasePoint":
                    BL.Logger?.Debug("Solving node Project Base Point");
                    ResolveLocation(hierarchyNode, "PBP");
                    break;
                case "SurveyPoint":
                    BL.Logger?.Debug("Solving node Survey Point");
                    ResolveLocation(hierarchyNode, "SurveyPoint");
                    break;
                case "Warnings":
                    BL.Logger?.Debug("Solving node Warnings");
                    ResolveWarnings(hierarchyNode);
                    break;
                case "WorkViewsOnSheets":
                    BL.Logger?.Debug("Solving node Work Views On Sheets");
                    ResolveWorkViewsOnSheets(hierarchyNode);
                    break;
                case "SheetViewsNotOnSheets":
                    BL.Logger?.Debug("Solving node Sheet Views Not On Sheets");
                    ResolveSheetViewsNotOnSheets(hierarchyNode);
                    break;
                case "InPlaceFamilies":
                    BL.Logger?.Debug("Solving node In Place Families");
                    ResolveInPlaceFamilies(hierarchyNode);
                    break;
                case "Levels":
                    BL.Logger?.Debug("Solving node Levels");
                    ResolveLevels(hierarchyNode);
                    break;
                case "Grids":
                    BL.Logger?.Debug("Solving node Grids");
                    ResolveGrids(hierarchyNode);
                    break;
                case "CopyMonitor":
                    BL.Logger?.Debug("Solving node Copy Monitor");
                    ResolveCopyMonitor(hierarchyNode);
                    break;
                case "Worksets":
                    BL.Logger?.Debug("Solving node Worksets");
                    ResolveWorksets(hierarchyNode);
                    break;
                case "BrowserOrganization":
                    BL.Logger?.Debug("Solving node Browser Organization");
                    ResolveBrowserOrganization(hierarchyNode);
                    break;
                case "FileSize":
                    BL.Logger?.Debug("Solving node File Size");
                    ResolveFileSize(hierarchyNode);
                    break;
                case "FamiliesOver5Mb":
                    BL.Logger?.Debug("Solving node Families Over5 Mb");
                    //ResolveFamilies(hierarchyNode);
                    break;
                case "ObjectStyles":
                    BL.Logger?.Debug("Solving node Object Styles");
                    ResolveObjectStyles(hierarchyNode);
                    break;
                case "ViewTemplateUtilization":
                    BL.Logger?.Debug("Solving node View Template Utilization");
                    ResolveViewTemplateUtilization(hierarchyNode);
                    break;
                case "ElementCount":
                    BL.Logger?.Debug("Solving node Element Count");
                    ResolveElementCount(hierarchyNode);
                    break;
                case "TextStyles":
                    BL.Logger?.Debug("Solving node Text Styles");
                    ResolveArch_TextStyles(hierarchyNode);
                    break;
                case "DimensionStyles":
                    BL.Logger?.Debug("Solving node Dimension Styles");
                    ResolveArch_DimensionStyles(hierarchyNode);
                    break;
                case "Content":
                    BL.Logger?.Debug("Solving node Content");
                    //ResolveArch_Content(hierarchyNode);
                    break;
                case "LinePatterns":
                    BL.Logger?.Debug("Solving node Line Patterns");
                    ResolveArch_LinePatterns(hierarchyNode);
                    break;
                case "LineStyles":
                    BL.Logger?.Debug("Solving node Line Styles");
                    ResolveArch_LineStyles(hierarchyNode);
                    break;
                case "FilledRegions":
                    BL.Logger?.Debug("Solving node Filled Regions");
                    ResolveArch_FilledRegions(hierarchyNode);
                    break;
                case "FilledPatterns":
                    BL.Logger?.Debug("Solving node Filled Patterns");
                    ResolveArch_FilledPatterns(hierarchyNode);
                    break;
                case "RasterImages":
                    BL.Logger?.Debug("Solving node Raster Images");
                    ResolveArch_RasterImages(hierarchyNode);
                    break;
                case "Skp":
                    BL.Logger?.Debug("Solving node Skp");
                    ResolveSkp(hierarchyNode);
                    break;
                case "Groups":
                    BL.Logger?.Debug("Solving node Groups");
                    ResolveGroups(hierarchyNode);
                    break;
                case "MirroredInstances":
                    BL.Logger?.Debug("Solving node Mirrored Instances");
                    ResolveMirroredInstances(hierarchyNode);
                    break;
                case "GenericModels":
                    BL.Logger?.Debug("Solving node Generic Models");
                    ResolveGenericModels(hierarchyNode);
                    break;
                case "Arch_ElementsPerWS":
                    BL.Logger?.Debug("Solving node Arch_Elements Per WS");
                    ResolveArch_ElementsPerWS(hierarchyNode);
                    break;
                default:
                    break;
            }

            ResolveArchitectural(hierarchyNode);
        }

        private static void ResolveViewTemplateUtilization(HierarchyNode hierarchyNode)
        {
            Document doc = BL.CurrentDoc;
            var data = BL.CurrentPBIData;
            var checkResults = BL.CurrentCheckResults;

            List<View> allViews = GetAllSheetViews();

            List<View> templateProneViews = allViews.Where(v => 
                v.ViewType != ViewType.Schedule && 
                v.ViewType != ViewType.DrawingSheet && 
                v.ViewType != ViewType.Detail &&
                v.ViewType != ViewType.Legend &&
                v.ViewType != ViewType.DraftingView
                ).ToList();

            List<View> viewsWithoutTemplate = templateProneViews.Where(v => v.ViewTemplateId == ElementId.InvalidElementId).ToList();

            double percentajeWithoutTemp = (((double)viewsWithoutTemplate.Count)*100 /(double)templateProneViews.Count);

            if (!viewsWithoutTemplate.Any())
            {
                percentajeWithoutTemp = 0;
            }

            double percentajeWithTemp = 100 - Math.Round(percentajeWithoutTemp,2);

            data.ViewsWithoutTemplate = viewsWithoutTemplate;
            checkResults.PercentajeOfViewsUsingTemplate = percentajeWithTemp;

            var grade = checkResults.PercentajeOfViewsUsingTemplate > 90 ? 100 : 0;
            hierarchyNode.SetGrade(grade);
        }

        private static void ResolveFamilies(HierarchyNode hierarchyNode)
        {
            Document doc = BL.CurrentDoc;
            var data = BL.CurrentPBIData;
            var checkResults = BL.CurrentCheckResults;

            var onlyFEC = new FilteredElementCollector(doc)
                .OfClass(typeof(Family))
                .ToList();

            //Remember to remove this range
            var allFamilyTypes = onlyFEC
                        .Cast<Family>()
                        .Where(x=>x.FamilyCategory != null && 
                        x.FamilyCategory.CategoryType == CategoryType.Model)
                        .Where(x => x.IsEditable)
                        .ToList();

            List<Document> famDocsToClose = new List<Document>();

            var familyTypesWithSize = allFamilyTypes
                        .Select(x => new ExternalFamilyData(x, GetLoadedFamilyFileSize(x, ref famDocsToClose)))
                        .ToList();

            var familiesOrderedBySize = familyTypesWithSize.OrderByDescending(x => x.Complexity).ToList();

            data.FamiliesTooComplex = familiesOrderedBySize.Where(x => x.Complexity > 5).ToList();

            checkResults.FamiliesNotTooComplex = BL.CheckAnalizer.FamsNotTooComplexCheckResult(data.FamiliesTooComplex);

            var grade = checkResults.FamiliesNotTooComplex ? 100 : 0;
            hierarchyNode.SetGrade(grade);
        }

        private static double GetLoadedFamilyFileSize(Family family, ref List<Document> famDocsToClose)
        {
            FamilyMetrics metric = AnalyzeFamily(BL.CurrentDoc, family, ref famDocsToClose);

            return (double)metric.ComplexityScore;

        }

        public static FamilyMetrics AnalyzeFamily(Document projectDoc, Family family, ref List<Document> famDocsToClose)
        {

            FamilyMetrics metrics = new FamilyMetrics();
            metrics.FamilyName = family.Name;

            try
            {
            // Count types
            metrics.TypeCount =
                family.GetFamilySymbolIds().Count;

            // Count instances
            metrics.InstanceCount =
                new FilteredElementCollector(projectDoc)
                    .OfClass(typeof(FamilyInstance))
                    .Cast<FamilyInstance>()
                    .Count(x => x.Symbol.Family.Id == family.Id);

            // Open family document
            Document famDoc =
                projectDoc.EditFamily(family);

            try
            {
                AnalyzeFamilyDocument(famDoc, metrics);
            }
            finally
            {

                famDocsToClose.Add(famDoc);
                //famDoc.Close(false);
            }

            metrics.ComplexityScore =
                  metrics.InstanceCount
                + metrics.TypeCount
                + metrics.NestedFamilyCount * 5
                + metrics.ImportedCadCount * 20
                + (int)(metrics.GeometryObjectCount / 100);

            Debug.WriteLine("The family " + family.Name + " was analized correctly");

            }
            catch (Exception)
            {
                Debug.WriteLine("The family " + family.Name + " could not be analized");
            }

            return metrics;
        }

        private static void AnalyzeFamilyDocument(
    Document famDoc,
    FamilyMetrics metrics)
        {
            metrics.ParameterCount =
                famDoc.FamilyManager.Parameters.Size;

            metrics.ImportedCadCount =
                new FilteredElementCollector(famDoc)
                    .OfClass(typeof(ImportInstance))
                    .GetElementCount();

            metrics.NestedFamilyCount =
                new FilteredElementCollector(famDoc)
                    .OfClass(typeof(FamilyInstance))
                    .GetElementCount();

            /*metrics.DetailLineCount =
                new FilteredElementCollector(famDoc)
                    .OfClass(typeof(DetailCurve))
                    .GetElementCount();*/

            metrics.ModelLineCount =
                new FilteredElementCollector(famDoc)
                    .OfClass(typeof(CurveElement))
                    .Cast<CurveElement>()
                    .Count(x => x is ModelCurve);

            metrics.GeometryObjectCount =CountGeometryObjects(famDoc);
        }

        private static long CountGeometryObjects(Document famDoc)
        {
            long count = 0;

            Options options = new Options
            {
                ComputeReferences = false,
                IncludeNonVisibleObjects = false,
                DetailLevel = ViewDetailLevel.Fine
            };

            var elements =
                new FilteredElementCollector(famDoc)
                    .WhereElementIsNotElementType()
                    .Where(e =>
                        e.Category != null &&
                        e.Category.CategoryType == CategoryType.Model &&
                        e.CanHaveTypeAssigned());

            foreach (Element e in elements)
            {
                GeometryElement geo =
                    e.get_Geometry(options);

                if (geo == null)
                    continue;

                count += CountGeometryRecursive(geo);
            }

            return count;
        }

        private static long CountGeometryRecursive(
    GeometryElement geometry)
        {
            long count = 0;

            foreach (GeometryObject obj in geometry)
            {
                count++;

                if (obj is GeometryInstance gi)
                {
                    GeometryElement nested =
                        gi.GetInstanceGeometry();

                    count +=
                        CountGeometryRecursive(nested);
                }
            }

            return count;
        }


        private static void ResolveBrowserOrganization(HierarchyNode hierarchyNode)
        {
            Document doc = BL.CurrentDoc;

            var data = BL.CurrentPBIData;
            var checkResults = BL.CurrentCheckResults;

            BrowserOrganizationSettingsDefiner bosd = new BrowserOrganizationSettingsDefiner();
            var boRowData = bosd.Reader.GetRowDataList().Select(x=>x as BrowserOrganizationRowData);

            BrowserOrganizationRowData viewsRd = boRowData.Where(x => x.TypeName == "Views").FirstOrDefault();
            BrowserOrganizationRowData sheetsRd = boRowData.Where(x => x.TypeName == "Sheets").FirstOrDefault();
            BrowserOrganizationRowData scheduleRd = boRowData.Where(x => x.TypeName == "Schedules").FirstOrDefault();

            BrowserOrganizationData viewsBo = GetBrowserOrganizationData(BrowserOrganizationType.Views);
            BrowserOrganizationData sheetsBo = GetBrowserOrganizationData(BrowserOrganizationType.Sheets);
            BrowserOrganizationData scheduleBo = GetBrowserOrganizationData(BrowserOrganizationType.Schedules);

            if (viewsBo != null && viewsRd != null)
            {
                checkResults.IsViewBrowserOrganizationCompliant = viewsBo.IsEqual(viewsRd);
            }
            else
            {
                checkResults.IsViewBrowserOrganizationCompliant = false;
            }

            if (sheetsBo != null && sheetsRd != null)
            {
                checkResults.IsSheetBrowserOrganizationCompliant = sheetsBo.IsEqual(sheetsRd);
               
            }
            else
            {
                checkResults.IsSheetBrowserOrganizationCompliant = false;
            }

            if (scheduleBo != null && scheduleRd != null)
            {
                checkResults.IsScheduleBrowserOrganizationCompliant = scheduleBo.IsEqual(scheduleRd);
            }
            else
            {
                checkResults.IsScheduleBrowserOrganizationCompliant = false;
            }   
                
            double gradeViews = checkResults.IsViewBrowserOrganizationCompliant ? 100 : 0;
            double gradeSheets = checkResults.IsSheetBrowserOrganizationCompliant ? 100 : 0;
            double gradeSchedules = checkResults.IsScheduleBrowserOrganizationCompliant ? 100 : 0;
            
            double overallGrade = (gradeSchedules + gradeSheets + gradeViews )/3;

            hierarchyNode.SetGrade(overallGrade);
        }

        private static BrowserOrganizationData GetBrowserOrganizationData(BrowserOrganizationType bot)
        {
            BrowserOrganization bo = null;

            switch (bot)
            {
                case BrowserOrganizationType.Views:
                    bo = BrowserOrganization.GetCurrentBrowserOrganizationForViews(BL.CurrentDoc);
                    break;
                case BrowserOrganizationType.Sheets:
                    bo = BrowserOrganization.GetCurrentBrowserOrganizationForSheets(BL.CurrentDoc);
                    break;
                case BrowserOrganizationType.Schedules:
                    bo = BrowserOrganization.GetCurrentBrowserOrganizationForSchedules(BL.CurrentDoc);
                    break;
                default:
                    break;
            }

            string name = bo.Name;
            var type = bo.Type;
            BuiltInParameter bip = (BuiltInParameter)bo.SortingParameterId.Value;
            string nameParam = LabelUtils.GetLabelFor(bip);
            var sortingOrder = bo.SortingOrder;
            Parameter typeNameParam = bo.get_Parameter(BuiltInParameter.ALL_MODEL_TYPE_NAME);
            string typeNameValue = typeNameParam.AsString();

            BrowserOrganizationData bod = new BrowserOrganizationData();
            bod.Name = name;
            bod.SortingOrder = sortingOrder.ToString();
            bod.TypeName = type.ToString();
            bod.SortingParameter = nameParam;

            return bod;
        }

        private static void ResolveArchitectural(HierarchyNode hierarchyNode)
        {
            switch (hierarchyNode.Name)
            {
                case "Arch_Rooms":
                    ResolveArch_Rooms(hierarchyNode);
                    break;

                default:
                    break;
            }
        }

        private static void ResolveArch_Rooms(HierarchyNode hierarchyNode)
        {
            var data = BL.CurrentPBIData;
            var checkResults = BL.CurrentCheckResults;

            data.ArchitecturalData.GetRoomData(BL.CurrentDoc);
        }

        private static void ResolveObjectStyles(HierarchyNode hierarchyNode)
        {
            var data = BL.CurrentPBIData;
            var checkResults = BL.CurrentCheckResults;

                ObjectStylesSettingsDefiner ossd = new ObjectStylesSettingsDefiner();
            var compliantObjectStylesAsRowData = ossd.Reader.GetRowDataList().Cast<ObjectStyleRowData>().ToList();

            var userAddedObjectStyles = GetUserObjectStyles();
            var builtinObjectStyles = GetBuiltinObjectStyles();

            data.CategoryClusters = GetCategoryClusters();

            var onlyValidCatsObjectStyles = compliantObjectStylesAsRowData
                .Where(x => BL.DisciplinesToUse.Any(y => x.Disciplines.Contains(y)));

            List<Category> currentObjectStyles = new List<Category>();
            currentObjectStyles.AddRange(builtinObjectStyles);
            currentObjectStyles.AddRange(userAddedObjectStyles);

            var objectStylesAsRDData = ossd.GetExistingObjectStylesAsRD(currentObjectStyles);

            data.CurrentObjectStyles = objectStylesAsRDData;
          
            var missingObjectStyles = compliantObjectStylesAsRowData.Where(x => !currentObjectStyles.Select(n => n.Name).ToList().Contains(x.GetName())).ToList();

            data.MissingObjectStyles = missingObjectStyles;

            data.NonCompliantObjectStyles = data.CurrentObjectStyles.Where(x => compliantObjectStylesAsRowData.Where(y => ObjectStyleRowData.Equality(x, y)).Count() == 0).ToList();
            //.Where(x=>x.WrongInput != "").ToList();

            data.CompliantObjectStyles = data.CurrentObjectStyles.Where(x => compliantObjectStylesAsRowData.Where(y => ObjectStyleRowData.Equality(x, y)).Count() > 0).ToList();

            checkResults.ObjectStlyesCheckResult = !data.NonCompliantObjectStyles.Any();

            var grade = checkResults.ObjectStlyesCheckResult ? 100 : 0;
            hierarchyNode.SetGrade(grade);
        }

        private static List<Category> GetBuiltinObjectStyles()
        {
            var result = new List<Category>();
            Categories categories = BL.CurrentDoc.Settings.Categories;

            foreach (Category cat in categories)
            {
                if (Enum.IsDefined(typeof(BuiltInCategory), cat.Id.Value))
                {
                    result.Add(cat);
                }

                foreach (Category scat in cat.SubCategories)
                {
                    if (Enum.IsDefined(typeof(BuiltInCategory), scat.Id.Value))
                    {
                        result.Add(scat);
                    }
                }
            }

            return result;
        }

        private static List<Category> GetUserObjectStyles()
        {
            var result = new List<Category>();
            Categories categories = BL.CurrentDoc.Settings.Categories;

            foreach (Category parent in categories)
            {
                if (!parent.CanAddSubcategory)
                    continue;

                foreach (Category sub in parent.SubCategories)
                {
                    // Built-in categories always map to BuiltInCategory enum
                    if (!Enum.IsDefined(typeof(BuiltInCategory), sub.Id.Value))
                    {
                        result.Add(sub);
                    }
                }
            }

            return result;

        }

        private static List<CategoryCluster> GetCategoryClusters()
        {
            Categories categories = BL.CurrentDoc.Settings.Categories;

            List<CategoryCluster> clusters = new List<CategoryCluster>();

            foreach (Category parent in categories)
            {
                if (!parent.CanAddSubcategory || !parent.IsVisibleInUI)
                    continue;
                clusters.Add(new CategoryCluster(parent));
            }

            return clusters;

        }

        private static void ResolveGenericModels(HierarchyNode hierarchyNode)
        {
            var data = BL.CurrentPBIData;
            var checkResults = BL.CurrentCheckResults;

            GenericModelsSettingsDefiner gmsd = new GenericModelsSettingsDefiner();
            List<string> allowedGenericModels = gmsd.Reader.GetRowDataList().Cast<GenericModelRowData>().Select(x=>x.GetName()).ToList();

            var allGenericModelElements = RevitGeometryHelpers.GetAllGenericModelInstances();

            data.NonCompliantGenericModelElements = allGenericModelElements.Where(x => !allowedGenericModels.Contains(x.Name)).ToList();

            checkResults.AllGenericModelsAreCompliant = !data.NonCompliantGenericModelElements.Any();

            var grade = checkResults.AllGenericModelsAreCompliant ? 100 : 0;

            hierarchyNode.SetGrade(grade);
        }

        private static void ResolveMirroredInstances(HierarchyNode hierarchyNode)
        {
            var data = BL.CurrentPBIData;
            var checkResults = BL.CurrentCheckResults;

            data.Mirrored = new List<Element>();
            data.Mirrored.AddRange(new FilteredElementCollector(BL.CurrentDoc)
                    .OfClass(typeof(FamilyInstance))
                    .WhereElementIsNotElementType()
                    .Cast<FamilyInstance>()
                    .Where(fi => fi.Mirrored && fi.Category.Name !="Elevation Marks")   
                    .ToList());

            checkResults.HasNoMirroredElements = !data.Mirrored.Any();

            var grade = checkResults.HasNoMirroredElements ? 100 : 0;

            hierarchyNode.SetGrade(grade);
        }

        private static void ResolveGroups(HierarchyNode hierarchyNode)
        {
            var data = BL.CurrentPBIData;
            var checkResults = BL.CurrentCheckResults;

            data.Groups = new List<GroupData>();

                IList<GroupType> groups = new FilteredElementCollector(BL.CurrentDoc)
                        .OfClass(typeof(GroupType))
                        .Cast<GroupType>()
                        .ToList();

            foreach (GroupType group in groups)
            {
                GroupData gd = new GroupData(group);
                data.Groups.Add(gd);
            }


            var modelGroupCount = data.Groups.Where(x=>x.GroupType=="Model Group").Count();

            var detailGroupCount = data.Groups.Where(x => x.GroupType != "Model Group").Count();

            var modelGroupRatio = modelGroupCount / data.Filesize;
            var detailGroupRatio = detailGroupCount / data.Filesize;

            checkResults.AreModelGroupsCompliant = modelGroupRatio < 1;
            checkResults.AreDetailGroupsCompliant = detailGroupRatio < 1;

            var gradeModelGroups = checkResults.AreModelGroupsCompliant ? 100 : 0;
            var gradeDetailGroups = checkResults.AreDetailGroupsCompliant ? 100 : 0;

            var overallGrade = (gradeModelGroups + gradeDetailGroups) / 2;

            hierarchyNode.SetGrade(overallGrade);
        }

        private static void ResolveSkp(HierarchyNode hierarchyNode)
        {
            var data = BL.CurrentPBIData;
            var checkResults = BL.CurrentCheckResults;

            data.SkpElements = new List<SkpInformation>();

            var skpLinks = RevitGeometryHelpers.GetAllSkpLinks();
           
            foreach (var skpLink in skpLinks)
            {
                SkpInformation skp = new SkpInformation();

                ElementType type = skpLink.Document.GetElement(skpLink.GetTypeId()) as ElementType;

                if (type != null)
                {
                    try
                    {
                        var refs = type.GetExternalResourceReferences();
                        foreach (var extRef in refs.Values)
                        {
                            var info = extRef.GetReferenceInformation();

                            if (info.ContainsKey("CDX_FILE_ID"))
                            {
                                skp.IsCloud = true;
                                break;
                            }
                            else
                            {
                                skp.IsCloud = false;
                            }
                        }
                    }
                    catch (Exception)
                    {
                        //no cloud info
                        skp.IsCloud = false;
                    }
                }

                Parameter p = skpLink.get_Parameter(BuiltInParameter.IMPORT_SYMBOL_NAME);
                string name = p.AsString();
                skp.Name = name;

                skp.IsLink = skpLink.IsLinked;
                skp.IsPinned = skpLink.Pinned;
                skp.WorksetId = skpLink.WorksetId;
                data.SkpElements.Add(skp);
            }

            //checkResults.SkpCheckResult = data.SkpElements.Count < 10;
            checkResults.SkpCheckResult = BackGroundLayer.CheckAnalizer.SkpCheckResult(data.SkpElements);
            var grade = checkResults.SkpCheckResult ? 100 : 0;
            hierarchyNode.SetGrade(grade);
        }

        private static void ResolveArch_RasterImages(HierarchyNode hierarchyNode)
        {
            var data = BL.CurrentPBIData;
            var checkResults = BL.CurrentCheckResults;

            IList<ImageType> rasterImageTypes =
                new FilteredElementCollector(BL.CurrentDoc)
                    .OfClass(typeof(ImageType))
                    .Cast<ImageType>()
                    .ToList();

            data.Images = new List<ImageInformation>();

            foreach (var item in rasterImageTypes)
            {
                ImageInformation ii = new ImageInformation();
                ii.Name = item.Name;
                ii.Width = item.Width;
                ii.Height = item.Height;
                ii.Weight = item.Width * item.Height;
                View v = BL.CurrentDoc.GetElement(item.OwnerViewId) as View;

                if (v != null && item.get_BoundingBox(v) != null)
                {
                    ii.Location = item.get_BoundingBox(v).Min;
                }

                ii.IsLink = item.Source == ImageTypeSource.Link;
                ii.IsLoaded = item.Status == ImageTypeStatus.Loaded;

                data.Images.Add(ii);
            }

            checkResults.ImagesCheckResult = BL.CheckAnalizer.ImagesCheckResult(data.Images);

            var grade = checkResults.ImagesCheckResult ? 100 : 0;
            hierarchyNode.SetGrade(grade);
        }
        private static void ResolveArch_ElementsPerWS(HierarchyNode hierarchyNode)
        {
            var data = BL.CurrentPBIData;
            var checkResults = BL.CurrentCheckResults;

            List<Workset> current = GetWorksets();

            foreach (Workset ws in current)
            {
                var filter = new ElementWorksetFilter(ws.Id);

                int count = new FilteredElementCollector(BackGroundLayer.CurrentDoc)
                    .WherePasses(filter)
                    .WhereElementIsNotElementType()
                    .GetElementCount();

                data.ElementsPerWorkset.Add(ws, count);
            }
        }

        private static void ResolveArch_LinePatterns(HierarchyNode hierarchyNode)
        {
            var data = BL.CurrentPBIData;
            var checkResults = BL.CurrentCheckResults;

            LinesPatternDefiner lsd = new LinesPatternDefiner();

            var excelLinePatterns = lsd.Reader.GetRowDataList().Where(z => z is LinePatternRowData)
                .Cast<LinePatternRowData>().ToList();

            List<LinePatternRowData> processedListOfCompliantPatterns = ProcessListOfCompliantLinePatterns(excelLinePatterns);

            data.CurrentLinePatterns = lsd.GetExistingLinePatternsAsRd();

            data.CompliantLinePatterns = data.CurrentLinePatterns.Where(x => processedListOfCompliantPatterns.Any(y => LinePatternRowData.Equality(x, y))).ToList();

            data.NotCompliantLinePatterns = data.CurrentLinePatterns.Where(x => processedListOfCompliantPatterns.Where(y => LinePatternRowData.Equality(x, y)).Count() == 0).ToList();

            data.MissingLinePatterns = processedListOfCompliantPatterns.Where(x => !data.CurrentLinePatterns.Select(n => n.GetName()).ToList().Contains(x.GetName()))
                .Where(x=>x.GetName().ToUpper() != "SOLID").ToList();

            checkResults.AreLinePatternsCompliant = !data.MissingLinePatterns.Any() && !data.NotCompliantLinePatterns.Any();

            var grade = checkResults.AreLinePatternsCompliant ? 100 : 0;
            hierarchyNode.SetGrade(grade);

        }

        private static void ResolveArch_LineStyles(HierarchyNode hierarchyNode)
        {
            var data = BL.CurrentPBIData;
            var checkResults = BL.CurrentCheckResults;

            LinesPatternDefiner lsd = new LinesPatternDefiner();
            var compliantLineStylesAsRowData = lsd.Reader.GetRowDataList()
                .Where(z => z is LineStyleRowData)
                .Cast<LineStyleRowData>().ToList();

            data.CurrentLineStyles = lsd.GetExistingLineStylesAsRD();

            data.CompliantLineStyles = data.CurrentLineStyles.Where(x => compliantLineStylesAsRowData.Any(y => LineStyleRowData.Equality(x, y))).ToList();

            data.NotCompliantLineStyle = data.CurrentLineStyles.Where(x => compliantLineStylesAsRowData.Where(y => LineStyleRowData.Equality(x, y)).Count() == 0).ToList();

            data.MissingLineStyles = compliantLineStylesAsRowData.Where(x => !data.CurrentLineStyles.Select(n => n.GetName()).ToList().Contains(x.GetName())).ToList();

            checkResults.AreLineStylesCompliant = !data.MissingLineStyles.Any() && !data.NotCompliantLineStyle.Any();

            var grade = checkResults.AreLineStylesCompliant ? 100 : 0;
            hierarchyNode.SetGrade(grade);
        }

        private static void ResolveArch_FilledPatterns(HierarchyNode hierarchyNode)
        {
            var data = BL.CurrentPBIData;
            var checkResults = BL.CurrentCheckResults;

            FillPatternSettingsDefiner fpsd = new FillPatternSettingsDefiner();

            var excelFillPatterns = fpsd.Reader.GetRowDataList().Cast<FillPatternRowData>().ToList();

            var currentFpsRaw = fpsd.GetAllFillPatternTypes(BL.CurrentDoc);
            data.CurrentFillPatternTypes = fpsd.GetAllFillPatternsAsRD(currentFpsRaw);

            data.CompliantFillPatternTypes = data.CurrentFillPatternTypes.Where(x => excelFillPatterns.Any(y => FillPatternRowData.Equality(x, y))).ToList();

            data.NonCompliantFillPatternTypes = data.CurrentFillPatternTypes.Where(x => excelFillPatterns.Where(y => FillPatternRowData.Equality(x, y)).Count() == 0).ToList();

            data.MissingFillPatternTypes = excelFillPatterns.Where(x => !data.CurrentFillPatternTypes.Select(n => n.GetName().Trim()).ToList().Contains(x.GetName().Trim())).ToList();

            checkResults.AreFillPatternsTypesCompliant = !data.MissingFillPatternTypes.Any() && !data.NonCompliantFillPatternTypes.Any();

            var grade = checkResults.AreFillPatternsTypesCompliant ? 100 : 0;
            hierarchyNode.SetGrade(grade);
        }

        private static void ResolveArch_FilledRegions(HierarchyNode hierarchyNode)
        {
            var data = BL.CurrentPBIData;
            var checkResults = BL.CurrentCheckResults;

            FillRegionSettingsDefiner frsd = new FillRegionSettingsDefiner();
            var compliantFillRegionsAsRowData = frsd.Reader.GetRowDataList().Cast<FillRegionRowData>().ToList();

            data.CurrentFilledRegionTypes = frsd.GetAllFilledRegionTypesAsRd();

            data.CompliantFilledRegionTypes = data.CurrentFilledRegionTypes.Where(x => compliantFillRegionsAsRowData.Any(y => FillRegionRowData.Equality(x, y))).ToList();

            data.NonCompliantFilledRegionTypes = data.CurrentFilledRegionTypes.Where(x => compliantFillRegionsAsRowData.Where(y => FillRegionRowData.Equality(x, y)).Count() == 0).ToList();

            data.MissingFilledRegionTypes = compliantFillRegionsAsRowData.Where(x => !data.CurrentFilledRegionTypes.Select(n => n.GetName().Trim()).ToList().Contains(x.GetName().Trim())).ToList();

            checkResults.AreFillRegionTypesCompliant = !data.MissingFilledRegionTypes.Any() && !data.NonCompliantFilledRegionTypes.Any();

            var grade = checkResults.AreFillRegionTypesCompliant ? 100 : 0;
            hierarchyNode.SetGrade(grade);
        }


        public static List<LinePatternRowData> ProcessListOfCompliantLinePatterns(IEnumerable<LinePatternRowData> compliantLinePatternsAsRowData)
        {
            List<LinePatternRowData> result = new List<LinePatternRowData>();

            //Complaint
            var complaint = compliantLinePatternsAsRowData.Where(x => x.PatternStatus == Enums.ElementUpdateStatus.Compliant).ToList();
            result.AddRange(complaint);

            //Replace
            var replace = compliantLinePatternsAsRowData.Where(x => x.PatternStatus == Enums.ElementUpdateStatus.Replace);
            var groupedByDestination = replace.GroupBy(x => x.NewName);

            foreach (var group in groupedByDestination)
            {
                //look for the dataRow with that name
                if (!complaint.Any(x=>x.GetName()== group.Key))
                {
                    //if this does not exists, rename the first one2
                    var firstOne = group.First();
                    firstOne.SetName(firstOne.NewName);
                    firstOne.PatternStatus = Enums.ElementUpdateStatus.Compliant;
                    result.Add(firstOne);

                    complaint.Add(firstOne);
                }
            }

            //SwapUnits
            var swapUnits = compliantLinePatternsAsRowData.Where(x => x.PatternStatus == Enums.ElementUpdateStatus.SwapUnits);
            foreach (var swapItem in swapUnits)
            {
                string swappedName = UnitSystemHelpers.SwapPatternUnitSystem(swapItem);

                if (!complaint.Any(x => x.GetName() == swappedName))
                {
                    swapItem.SetName(swappedName);
                    swapItem.PatternStatus = Enums.ElementUpdateStatus.Compliant;
                    result.Add(swapItem);

                    complaint.Add(swapItem);
                }

            }

            return result;
        }

        public static List<LineStyleRowData> ProcessListOfCompliantLineStyles(IEnumerable<LineStyleRowData> compliantLineStylesAsRowData)
        {
            List<LineStyleRowData> result = new List<LineStyleRowData>();

            #region Complaint
            var complaint = compliantLineStylesAsRowData.Where(x => x.LineStyleStatus == Enums.ElementUpdateStatus.Compliant).ToList();
            result.AddRange(complaint);
            #endregion

            #region Replace
            var replace = compliantLineStylesAsRowData.Where(x => x.LineStyleStatus == Enums.ElementUpdateStatus.Replace);
            var groupedByDestination = replace.GroupBy(x => x.NewName);

            foreach (var group in groupedByDestination)
            {
                //look for the dataRow with that name
                if (!complaint.Any(x => x.GetName() == group.Key))
                {
                    //if this does not exists, rename the first one
                    var firstOne = group.First();
                    firstOne.SetName(firstOne.NewName);
                    firstOne.LineStyleStatus = Enums.ElementUpdateStatus.Compliant;
                    result.Add(firstOne);
                    complaint.Add(firstOne);
                }
            }
            #endregion

            return result;
        }

        public static List<FillPatternRowData> ProcessListOfCompliantFillPatterns(IEnumerable<FillPatternRowData> compliantFillPatternsAsRowData)
        {
            List<FillPatternRowData> result = new List<FillPatternRowData>();

            #region Complaint
            var complaint = compliantFillPatternsAsRowData.Where(x => x.PatternStatus == Enums.ElementUpdateStatus.Compliant).ToList();
            result.AddRange(complaint);
            #endregion

            #region Replace
            var replace = compliantFillPatternsAsRowData.Where(x => x.PatternStatus == Enums.ElementUpdateStatus.Replace);

            #region drafting
            var toReplaceDrafting = replace.Where(x => x.DraftingOrModel == Enums.FillPatternDraftingOrModel.Drafting).ToList();

            var groupedByDestinationDrafting = toReplaceDrafting.GroupBy(x => x.NewName);

            foreach (var group in groupedByDestinationDrafting)
            {
                //look for the dataRow with that name
                if (!complaint.Any(x => x.GetName() == group.Key && x.DraftingOrModel == Enums.FillPatternDraftingOrModel.Drafting))
                {
                    //if this does not exists, rename the first one
                    var firstOne = group.First();
                    firstOne.SetName(firstOne.NewName);
                    firstOne.PatternStatus = Enums.ElementUpdateStatus.Compliant;
                    result.Add(firstOne);

                    complaint.Add(firstOne);
                }
            }
            #endregion

            #region model
            var toReplaceModel = replace.Where(x => x.DraftingOrModel == Enums.FillPatternDraftingOrModel.Model).ToList();

            var groupedByDestinationModel = toReplaceModel.GroupBy(x => x.NewName);

            foreach (var group in groupedByDestinationModel)
            {
                //look for the dataRow with that name
                if (!complaint.Any(x => x.GetName() == group.Key && x.DraftingOrModel == Enums.FillPatternDraftingOrModel.Model))
                {
                    //if this does not exists, rename the first one
                    var firstOne = group.First();
                    firstOne.SetName(firstOne.NewName);
                    firstOne.PatternStatus = Enums.ElementUpdateStatus.Compliant;
                    result.Add(firstOne);

                    complaint.Add(firstOne);
                }
            }
            #endregion

            #endregion

            return result;
        }

        public static List<FillRegionRowData> ProcessListOfCompliantFillRegions(IEnumerable<FillRegionRowData> compliantFillRegionsAsRowData)
        {
            List<FillRegionRowData> result = new List<FillRegionRowData>();

            #region Complaint
            var complaint = compliantFillRegionsAsRowData.Where(x => x.FillRegionStatus == Enums.ElementUpdateStatus.Compliant).ToList();
            result.AddRange(complaint);
            #endregion

            #region Replace
            var replace = compliantFillRegionsAsRowData.Where(x => x.FillRegionStatus == Enums.ElementUpdateStatus.Replace);

            var groupedByDestination = replace.GroupBy(x => x.NewName);

            foreach (var group in groupedByDestination)
            {
                //look for the dataRow with that name
                if (!complaint.Any(x => x.GetName() == group.Key))
                {
                    //if this does not exists, rename the first one
                    var firstOne = group.First();
                    firstOne.SetName(firstOne.NewName);
                    firstOne.FillRegionStatus = Enums.ElementUpdateStatus.Compliant;
                    result.Add(firstOne);

                    complaint.Add(firstOne);
                }
            }

            #endregion

            return result;
        }

        private static void ResolveArch_Content(HierarchyNode hierarchyNode)
        {
            var data = BL.CurrentPBIData;
            var checkResults = BL.CurrentCheckResults;

            IContentLoader fmContentLoader = new FamilyMappingContentLoader();
            var allElementsFromExcel = fmContentLoader.Reader.GetRowDataList().Select(x => x as SwappingRowData).ToList();

            allElementsFromExcel = allElementsFromExcel.Where(x => x.DisciplinesWhereApplies.Contains(BackGroundLayer.DisciplinesToUse.First())).ToList();

            var allExternalFamiliesFromExcel = allElementsFromExcel.Where(x => x.ContentType == Enums.ContentType.ExternalFamily).ToList();

            var allSystemTypesFromExcel = allElementsFromExcel.Where(x => x.ContentType != Enums.ContentType.ExternalFamily && 
            x.ContentType != Enums.ContentType.None).ToList();

            if (!allElementsFromExcel.Any()) { return; }

            var allExternalFamiliesInTheProject = Helpers.RevitGeometryHelpers.GetAllExternalFamilies();

            //Check if a family with this name exist in the project
            foreach (var element in allExternalFamiliesFromExcel)
            {
                if (!allExternalFamiliesInTheProject.Any(fa => fa.Name.Equals(element.NewFamilyName, StringComparison.OrdinalIgnoreCase)))
                {
                    data.NotLoadedContent.Add(element);
                }
                else
                { 
                    data.LoadedContent.Add(element); 
                }
            }

            //Check if all the existing external families in the project are in the list of compliant families
            foreach (var extFam in allExternalFamiliesInTheProject)
            {
                if (allExternalFamiliesFromExcel.All(fa => fa.NewFamilyName.ToUpper() != extFam.Name.ToUpper()))
                {
                    data.NotCompliantContent.Add(extFam);
                }
                else
                { 
                    data.CompliantContent.Add(extFam);
                }
            }

            var allSystemTypesInTheProject = Helpers.RevitGeometryHelpers.GetAllInternalTypes();

            foreach (var it in allSystemTypesInTheProject)
            {
                var onlyInThisCategory = allElementsFromExcel.Where(x => x.MapToCategory(it.Category));

                if (onlyInThisCategory.All(fa => fa.NewFamilyName.ToUpper() != it.Name.ToUpper()))
                {
                    data.NotCompliantSystemTypes.Add(it);
                }else
                {
                    data.CompliantSystemTypes.Add(it);
                }
            }

            checkResults.IsTheAnnotationContentLoaded = !data.NotLoadedContent.Any() && 
                                                        !data.NotCompliantContent.Any() &&
                                                        !data.NotCompliantSystemTypes.Any();

            var grade = checkResults.IsTheAnnotationContentLoaded ? 100 : 0;
            hierarchyNode.SetGrade(grade);
        }

        private static void ResolveArch_DimensionStyles(HierarchyNode hierarchyNode)
        {
            var data = BL.CurrentPBIData;
            var checkResults = BL.CurrentCheckResults;

            DimensionsSettingDefiner dsd = new DimensionsSettingDefiner();

            var compliantDimensionTypesAsRowData = dsd.Reader.GetRowDataList().Cast<DimensionRowData>().ToList();

            data.DimensionStyles = RevitGeometryHelpers.GetAllDimensionTypes();

            data.CurrentDimensionTypes = dsd.GetCurrentDimensionTypesAsRD();

            data.CompliantDimensionTypes = data.CurrentDimensionTypes.Where(x => compliantDimensionTypesAsRowData.Any(y => DimensionRowData.Equality(x, y))).ToList();

            data.NotCompliantDimensionStyles = data.CurrentDimensionTypes.Where(x => 
            compliantDimensionTypesAsRowData.Where(y => DimensionRowData.Equality(x, y)).Count() == 0).ToList();

            data.MissingDimensionStyles = compliantDimensionTypesAsRowData.Where(x => !data.DimensionStyles.Select(n => n.Name).ToList().Contains(x.GetName())).ToList();

            checkResults.AreDimensionsTypesCompliant = !data.NotCompliantDimensionStyles.Any() && !data.MissingDimensionStyles.Any();

            var grade = checkResults.AreDimensionsTypesCompliant ? 100 : 0;
            hierarchyNode.SetGrade(grade);

        }

        private static void ResolveArch_TextStyles(HierarchyNode hierarchyNode)
        {
            var data = BL.CurrentPBIData;
            var checkResults = BL.CurrentCheckResults;
            
            TextStylesSettingsDefiner tssd = new TextStylesSettingsDefiner();

            var compliantTextTypesAsRowData = tssd.Reader.GetRowDataList().Cast<TextStyleRowData>().ToList();
            data.ExcelTextTypes = compliantTextTypesAsRowData;

            data.TextTypes = RevitGeometryHelpers.GetAllTextNoteTypes();

            data.CurrentTextTypes = tssd.GetCurrentTextTypesAsRD();

            data.CompliantTextTypes = data.CurrentTextTypes.Where(x => compliantTextTypesAsRowData.Any(y => TextStyleRowData.Equality(x, y))).ToList();

            data.NotCompliantTextTypes = data.CurrentTextTypes.Where(x => compliantTextTypesAsRowData.Where(y => TextStyleRowData.Equality(x, y)).Count() == 0).ToList();

            data.MissingTextTypes = compliantTextTypesAsRowData.Where(x => !data.TextTypes.Select(n => n.Name).ToList().Contains(x.GetName())).ToList();

            checkResults.AreTextNotesTypesCompliant = !data.NotCompliantTextTypes.Any() && !data.MissingTextTypes.Any();

            var grade = checkResults.AreTextNotesTypesCompliant? 100: 0;
            hierarchyNode.SetGrade(grade);
        }

        private static void ResolveFileSize(HierarchyNode hierarchyNode)
        {
            var PBIData = BL.CurrentPBIData;
            var checkResults = BL.CurrentCheckResults;

            PBIData.Filesize = FileSizeCheck();

        }


        private static void ResolveElementCount(HierarchyNode hierarchyNode)
        {
            var PBIData = BL.CurrentPBIData;
            PBIData.ElementCount = GetElementCount();

        }

        private static void ResolveWorksets(HierarchyNode hierachyNode)
        {
            var PBIData = BL.CurrentPBIData;
            var checkResults = BL.CurrentCheckResults;

            if (BL.CurrentDoc.IsWorkshared)
            {
                WorkSetChecks(PBIData);
                checkResults.AreWorksetsCompliantWithStandard = !PBIData.NonCompliantWorksets.Any();
            }
            else
            {
                checkResults.AreWorksetsCompliantWithStandard = true;
            }

            double grade = checkResults.AreWorksetsCompliantWithStandard ? 100 : 0;

            hierachyNode.SetGrade(grade);
        }

        private static void ResolveCopyMonitor(HierarchyNode hierachyNode)
        {
            var PBIData = BL.CurrentPBIData;
            var checkResults = BL.CurrentCheckResults;

            PBIData.MonitoringElements = CopyMonitorElements();
            checkResults.AreThereElementsBeingMonitored = PBIData.MonitoringElements.Any();

            double grade = checkResults.AreThereElementsBeingMonitored ? 0 : 100;

            hierachyNode.SetGrade(grade);

        }

        private static void ResolveLevels(HierarchyNode hierachyNode)
        {
            var PBIData = BL.CurrentPBIData;
            var checkResults = BL.CurrentCheckResults;

            RunLevelChecks(PBIData);

            checkResults.LevelsComplyWithStandard = !PBIData.NotCompliantLevels.Any();

            double grade = checkResults.LevelsComplyWithStandard ? 100 : 0;

            hierachyNode.SetGrade(grade);
        }

        private static void ResolveGrids(HierarchyNode hierachyNode)
        {
            var PBIData = BL.CurrentPBIData;
            var checkResults = BL.CurrentCheckResults;

            RunGridChecks(PBIData);

            checkResults.GridsComplyWithStandard = !PBIData.NotCompliantGrids.Any();

            double grade = checkResults.GridsComplyWithStandard ? 100 : 0;

            hierachyNode.SetGrade(grade);
        }

        private static void ResolveInPlaceFamilies(HierarchyNode hierarchyNode)
        {
            var PBIData = BL.CurrentPBIData;
            var checkResults = BL.CurrentCheckResults;

            PBIData.InPlaceFamilies = GetInPlaceFamilies();
            checkResults.HasNoInPlaceFamilies = !PBIData.InPlaceFamilies.Any();

            double grade = checkResults.HasNoInPlaceFamilies ? 100 : 0;

            hierarchyNode.SetGrade(grade);
        }

        private static void ResolveSheetViewsNotOnSheets(HierarchyNode hierarchyNode)
        {
            var PBIData = BL.CurrentPBIData;
            var checkResults = BL.CurrentCheckResults;

            PBIData.SheetViewsNotOnSheets = GetSheetViewsNotOnSheets();

            checkResults.AllSheetViewsAreOnSheets = !PBIData.SheetViewsNotOnSheets.Any();

            double grade = checkResults.AllSheetViewsAreOnSheets ? 100 : 0;

            hierarchyNode.SetGrade(grade);
        }

        private static void ResolveWorkViewsOnSheets(HierarchyNode hierarchyNode)
        {
            var PBIData = BL.CurrentPBIData;
            var checkResults = BL.CurrentCheckResults;

            PBIData.WorkViewsOnSheets = GetWorkViewsOnSheets();

            checkResults.ThereAreNoWorkViewsOnSheets = !PBIData.WorkViewsOnSheets.Any();

            double grade = checkResults.ThereAreNoWorkViewsOnSheets ? 100 : 0;
            hierarchyNode.SetGrade(grade);
        }

        private static void ResolveWarnings(HierarchyNode hierarchyNode)
        {
            var PBIData = BL.CurrentPBIData;
            var checkResults = BL.CurrentCheckResults;

            PBIData.Warnings = GetWarnings();

            PBIData.DoubleCounting = GetDoubleCounting(PBIData.Warnings);

            checkResults.HasNoErrorsOrWarnings = PBIData.Warnings.Count() < 10;
            checkResults.HasNoDuplicatedElements = !PBIData.DoubleCounting.Any();

            double gradeWarnings = checkResults.HasNoErrorsOrWarnings ? 100 : 0;

            hierarchyNode.SetGrade(gradeWarnings);

        }

        private static List<Element> GetDoubleCounting(List<FailureMessage> warnings)
        {
            List<Element> result = new List<Element>();

            if (!warnings.Any())
            {
                return result;
            }

            foreach (var item in warnings)
            {
                string mess = item.GetDescriptionText();
                if (mess.Contains("here are identical instances in the same place. This will result in double counting in schedules"))
                {
                    result.AddRange(item.GetFailingElements().Select(ele=> BackGroundLayer.CurrentDoc.GetElement(ele)));
                }
            }

            return result;
        }

        private static void ResolveLocation(HierarchyNode hierarchyNode, string s)
        {
            var PBIData = BL.CurrentPBIData;
            var checkResults = BL.CurrentCheckResults;

            var pointLocation = GetPointLocation(s);

            double gradeLocation = 0;

            if (s == "SurveyPoint")
            {
                PBIData.SurveyLocationData = pointLocation;

                checkResults.SurveyCoordinatesAreSet =
                PBIData.SurveyLocationData.NorthSouth != 0
                    || PBIData.SurveyLocationData.EastWest != 0
                    || PBIData.SurveyLocationData.Elevation != 0
                    || PBIData.SurveyLocationData.AngleToTN != 0;

                gradeLocation = checkResults.SurveyCoordinatesAreSet ? 100 : 0;
            }
            else
            {
                PBIData.PBPLocationData = pointLocation;

                checkResults.BPBCoordinatesAreSet = PBIData.PBPLocationData.NorthSouth != 0
                    || PBIData.PBPLocationData.EastWest != 0
                    || PBIData.PBPLocationData.Elevation != 0
                    || PBIData.PBPLocationData.AngleToTN != 0;

                gradeLocation = checkResults.BPBCoordinatesAreSet ? 100 : 0;
            }
            
            hierarchyNode.SetGrade(gradeLocation);
        }

        private static void ResolveNameAndNumber(HierarchyNode hierarchyNode)
        {
            var PBIData = BL.CurrentPBIData;
            var checkResults = BL.CurrentCheckResults;

            //Replace this with method to get the info from ACC
            (PBIData.ACCProjectName, PBIData.ACCProjectNumber) = GetProjectNameAndNumber();

            (PBIData.LocalProjectName, PBIData.LocalProjectNumber) = GetProjectNameAndNumber();

            checkResults.ProjectNameIsConsistent = PBIData.ACCProjectName == PBIData.LocalProjectName;
            checkResults.ProjectNumberIsConsistent = PBIData.ACCProjectNumber == PBIData.LocalProjectNumber;

            if (BL.CurrentDoc.IsWorkshared)
            {
                var centralModelPath = BL.CurrentDoc.GetWorksharingCentralModelPath();

                string centralUserVisiblePath =
                        ModelPathUtils.ConvertModelPathToUserVisiblePath(centralModelPath);

                var onlyName = centralUserVisiblePath.Split('\\').Last().Split('.').First();

                PBIData.FileName = onlyName;
            }
            else
            { 
                PBIData.FileName = BL.CurrentDoc.Title;
            }

            var gradeName = checkResults.ProjectNameIsConsistent ? 100 : 0;
            var gradeNumber = checkResults.ProjectNumberIsConsistent ? 100 : 0;

            var gradeBoth = (gradeName + gradeNumber)/2;

            hierarchyNode.SetGrade(gradeBoth);
        }

        private static void ResolvePointClouds(HierarchyNode hierarchyNode)
        {
            BL.CurrentPBIData.PointClouds = GetPointCloudInstancesWithPaths().ToList();

            var fwc = new FilteredWorksetCollector(BackGroundLayer.CurrentDoc).OfKind(WorksetKind.UserWorkset);

            var pointCloudWSID = fwc.Where(x => x.Name.ToUpper().Contains("OINTCLOUD")).FirstOrDefault()?.Id;

            BL.CurrentCheckResults.PointCloudsAreInTheCorrectWS = true;
            if (pointCloudWSID != null && BL.CurrentPBIData.PointClouds.Any())
            {
                BL.CurrentCheckResults.PointCloudsAreInTheCorrectWS = !BL.CurrentPBIData.PointClouds.All(x => x.inst.WorksetId == pointCloudWSID);
            }
            hierarchyNode.SetGrade(BL.CurrentCheckResults.PointCloudsAreInTheCorrectWS ? 100 : 0);
        }

        private static void ResolveDWG(HierarchyNode hierarchyNode)
        {
            var PBIData = BL.CurrentPBIData;
            var checkResults = BL.CurrentCheckResults;

            BL.CurrentPBIData.LinkedCADFiles = GetLinkedCadFiles();

            foreach (var link in BL.CurrentPBIData.LinkedCADFiles)
            {
                BL.Logger.Debug("Revit link: " + link.Name);
            }

            checkResults.DWGPass = BL.CheckAnalizer.DwgCheckResult(BL.CurrentPBIData.LinkedCADFiles);

            hierarchyNode.SetGrade(checkResults.DWGPass ? 100 : 0);
        }

        private static void ResolveRevitLinks(HierarchyNode hierachyNode)
        {
            BL.CurrentPBIData.LinkedModels = GetLinkedModelsData();
            BL.CurrentCheckResults.RevitLinksCheck = BL.CheckAnalizer.RevitLinksCheckResults(BL.CurrentPBIData.LinkedModels);
            hierachyNode.SetGrade(BL.CurrentCheckResults.RevitLinksCheck ? 100 : 0);
        }

        private static List<RevitModelData> GetLinkedModelsData()
        {
            List<RevitModelData> resultList = new List<RevitModelData>();

            var links = new FilteredElementCollector(BL.CurrentDoc)
                    .OfClass(typeof(RevitLinkType)).ToElements().ToList()
                    .Cast<RevitLinkType>().ToList();

            var rvtInstances = new FilteredElementCollector(BL.CurrentDoc)
                   .OfClass(typeof(RevitLinkInstance))
                   .WhereElementIsNotElementType()
                   .Cast<RevitLinkInstance>();

            foreach (var link in links)
            {
                RevitLinkInstance instance = null;

                var instancesOptions = rvtInstances.Where(inst => inst.GetTypeId() == link.Id);

                if (!instancesOptions.Any())
                {
                    continue;
                }

                instance = instancesOptions.First();

                var refs = link.GetExternalResourceReferences();
                foreach (var r in refs)
                {
                    var info = r.Value.GetReferenceInformation();

                    if (info != null)
                    {
                        RevitModelData rmd = new RevitModelData();
                        rmd.Name = link.Name;
                        rmd.Description = "Revit link model";
                        rmd.Path = info.ContainsKey("ForgeDmItemUrn") ? info["ForgeDmItemUrn"] : "Local";
                        rmd.Region = info.ContainsKey("LinkedModelRegion") ? info["LinkedModelRegion"] : "Local";
                        rmd.ServerId = r.Value.ServerId;

                        if (info.ContainsKey("LinkedModelModelId"))
                        {
                            rmd.LinkedModelId = info["LinkedModelModelId"];
                        }
                        else
                        { 
                            rmd.LinkedModelId = "None";
                        }

                       rmd.IsOverlay = link.AttachmentType == AttachmentType.Overlay;
                        rmd.Workset = instance.WorksetId;
                        rmd.IsPinned = instance.Pinned;

                        resultList.Add(rmd);
                    }
                }
            }


            return resultList;
        }

        private static List<CadFileInfo> GetLinkedCadFiles()
        {
            List<CadFileInfo> res = new List<CadFileInfo>();

            var cadTypes = new FilteredElementCollector(BackGroundLayer.CurrentDoc)
                    .OfClass(typeof(CADLinkType))
                    .WhereElementIsElementType()
                    .Cast<CADLinkType>();

            var cadInstances = new FilteredElementCollector(BackGroundLayer.CurrentDoc)
                    .OfClass(typeof(ImportInstance))
                    .WhereElementIsNotElementType()
                    .Cast<ImportInstance>();

            foreach (var ct in cadTypes)
            {
                var instances = cadInstances.Where(x => x.GetTypeId() == ct.Id);

                if (!instances.Any())
                {
                    continue;
                }

                var instance = instances.First();

                bool isSkp = instance.Name?.EndsWith(".skp", StringComparison.OrdinalIgnoreCase) == true;

                if (isSkp)
                {
                    continue;
                }

                IDictionary<ExternalResourceType, ExternalResourceReference> refs;

                try
                {
                    refs = ct.GetExternalResourceReferences();
                }
                catch (Exception)
                {
                    CadFileInfo cfi = new CadFileInfo();
                    cfi.Name = ct.Name;
                    cfi.IsLink = false;
                    cfi.Path = "No path";
                    cfi.IsPinned = instance.Pinned;
                    cfi.WorkSetId =  instance.WorksetId;

                    res.Add(cfi);
                    continue;
                }

                foreach (var r in refs)
                {
                    var info = r.Value.GetReferenceInformation();
                    if (info != null)
                    {
                        CadFileInfo cfi = new CadFileInfo();
                        cfi.Name = ct.Name;

                        if (r.Value.InSessionPath != "")
                        {
                            cfi.Path = r.Value.InSessionPath;
                        }
                        else
                        {
                            if (info.ContainsKey("CDX_FILE_ID"))
                            {
                                cfi.Path = info["CDX_FILE_ID"];
                            }
                            else 
                            { 
                                cfi.Path = "Local";
                            }
                        }

                        cfi.IsPinned = instance.Pinned;
                        cfi.WorkSetId = instance.WorksetId;
                        cfi.IsLink = true;

                        res.Add(cfi);
                    }
                }
            }

            return res;

        }

        public static IEnumerable<(PointCloudInstance inst, PointCloudType type, string path)>
    GetPointCloudInstancesWithPaths()
        {
            var insts = new FilteredElementCollector(BL.CurrentDoc)
                .OfClass(typeof(PointCloudInstance))
                .WhereElementIsNotElementType()
                .Cast<PointCloudInstance>();

            foreach (var inst in insts)
            {
                var type = BL.CurrentDoc.GetElement(inst.GetTypeId()) as PointCloudType;

                var path = type?.GetPath().ToString();

                yield return (inst, type, path);
            }
        }

        public static (string, string) GetProjectNameAndNumber()
        {
            ProjectInfo pi = BackGroundLayer.CurrentDoc.ProjectInformation;
            if (pi != null)
            {
                var name = pi?.Name;
                var number = pi?.Number;

                return (name, number);
            }

            return ("", "");
        }

        private static ProjectLocationData GetPointLocation(string type)
        {
            bool typeBool = false;

            if (type == "SurveyPoint")
            {
                typeBool = true;
            }

            BasePoint projectBasePoint =
                new FilteredElementCollector(BackGroundLayer.CurrentDoc)
                    .OfClass(typeof(BasePoint))
                    .Cast<BasePoint>()
                    .First(bp => bp.IsShared == typeBool);


            ProjectLocationData res = new ProjectLocationData();

            double eastWest =
            projectBasePoint.get_Parameter(
                BuiltInParameter.BASEPOINT_EASTWEST_PARAM).AsDouble();

            double northSouth =
                projectBasePoint.get_Parameter(
                    BuiltInParameter.BASEPOINT_NORTHSOUTH_PARAM).AsDouble();

            double elevation =
                projectBasePoint.get_Parameter(
                    BuiltInParameter.BASEPOINT_ELEVATION_PARAM).AsDouble();


            res.EastWest = Math.Round(eastWest,5);
            res.NorthSouth = Math.Round(northSouth, 5);
            res.Elevation = Math.Round(elevation, 5);

            if (!typeBool)
            {
                double angleToTN =
               projectBasePoint.get_Parameter(
                   BuiltInParameter.BASEPOINT_ANGLETON_PARAM).AsDouble();
                res.AngleToTN = Math.Round(angleToTN,5);
            }
    
            return res;

        }

        private static List<View> GetWorkViewsOnSheets()
        {
            Document doc = BackGroundLayer.CurrentDoc;

            List<View> allViews = GetAllViewsOnProject();

            List<View> allWorkViews = new List<View>();

            foreach (var view in allViews)
            {
                try
                {
                    Parameter p = view.LookupParameter("VIEW_DrawingType");
                    if (p != null)
                    {
                        string value = p.AsString();
                        if (value != null && (value.ToLower() == "working" || value.ToLower() == "work"))
                        {
                            allWorkViews.Add(view);
                        }
                    }
                }
                catch (Exception)
                {
                    continue;
                }
            }

            var placedViewIds = GetPlacedViews();

            return allWorkViews
                .Where(v => placedViewIds.Contains(v.Id))
                .ToList();
        }

        private static List<View> GetSheetViewsNotOnSheets()
        {
            Document doc = BackGroundLayer.CurrentDoc;

            List<View> allViews = GetAllViewsOnProject();

            List<View> allSheetViews = GetAllSheetViews();

            var placedViewIds = GetPlacedViews();

            return allSheetViews
                .Where(v => !placedViewIds.Contains(v.Id))
                .ToList();
        }

        public static List<View> GetAllSheetViews()
        {
            List<View> allViews = GetAllViewsOnProject();

            List<View> allSheetViews = new List<View>();

            foreach (var view in allViews)
            {
                try
                {
                    Parameter p = view.LookupParameter("VIEW_DrawingType");
                    if (p != null)
                    {
                        string value = p.AsString();
                        if (value != null && value.ToLower() == "sheet")
                        {
                            allSheetViews.Add(view);
                        }
                    }
                }
                catch (Exception)
                {
                    continue;
                }
            }

            return allSheetViews;
        }

        private static List<FailureMessage> GetWarnings()
        {
            return BackGroundLayer.CurrentDoc.GetWarnings().ToList();
        }

        private static List<Family> GetInPlaceFamilies()
        {

            var inplaceFamilies = new FilteredElementCollector(BackGroundLayer.CurrentDoc)
                .OfClass(typeof(Family))
                .Cast<Family>()
                .Where(f => f.IsInPlace)
                .OrderBy(f => f.FamilyCategory != null ? f.FamilyCategory.Name : "")
                .ThenBy(f => f.Name)
                .ToList();

            return inplaceFamilies;
        }

        internal static List<MonitoringElementData> CopyMonitorElements()
        {

            List<MonitoringElementData> results = new List<MonitoringElementData>();

            // Collect all instance elements (non-types) and keep those that are monitoring
            var collector = new FilteredElementCollector(BackGroundLayer.CurrentDoc)
                .WhereElementIsNotElementType();

            var monitoring = collector
                .Where(e => e != null && e.IsMonitoringLinkElement())
                .ToList();

            IList<RevitLinkInstance> linkInstances =
                new FilteredElementCollector(BackGroundLayer.CurrentDoc)
                    .OfClass(typeof(RevitLinkInstance))
                    .Cast<RevitLinkInstance>()
                    .Where(li => li.GetLinkDocument() != null)
                    .ToList();

            if (!linkInstances.Any())
            {
                return results;
            }

            foreach (var item in monitoring)
            {
                var parameters = item.Parameters;

                ICollection<ElementId> monitoredIds = item.GetMonitoredLinkElementIds().Distinct().ToList();

                if (monitoredIds == null || monitoredIds.Count == 0)
                    continue;

                var monitoredLink = linkInstances.Where(x => x.Id == monitoredIds.First()).FirstOrDefault();

                if (monitoredLink == null)
                {
                    continue;
                }

                MonitoringElementData monitoringElement = new MonitoringElementData(item, monitoredLink);

                results.Add(monitoringElement);
            }

            return results;

        }

        internal static void WorkSetChecks(PowerBIData data)
        {
            ISettingDefiner worksetSettingDefiner = new WorksetSettingDefiner();
            var Reader = worksetSettingDefiner.Reader;

            var excelWorksets = Reader.GetRowDataList().Select(x => x as WorksetRowData).ToList();

            data.CurrentWorksets = GetWorksets();
            foreach (var workset in data.CurrentWorksets)
            {
                if (!excelWorksets.Any(x => x.GetName() == workset.Name))
                {
                    data.NonCompliantWorksets.Add(workset.Name);
                }
                else
                { 
                    data.CompliantWorksets.Add(workset.Name); 
                }
            }

            data.MissingWorksets = excelWorksets.Where(x => !data.CurrentWorksets.Any(y => y.Name == x.GetName())).Select(z => z.GetName()).ToList();
        }

        public static List<Workset> GetWorksets()
        {
            var fwc = new FilteredWorksetCollector(BackGroundLayer.CurrentDoc).OfKind(WorksetKind.UserWorkset);

            List<Workset> currentWS = fwc.ToList();

            return currentWS;
        }

        internal static void RunLevelChecks(PowerBIData data)
        {
            LevelsSettingsDefiner levelsSettingDefiner = new LevelsSettingsDefiner();
            var Reader = levelsSettingDefiner.LevelInstancesReader;

            data.CurrentLevelInstances = GetCurrentLevelInstancesAsRowData();

            var compliantLevelTypes = Reader.GetRowDataList().Select(x => x as LevelInstanceRowData).ToList();

            foreach (var levelInstance in data.CurrentLevelInstances)
            {
                if (compliantLevelTypes.Any(x => LevelInstanceRowData.Equality(levelInstance, x)))
                {
                    data.CompliantLevelInstances.Add(levelInstance.GetName());
                }
                else
                {
                    data.NotCompliantLevelInstances.Add(levelInstance);
                }
            }

            data.MissingLevelInstances = compliantLevelTypes.Where(x => !data.CurrentLevelInstances.Any(y => y.GetName() == x.GetName())).Select(z => z.GetName()).ToList();

        }

        private static List<LevelInstanceRowData> GetCurrentLevelInstancesAsRowData()
        {
            List<LevelInstanceRowData> result = new List<LevelInstanceRowData>();

            var levelInstances = RevitGeometryHelpers.GetAllLevelInstances();

            foreach (Level l in levelInstances)
            {
                result.Add(new LevelInstanceRowData(l));
            }
            return result;
        }

        private static List<GridInstanceRowData> GetCurrentGridInstancesAsRowData()
        {
            List<GridInstanceRowData> result = new List<GridInstanceRowData>();

            var gridInstances = RevitGeometryHelpers.GetAllGridInstances();

            foreach (Autodesk.Revit.DB.Grid gr in gridInstances)
            {
                result.Add(new GridInstanceRowData(gr));
            }
            return result;
        }

        internal static void RunGridChecks(PowerBIData data)
        {
            GridsSettingsDefiner gridsSettingDefiner = new GridsSettingsDefiner();
            var Reader = gridsSettingDefiner.GridInstancesReader;

            data.CurrentGridsInstances = DetectiveHelpers.GetCurrentGridInstancesAsRowData();

            var compliantGridTypes = Reader.GetRowDataList().Select(x => x as GridInstanceRowData).ToList();

            foreach (var gi in data.CurrentGridsInstances)
            {
                if (compliantGridTypes.Any(x => GridInstanceRowData.Equality(gi, x)))
                {
                    data.CompliantGridInstances.Add(gi.GetName());
                }
                else
                {
                    data.NotCompliantGridInstances.Add(gi);
                }
            }

            data.MissingGridInstances = compliantGridTypes.Where(x => !data.CurrentGridsInstances.Any(y => y.GetName() == x.GetName())).Select(z => z.GetName()).ToList();


        }

        private static double FileSizeCheck()
        {
            long size = TryGetRevitDocSizeBytes();
            double sizeInMB = Math.Round(size / 1_000_000.0, 2);

            return Math.Round(sizeInMB, 2);
        }

        public static long TryGetRevitDocSizeBytes()
        {
            Document doc = BackGroundLayer.CurrentDoc;

            var size = GetFileSizeBytes(doc);
            if (size >= 0) return size;

            size = GetCloudCachedFileSizeBytes(doc);
            if (size >= 0) return size;

            return -1; // unknown
        }
        public static long GetFileSizeBytes(Document doc)
        {
            var path = doc?.PathName;

            if (string.IsNullOrWhiteSpace(path) || path.Equals("UNTITLED", System.StringComparison.OrdinalIgnoreCase))
                return -1;

            if (System.IO.File.Exists(path))
                return new FileInfo(path).Length;

            return -1;
        }

        public static long GetCentralFileSizeBytes(Document doc)
        {
            var path = doc.PathName;
            if (string.IsNullOrWhiteSpace(path) || path.Equals("UNTITLED", System.StringComparison.OrdinalIgnoreCase))
                return -1;

            // Extract basic info without opening another doc
            using (var bfi = BasicFileInfo.Extract(path))
            {
                var central = bfi.CentralPath; // may be empty if not workshared/central
                if (!string.IsNullOrWhiteSpace(central) && File.Exists(central))
                    return new FileInfo(central).Length;
            }

            return -1;
        }

        public static long GetCloudCachedFileSizeBytes(Document doc)
        {
            var version = doc.Application.VersionNumber; // e.g. "2025"

            if (doc.IsWorkshared)
            {
                try
                {

                var fileName = doc.WorksharingCentralGUID + ".rvt";

                var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                var collaborationDir = Path.Combine(
                    localAppData,
                    "Autodesk",
                    "Revit",
                    "Autodesk Revit " + version,
                    "CollaborationCache"
                );

                if (!Directory.Exists(collaborationDir))
                    return -1;

                // Look for the cached file; Sobon suggests excluding "CentralCache" directory
                var file = Directory.GetFiles(collaborationDir, fileName, SearchOption.AllDirectories)
                    .FirstOrDefault(x => new FileInfo(x).Directory?.Name != "CentralCache");

                if (file == null || !File.Exists(file))
                    return -1;

                return new FileInfo(file).Length;

                }
                catch (Exception)
                {
                    return -1; 
                }
            }

            return 0;
        }


        public static bool TryGetApsIds(
            out Guid projectId,
            out Guid modelId)
        {
            projectId = Guid.Empty;
            modelId = Guid.Empty;

            if (!BackGroundLayer.CurrentDoc.IsWorkshared)
                return false;

            ModelPath mp = BackGroundLayer.CurrentDoc.GetWorksharingCentralModelPath();
            if (!mp.CloudPath)
                return false;

            projectId = mp.GetProjectGUID(); // ✅ APS project_id
            modelId = mp.GetModelGUID();   // ✅ APS model id

            return true;
        }


        public static async Task<string> GetTwoLeggedTokenAsync(
            string clientId,
            string clientSecret,
            string scopes = "data:read")
        {

            HttpClient _http = new HttpClient();

        var content = new FormUrlEncodedContent(new[]
            {
            new KeyValuePair<string, string>("grant_type", "client_credentials"),
            new KeyValuePair<string, string>("client_id", clientId),
            new KeyValuePair<string, string>("client_secret", clientSecret),
            new KeyValuePair<string, string>("scope", scopes)
        });

            var response = await _http.PostAsync(
                "https://developer.api.autodesk.com/authentication/v2/token",
                content);

            response.EnsureSuccessStatusCode();

            var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            return doc.RootElement.GetProperty("access_token").GetString();
        }


        public static async Task<AccProjectInfo> GetProjectNameAsync(
                string accessToken,
                string hubId,
                Guid projectId)
        {
            HttpClient _http = new HttpClient();

            string url =
                $"https://developer.api.autodesk.com/project/v1/hubs/{hubId}/projects/{projectId}";

            var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", accessToken);

            var response = await _http.SendAsync(request);
            response.EnsureSuccessStatusCode();

            var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());


            foreach (var proj in json.RootElement.EnumerateArray())
            {
                // project id is typically "id" in the ACC Admin API project objects
                if (proj.TryGetProperty("id", out var idProp) &&
                    Guid.TryParse(idProp.GetString(), out var idGuid) &&
                    idGuid == projectId)
                {
                    var name = proj.TryGetProperty("name", out var nameProp) ? nameProp.GetString() : null;
                    var job = proj.TryGetProperty("jobNumber", out var jobProp) ? jobProp.GetString() : null;

                    return new AccProjectInfo
                    {
                        Name = name ?? "",
                        JobNumber = job
                    };
                }
            }
            return null;

        }

        public static async Task<(string Name, string Number)> GetAccProjectNameAndNumberAsync(
           string accessToken,
           string projectId)
        {
            var http = new HttpClient();
            http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

            var url = $"https://developer.api.autodesk.com/construction/admin/v1/projects/{projectId}";
            var json = await http.GetStringAsync(url);

            var dto = System.Text.Json.JsonSerializer.Deserialize<AccProjectDto>(json);
            return (dto?.name ?? "", dto?.jobNumber ?? "");
        }

        public class AccProjectDto
        {
            public string name { get; set; }
            public string jobNumber { get; set; }
        }

        private static (string, string) GetProjectNameAndNumberACC()
        {

            TryGetApsIds(out Guid projectId, out Guid modelId);

            var clientId = Environment.GetEnvironmentVariable("ACC_CLIENT_ID");
            var clientSecret = Environment.GetEnvironmentVariable("ACC_CLIENT_SECRET");
            var hubId = Environment.GetEnvironmentVariable("ACC_HUB_ID");

            var token = GetTwoLeggedTokenAsync(
               clientId,
                clientSecret,
                "account:read project:read").Result;

            var projectName = GetProjectNameAsync(token, BackGroundLayer.AccHubId, projectId).Result;

            if (projectName != null)
            {
                return (projectName.Name, projectName.JobNumber);
            }

            return ("", "");
        }

        private static int GetElementCount()
        {
            return GetAllModelElements().Count();
        }


        public static IList<Element> GetAllModelElements()
        {
            var collector = new FilteredElementCollector(BL.CurrentDoc)
                .WhereElementIsNotElementType();

            return collector.ToElements();
        }

        public static string FromBoolToPass(bool b)
        { 
            return b ? "Pass" : "Fail";
        }

        public static string CheckVisibleName(string s)
        {
            switch (s)
            {
                case "IsScheduleBrowserOrganizationCompliant":
                    return "Schedule Organization";
                case "IsViewBrowserOrganizationCompliant":
                    return "View Organization";
                case "IsSheetBrowserOrganizationCompliant":
                    return "Sheet Organization";
                case "DWGPass":
                    return "AutoCAD";
                case "RevitLinksCheck":
                    return "Revit";
                case "ImagesCheckResult":
                    return "Images";
                case "AreLineStylesCompliant":
                    return "Line Styles";
                case "AreLinePatternsCompliant":
                    return "Line Patterns";
                case "AreFillRegionTypesCompliant":
                    return "Fill Regions";
                case "AreFillPatternsTypesCompliant":
                    return "Fill Patterns";
                case "AreTextNotesTypesCompliant":
                    return "Text Notes Types";
                case "AreDimensionsTypesCompliant":
                    return "Dimension Types";
                case "AllGenericModelsAreCompliant":
                    return "Generic Models";
                case "HasNoDuplicatedElements":
                    return "Duplicated Elements";
                case "HasNoMirroredElements":
                        return "Mirrored Elements";
                case "AreDetailGroupsCompliant":
                    return "Detail Groups";
                case "AreModelGroupsCompliant":
                    return "Model Groups";
                case "SkpCheckResult":
                    return "SketchUp";
                default:
                    return s;
            }
        }

        internal static Enums.ObjectStyleType GetObjectStyleType(Category objStyle)
        {
            switch (objStyle.CategoryType)
            {
                case CategoryType.Model:
                    return Enums.ObjectStyleType.ModelObjects;
                case CategoryType.Annotation:
                    return Enums.ObjectStyleType.AnnotationObjects;
                case CategoryType.AnalyticalModel:
                    return Enums.ObjectStyleType.AnalyticalModelObjects;
                default:
                    return Enums.ObjectStyleType.ModelObjects;
            }
        }

        internal static Enums.RevitYear GetRevitVersion(string versionNumber)
        {
            if (versionNumber.Contains("2024"))
            {
                return Enums.RevitYear.R2024;
            }
            return Enums.RevitYear.R2025;
        }

        public static string GetRevitLinkPath(RevitLinkInstance linkInstance)
        {
            if (linkInstance == null)
                return null;

            Document doc = linkInstance.Document;

            RevitLinkType linkType =
                doc.GetElement(linkInstance.GetTypeId()) as RevitLinkType;

            if (linkType == null)
                return null;
            try
            {
                ExternalFileReference extRef =linkType.GetExternalFileReference();
            }
            catch (Exception e)
            {
                return string.Empty;
            }

            return string.Empty;
            /*
            if (extRef == null)
                return null;

            ModelPath modelPath = extRef.GetPath();

            if (modelPath == null)
                return null;

            if (modelPath.CloudPath)
            {
                Guid projectGuid = modelPath.GetProjectGUID();
                Guid modelGuid = modelPath.GetModelGUID();

                return $"Cloud: Project={projectGuid}, Model={modelGuid}";
            }

            return ModelPathUtils.ConvertModelPathToUserVisiblePath(modelPath);
            */
        }

    }
}
