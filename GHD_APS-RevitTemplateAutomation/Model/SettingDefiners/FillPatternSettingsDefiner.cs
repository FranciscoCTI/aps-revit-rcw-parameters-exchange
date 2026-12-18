using Autodesk.Revit.DB;
using GHD_RevitTemplateAutomation.Models;
using GHD_RevitTemplateAutomation.RevitShared.Helpers;
using GHD_RevitTemplateAutomation.RevitShared.Interfaces;
using NPOI.Util;
using System;
using System.Collections.Generic;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.ExceptionServices;
using static GHD_RevitTemplateAutomation.Helpers.Enums;
using static Microsoft.IO.RecyclableMemoryStreamManager;

namespace GHD_RevitTemplateAutomation.RevitShared.Models
{
    public class FillPatternSettingsDefiner : BaseSettingsDefiner
    {
        public List<ElementType> ValidTickMarks = new List<ElementType>();

        public FillPatternSettingsDefiner()
        {
            Reader = new FillPatternExcelReader(BackGroundLayer.ContentFolder);
            Reader.GetExcelInformation(16);
            SettingType = RevitSetting.FillPatterns;
        }

        public override void SetStuff(string v)
        {
            //Get all fill patterns
            var currentFpsRaw = GetAllFillPatternTypes(BackGroundLayer.CurrentDoc);

            var currentFP = GetAllFillPatternsAsRD(currentFpsRaw);
            //Get valid fill patterns

            var onlyCustom = currentFP.Where(x => x.FillPatternType == FillPatternType.Custom);

            var solidFillPat = currentFpsRaw.First(x => x.Name.ToUpper() == "<SOLID FILL>");
            currentFpsRaw.Remove(solidFillPat);

            var validFps = Reader.GetRowDataList().Select(x => x as FillPatternRowData);

            List<FillPatternRowData> processedListOfCompliantFillPatterns = DetectiveHelpers.ProcessListOfCompliantFillPatterns(validFps);

            //Foreach, check if exists, if not create
            foreach (var item in processedListOfCompliantFillPatterns)
            {
                if (item.FillPatternType == FillPatternType.BuiltIn)
                {
                    continue;
                }

                if (!currentFP.Any(x => x.GetName() == item.GetName() && item.DraftingOrModel == x.DraftingOrModel))
                {
                    CreateNewFillPatternType(item, onlyCustom.Select(x => x.Element).ToList());

                }
                else
                {
                    //If pattern exists, set the values
                    var currentPat = currentFP.Where(x => x.GetName() == item.GetName()).First();

                    if (item.FillPatternType == FillPatternType.Custom && currentPat.Element.GetFillPattern().GridCount < 3)
                    {
                        using (Transaction t = new Transaction(BackGroundLayer.CurrentDoc, "Redo pattern"))
                        {
                            t.Start();

                            BackGroundLayer.CurrentDoc.Delete(currentPat.Element.Id);

                            t.Commit();

                            CreateNewFillPatternType(item, onlyCustom.Select(x => x.Element).ToList());

                        }

                    }
                    else
                    {
                        SetPatternValues(currentPat, item);
                    }
                }
            }

            //Reassign non compliant fillpatterns
            var patternsToReassign = currentFP.Where(x => !processedListOfCompliantFillPatterns.Any(y => y.GetName() == x.GetName())).ToList();

            //Removed unused fillpatterns
            foreach (var patToRe in patternsToReassign)
            {
                if (patToRe.FillPatternType == FillPatternType.BuiltIn)
                {
                    continue;
                }

                using (Transaction t = new Transaction(BackGroundLayer.CurrentDoc, "Removing fillPatterns"))
                {

                    try
                    {
                        t.Start();
                        var res = BackGroundLayer.CurrentDoc.Delete(patToRe.Element.Id);

                        if (res == null || res.Count() > 1)
                        {
                            t.RollBack();
                        }
                        else
                        {
                            t.Commit();
                        }

                    }
                    catch (Exception)
                    {
                        t.RollBack();
                    }
                }
            }

            currentFpsRaw = GetAllFillPatternTypes(BackGroundLayer.CurrentDoc);
            currentFP = GetAllFillPatternsAsRD(currentFpsRaw);
        }

        private void ReplaceAllFillPatterns(List<FillPatternRowData> patternsToReassign, FillPatternRowData newAssDraftingPat, FillPatternRowData newAssModelPat)
        {
            ReplaceAllInViews(patternsToReassign, newAssDraftingPat, newAssModelPat);
        }

        private void ReplaceFillPattern(FillPatternRowData item, FillPatternRowData solidFill)
        {
            ReplaceFillPatternInMaterial(item, solidFill);
            ReplaceFillPatternInFilledRegions(item, solidFill);
            ReplaceInViews(item, solidFill);
            ReplaceFillPatternByCategory(item, solidFill);


        }

        private static bool IsValidViewForOverrides(View view, bool includeTemplateViews)
        {
            if (view == null) return false;
            if (view.ViewType == ViewType.ProjectBrowser) return false;
            if (view.ViewType == ViewType.SystemBrowser) return false;
            if (view.ViewType == ViewType.Internal) return false;
            if (!includeTemplateViews && view.IsTemplate) return false;
            if (view.ViewType == ViewType.Schedule) return false;
            if (view.ViewType == ViewType.ColumnSchedule) return false;
            if (view.ViewType == ViewType.PanelSchedule) return false;

            return true;
        }

        private void ReplaceInViews(FillPatternRowData item, FillPatternRowData solidFill)
        {
            var views = new FilteredElementCollector(BackGroundLayer.CurrentDoc)
                .OfClass(typeof(View))
                .Cast<View>()
                .Where(v => IsValidViewForOverrides(v, true))
                .ToList();

            var oldPatternId = item.Element.Id;
            var newPatternId = solidFill.Element.Id;

            Document doc = BackGroundLayer.CurrentDoc;

            foreach (View view in views)
            {
                ReplaceInViewFilterOverrides(view, oldPatternId, newPatternId);

                ReplaceInViewCategoryOverrides(doc, view, oldPatternId, newPatternId);

                ReplaceInViewElementOverrides(doc, view, oldPatternId, newPatternId);
            }
        }

        private void ReplaceAllInViews(List<FillPatternRowData> items, FillPatternRowData solidFill, FillPatternRowData newAssModelPat)
        {
            var views = new FilteredElementCollector(BackGroundLayer.CurrentDoc)
                .OfClass(typeof(View))
                .Cast<View>()
                .Where(v => IsValidViewForOverrides(v, false))
                .ToList();

            foreach (View view in views)
            {
                foreach (var fillPatItem in items)
                {
                    var oldPatternId = fillPatItem.Element.Id;
                    var newPatternId = fillPatItem.Element.GetFillPattern().Target == FillPatternTarget.Drafting ? solidFill.Element.Id : newAssModelPat.Element.Id;

                    Document doc = BackGroundLayer.CurrentDoc;

                    ReplaceInViewFilterOverrides(view, oldPatternId, newPatternId);

                    ReplaceInViewCategoryOverrides(doc, view, oldPatternId, newPatternId);

                    ReplaceInViewElementOverrides(doc, view, oldPatternId, newPatternId);
                }
            }
        }

        private static void ReplaceInViewFilterOverrides(
    View view,
    ElementId oldPatternId,
    ElementId newPatternId)
        {
            ICollection<ElementId> filterIds;

            try
            {
                filterIds = view.GetFilters();
            }
            catch
            {
                return;
            }

            foreach (ElementId filterId in filterIds)
            {
                try
                {
                    OverrideGraphicSettings ogs = view.GetFilterOverrides(filterId);
                    OverrideGraphicSettings updated = ReplaceInOverrideGraphicSettings(
                        ogs,
                        oldPatternId,
                        newPatternId,
                        out bool touched);

                    if (!touched)
                        continue;

                    view.SetFilterOverrides(filterId, updated);



                    string filterName = view.Document.GetElement(filterId)?.Name ?? filterId.Value.ToString();


                }
                catch (Exception ex)
                {

                }
            }
        }

        private static void ReplaceInViewCategoryOverrides(
            Document doc,
            View view,
            ElementId oldPatternId,
            ElementId newPatternId)
        {
            foreach (Category category in GetAllCategories(doc))
            {
                if (category == null)
                    continue;

                ElementId categoryId = category.Id;

                try
                {
                    OverrideGraphicSettings ogs = view.GetCategoryOverrides(categoryId);
                    OverrideGraphicSettings updated = ReplaceInOverrideGraphicSettings(
                        ogs,
                        oldPatternId,
                        newPatternId,
                        out bool touched);

                    if (!touched)
                        continue;

                    view.SetCategoryOverrides(categoryId, updated);
                }
                catch
                {
                    // Many categories are not valid for overrides in certain views.
                    // Keep this silent to avoid noisy reports.
                }
            }
        }

        private static void ReplaceInViewElementOverrides(
            Document doc,
            View view,
            ElementId oldPatternId,
            ElementId newPatternId)
        {
            List<ElementId> elementIds;

            try
            {
                var collector = new FilteredElementCollector(doc, view.Id)
                    .WhereElementIsNotElementType();

                elementIds = collector
                    .Select(e => e.Id)
                    .ToList();
            }
            catch
            {
                return;
            }

            foreach (ElementId elementId in elementIds)
            {
                try
                {
                    OverrideGraphicSettings ogs = view.GetElementOverrides(elementId);
                    OverrideGraphicSettings updated = ReplaceInOverrideGraphicSettings(
                        ogs,
                        oldPatternId,
                        newPatternId,
                        out bool touched);

                    if (!touched)
                        continue;

                    view.SetElementOverrides(elementId, updated);

                    Element e = doc.GetElement(elementId);


                }
                catch (Exception ex)
                {

                }
            }
        }

        private static OverrideGraphicSettings ReplaceInOverrideGraphicSettings(
      OverrideGraphicSettings source,
      ElementId oldPatternId,
      ElementId newPatternId,
      out bool touched)
        {
            touched = false;

            var updated = new OverrideGraphicSettings(source);

            if (source.SurfaceForegroundPatternId == oldPatternId)
            {
                updated.SetSurfaceForegroundPatternId(newPatternId);
                touched = true;
            }

            if (source.SurfaceBackgroundPatternId == oldPatternId)
            {
                updated.SetSurfaceBackgroundPatternId(newPatternId);
                touched = true;
            }

            if (source.CutForegroundPatternId == oldPatternId)
            {
                updated.SetCutForegroundPatternId(newPatternId);
                touched = true;
            }

            if (source.CutBackgroundPatternId == oldPatternId)
            {
                updated.SetCutBackgroundPatternId(newPatternId);
                touched = true;
            }

            return updated;
        }

        private static IEnumerable<Category> GetAllCategories(Document doc)
        {
            foreach (Category category in doc.Settings.Categories)
            {
                yield return category;

                foreach (Category subCategory in GetSubCategories(category))
                    yield return subCategory;
            }
        }

        private static IEnumerable<Category> GetSubCategories(Category category)
        {
            if (category?.SubCategories == null)
                yield break;

            foreach (Category sub in category.SubCategories)
            {
                yield return sub;

                foreach (Category nested in GetSubCategories(sub))
                    yield return nested;
            }
        }

        private void ReplaceFillPatternByCategory(FillPatternRowData item, FillPatternRowData solidFill)
        {
            /*
            Categories cats = BackGroundLayer.CurrentDoc.Settings.Categories;

            foreach (Category cat in cats)
            {
               

                CategoryFillPatternData data = cat.GetFillPattern();

                if (data.ForegroundPatternId == oldPatternId)
                {
                    data.ForegroundPatternId = newPatternId;
                    walls.SetFillPattern(data);
                }
            }
            */
        }

        private void ReplaceFillPatternInMaterial(FillPatternRowData item, FillPatternRowData solidFill)
        {

            var materials = new FilteredElementCollector(BackGroundLayer.CurrentDoc)
                    .OfClass(typeof(Material))
                    .Cast<Material>();

            using (var t = new Transaction(BackGroundLayer.CurrentDoc, "Replace material patterns"))
            {
                t.Start();

                foreach (var mat in materials)
                {
                    // Surface foreground pattern
                    if (mat.SurfaceForegroundPatternId == item.Element.Id)
                    {
                        mat.SurfaceForegroundPatternId = solidFill.Element.Id;
                    }

                    // Surface background pattern
                    if (mat.SurfaceBackgroundPatternId == item.Element.Id)
                    {
                        mat.SurfaceBackgroundPatternId = solidFill.Element.Id;
                    }

                    // Cut foreground
                    if (mat.CutForegroundPatternId == item.Element.Id)
                    {
                        mat.CutForegroundPatternId = solidFill.Element.Id;
                    }

                    // Cut background
                    if (mat.CutBackgroundPatternId == item.Element.Id)
                    {
                        mat.CutBackgroundPatternId = solidFill.Element.Id;
                    }
                }

                t.Commit();
            }
        }

        private void ReplaceFillPatternInFilledRegions(FillPatternRowData item, FillPatternRowData solidFill)
        {

            var regionTypes = new FilteredElementCollector(BackGroundLayer.CurrentDoc)
                .OfClass(typeof(FilledRegionType))
                .Cast<FilledRegionType>();

            using (Transaction t = new Transaction(BackGroundLayer.CurrentDoc, "Replace region patterns"))
            {
                t.Start();

                foreach (var type in regionTypes)
                {
                    if (type.ForegroundPatternId == item.Element.Id)
                    {
                        type.ForegroundPatternId = solidFill.Element.Id;
                    }

                    if (type.BackgroundPatternId == item.Element.Id)
                    {
                        type.BackgroundPatternId = solidFill.Element.Id;
                    }
                }

                t.Commit();
            }

        }

        private void SetPatternValues(FillPatternRowData currentPat, FillPatternRowData item)
        {
            using (Transaction tx = new Transaction(BackGroundLayer.CurrentDoc, "Set fill Pattern"))
            {
                tx.Start();

                var currentElem = currentPat.Element;
                var fillPattern = currentElem.GetFillPattern();

                List<FillGrid> grids = new List<FillGrid>();

                // Define grid(s) (this is the actual hatch geometry)
                FillGrid grid1 = new FillGrid();
                grid1.Angle = UnitUtils.ConvertToInternalUnits(item.LinesAngle, UnitTypeId.Degrees);
                grid1.Offset = item.LinesSpacing1;
                grids.Add(grid1);

                if (item.LinesSpacing2 != 0)
                {
                    FillGrid grid2 = new FillGrid();
                    grid2.Angle = UnitUtils.ConvertToInternalUnits(item.LinesAngle, UnitTypeId.Degrees);   // vertical lines
                    grid2.Offset = item.LinesSpacing2;
                    grids.Add(grid2);
                }

                fillPattern.SetFillGrids(grids);

                tx.Commit();
            }
        }

        private void CreateNewFillPatternType(FillPatternRowData item, List<FillPatternElement> defaultFpes)
        {

            using (Transaction tx = new Transaction(BackGroundLayer.CurrentDoc, "Create Fill Pattern"))
            {
                tx.Start();

                var target = item.DraftingOrModel == FillPatternDraftingOrModel.Drafting ? FillPatternTarget.Drafting : FillPatternTarget.Model;

                // Define the pattern
                FillPattern pattern = new FillPattern(
                    item.GetName(),
                    target,
                    FillPatternHostOrientation.ToView
                );

                if (item.FillPatternType == FillPatternType.Basic)
                {
                    List<FillGrid> grids = new List<FillGrid>();

                    // Define grid(s) (this is the actual hatch geometry)
                    FillGrid grid1 = new FillGrid();
                    grid1.Angle = UnitUtils.ConvertToInternalUnits(item.LinesAngle, UnitTypeId.Degrees);
                    grid1.Offset = UnitUtils.ConvertToInternalUnits(item.LinesSpacing1, UnitTypeId.Millimeters);
                    grids.Add(grid1);

                    if (item.LinesSpacing2 != 0)
                    {
                        FillGrid grid2 = new FillGrid();
                        grid2.Angle = UnitUtils.ConvertToInternalUnits(item.LinesAngle + 90, UnitTypeId.Degrees);
                        grid2.Offset = UnitUtils.ConvertToInternalUnits(item.LinesSpacing2, UnitTypeId.Millimeters); ;
                        grids.Add(grid2);
                    }

                    pattern.SetFillGrids(grids);

                    try
                    {
                        // Create element in the document
                        FillPatternElement fpe = FillPatternElement.Create(BackGroundLayer.CurrentDoc, pattern);
                    }
                    catch (Exception)
                    {

                    }

                }
                else if (item.FillPatternType == FillPatternType.Custom)
                {
                    try
                    {
                        FillPatternElement defaultFpe = null;

                        int lower = 1000000;

                        foreach (var itemfpe in defaultFpes)
                        {
                            if ((int)itemfpe.Id.Value < lower)
                            {
                                lower = (int)itemfpe.Id.Value;
                            }
                        }

                        defaultFpe = defaultFpes.Where(x => (int)x.Id.Value == lower).First();

                        var fillPatternInternalData = defaultFpe.GetFillPattern();

                        if (item.DraftingOrModel == FillPatternDraftingOrModel.Model)
                        {
                            fillPatternInternalData.Target = FillPatternTarget.Model;
                        }
                        else
                        {
                            fillPatternInternalData.Target = FillPatternTarget.Drafting;
                        }

                        IList<FillGrid> emptyGrids = new List<FillGrid>();
                        FillGrid fg = new FillGrid
                        {
                            Origin = new UV(0, 0),
                            Angle = 0,
                            Offset = 10,
                            Shift = 10.0
                        };
                        emptyGrids.Add(fg);
                        fillPatternInternalData.SetFillGrids(emptyGrids);

                        FillPattern copied = new FillPattern(fillPatternInternalData);

                        copied.Name = item.GetName();

                        FillPatternElement fpe = FillPatternElement.Create(BackGroundLayer.CurrentDoc, copied);

                    }
                    catch (Exception)
                    {

                    }

                }

                tx.Commit();
            }

        }

        public override void RemoveUnused()
        {


        }

        internal IList<FillPatternRowData> GetAllFillPatternsAsRD(
            List<FillPatternElement> allFillPatternTypes)
        {

            List<FillPatternRowData> result = new List<FillPatternRowData>();
            foreach (FillPatternElement frt in allFillPatternTypes)
            {
                FillPatternRowData fprd = new FillPatternRowData(frt);

                if (fprd.Element != null)
                {
                    result.Add(fprd);
                }
            }

            return result;
        }

        public List<FillPatternElement> GetAllFillPatternTypes(Document doc)
        {
            if (doc == null) throw new ArgumentNullException(nameof(doc));

            return new FilteredElementCollector(doc)
                .OfClass(typeof(FillPatternElement))
                .Cast<FillPatternElement>()
                .ToList();
        }

        public static bool TryLoadPatternByName(Document doc, string patPath, string patternName, out FillPatternElement element)
        {
            element = null;

            if (doc == null || string.IsNullOrWhiteSpace(patPath) || string.IsNullOrWhiteSpace(patternName))
                return false;

            if (!File.Exists(patPath))
                return false;

            // Already in project?
            element = new FilteredElementCollector(doc)
                .OfClass(typeof(FillPatternElement))
                .Cast<FillPatternElement>()
                .FirstOrDefault(x => x.Name.Equals(patternName, StringComparison.OrdinalIgnoreCase));

            if (element != null)
                return true;

            var lines = File.ReadAllLines(patPath);

            string currentName = null;
            string units = null;
            FillPatternTarget target = FillPatternTarget.Drafting;
            var grids = new List<FillGrid>();
            bool capture = false;

            foreach (string raw in lines)
            {
                string line = raw?.Trim();
                if (string.IsNullOrWhiteSpace(line))
                    continue;

                if (line.StartsWith("*"))
                {
                    // End of the captured block
                    if (capture) break;

                    string header = line.Substring(1);
                    int comma = header.IndexOf(',');
                    currentName = comma >= 0 ? header.Substring(0, comma).Trim() : header.Trim();
                    capture = currentName.Equals(patternName, StringComparison.OrdinalIgnoreCase);

                    // reset block state
                    units = null;
                    target = FillPatternTarget.Drafting;
                    grids.Clear();
                    continue;
                }

                if (!capture)
                    continue;

                if (line.StartsWith(";"))
                {
                    string upper = line.ToUpperInvariant();

                    if (upper.StartsWith(";%TYPE="))
                    {
                        string val = line.Substring(line.IndexOf('=') + 1).Trim();
                        target = val.Equals("MODEL", StringComparison.OrdinalIgnoreCase)
                            ? FillPatternTarget.Model
                            : FillPatternTarget.Drafting;
                    }
                    else if (upper.StartsWith(";%UNITS="))
                    {
                        units = line.Substring(line.IndexOf('=') + 1).Trim().ToUpperInvariant();
                    }

                    continue;
                }

                var parts = line.Split(',')
                                .Select(x => x.Trim())
                                .Where(x => !string.IsNullOrWhiteSpace(x))
                                .ToList();

                if (parts.Count < 5)
                    continue;

                double factor = units == "MM" ? 1.0 / 304.8 : 1.0;

                double angleDeg = double.Parse(parts[0], CultureInfo.InvariantCulture);
                double xOrigin = double.Parse(parts[1], CultureInfo.InvariantCulture) * factor;
                double yOrigin = double.Parse(parts[2], CultureInfo.InvariantCulture) * factor;
                double shift = double.Parse(parts[3], CultureInfo.InvariantCulture) * factor;
                double offset = double.Parse(parts[4], CultureInfo.InvariantCulture) * factor;

                var grid = new FillGrid
                {
                    Angle = Math.PI * angleDeg / 180.0,
                    Origin = new UV(xOrigin, yOrigin),
                    Shift = shift,
                    Offset = offset
                };

                if (parts.Count > 5)
                {
                    var segs = parts.Skip(5)
                        .Select(x => double.Parse(x, CultureInfo.InvariantCulture) * factor)
                        .ToList();

                    grid.SetSegments(segs);
                }

                grids.Add(grid);
            }

            if (!capture || currentName == null || grids.Count == 0)
                return false;

            var fp = new FillPattern(currentName, target, FillPatternHostOrientation.ToHost);
            fp.SetFillGrids(grids);
            /*
            using (var tx = new Transaction(doc, $"Load PAT pattern '{currentName}'"))
            {
                tx.Start();*/
            element = FillPatternElement.Create(doc, fp);
            /*
                tx.Commit();
            }*/

            return true;
        }
    }
}