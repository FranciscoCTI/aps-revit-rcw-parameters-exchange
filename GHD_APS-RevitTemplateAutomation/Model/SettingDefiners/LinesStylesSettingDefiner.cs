using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using GHD_RevitTemplateAutomation.Models;
using GHD_RevitTemplateAutomation.RevitShared.Helpers;
using GHD_RevitTemplateAutomation.RevitShared.Interfaces;
using GHD_RevitTemplateAutomation.RevitShared.Models;
using NPOI.SS.UserModel;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using static GHD_RevitTemplateAutomation.Helpers.Enums;

namespace GHD_RevitTemplateAutomation.EventHandlers
{
    public class LinesStylesDefiner : BaseSettingsDefiner
    {
        public LinesStylesDefiner()
        {
            Reader = new LinesExcelReader(BackGroundLayer.ContentFolder);
            Reader.GetExcelInformation(2);
            SettingType = RevitSetting.LineStyles;
        }

        public override void SetStuff(string v)
        {
            BackGroundLayer.Logger.Info("Setting line styles...");

            //Define line styles
            List<LineStyleRowData> lineStyleRows = Reader.GetRowDataList().FindAll(r => r is LineStyleRowData).Select(x => x as LineStyleRowData).ToList();

            List<LinePatternRowData> patternRows = Reader.GetRowDataList().FindAll(r => r is LinePatternRowData).Select(y => y as LinePatternRowData).ToList();

            List<LineStyleRowData> processedListOfCompliantLineStyles = DetectiveHelpers.ProcessListOfCompliantLineStyles(lineStyleRows);

            DefineLineStyles(lineStyleRows);

            #region Remove not used and map lineStyles

            List<string> validLineStylesNames = processedListOfCompliantLineStyles.Select(x => x.GetName()).ToList();

            List<Category> allLineStyles = GetExistingLineStyles();

            var lineStylesToRemove = allLineStyles
                .Where(x => !validLineStylesNames
                .Any(y => y == x.Name))
                .ToList();

            var lstrEIds = lineStylesToRemove
                .Select(x => x.Id)
                .ToList();

            var defLineStyle = allLineStyles
                .FirstOrDefault(x => validLineStylesNames.Contains(x.Name)).GetGraphicsStyle(GraphicsStyleType.Projection);

            ReplaceLineStyleOnCurves(BackGroundLayer.CurrentDoc, lstrEIds, defLineStyle);

            RemoveNotUsedLineStyles(lineStylesToRemove);

            #endregion

            //Set the section lines annotation category
            SetSectionLines();
        }

        private void RemoveNotUsedLineStyles(List<Category> lineStylesToRemove)
        {
            int deleted = 0;

            Transaction t = new Transaction(BackGroundLayer.CurrentDoc, "Removing line patterns not used");
            t.Start();

            foreach (Category cat in lineStylesToRemove)
            {
                try
                {
                    var res = BackGroundLayer.CurrentDoc.Delete(cat.Id);

                    if (res.Count > 0)
                    {
                        ++deleted;
                    }
                }
                catch (Exception)
                {
                    //Element not found
                }
            }
            t.Commit();

            Debug.WriteLine(string.Format("The application removed {0} line styles", deleted));
        }

        public void ReplaceLineStyleOnCurves(
            Document doc,
            ICollection<ElementId> lineStyleIdsToRemove,
            GraphicsStyle replacementStyle)
        {
            var curves = new FilteredElementCollector(doc)
                .OfClass(typeof(CurveElement))
                .Cast<CurveElement>().ToList();

            foreach (CurveElement curve in curves)
            {
                if (curve is CurveElement)
                {
                    GraphicsStyle currentStyle = curve.LineStyle as GraphicsStyle;
                    if (currentStyle == null) continue;

                    if (lineStyleIdsToRemove.Contains(currentStyle.Id))
                    {
                        curve.LineStyle = replacementStyle;
                    }
                }
            }
        }

        private void SetSectionLines()
        {
            using (Transaction t = new Transaction(BackGroundLayer.CurrentDoc, "Set Section Line Pattern"))
            {
                t.Start();

                Category sectionsCategory =
                    Category.GetCategory(BackGroundLayer.CurrentDoc, BuiltInCategory.OST_SectionLine);

                if (sectionsCategory == null)
                    Debug.WriteLine("Section Lines subcategory not found.");

                sectionsCategory.SetLinePatternId(
                    LinePatternElement.GetSolidPatternId(),
                    GraphicsStyleType.Projection);

                t.Commit();
            }
        }

        private void DefineLineStyles(List<LineStyleRowData> lineStyleRows)
        {
            BackGroundLayer.Logger.Info("Starting setting line styles");

            var existingLineStyles = GetExistingLineStyles();

            using (Transaction t = new Transaction(BackGroundLayer.CurrentDoc, "Create Line Patterns"))
            {
                t.Start();

                Category style = null;

                foreach (LineStyleRowData data in lineStyleRows)
                {
                    existingLineStyles = GetExistingLineStyles();

                    LineStyleRowData lsrd = (LineStyleRowData)data;

                    if (lsrd.GetName() == "<Invisible>")
                    {
                        continue;
                    }

                    if (existingLineStyles.Any(x => x.Name.Trim() == lsrd.GetName().Trim()))
                    {
                        style = existingLineStyles
                            .FirstOrDefault(x => x.Name.Trim() == lsrd.GetName().Trim());
                        BackGroundLayer.Logger.Info("Line style " + lsrd.GetName() + " already exists, it will be updated with the new properties.");
                    }
                    else
                    {
                        var categories = BackGroundLayer.CurrentDoc.Settings.Categories;
                        Category linesCat = categories.get_Item(BuiltInCategory.OST_Lines);
                        style = categories.NewSubcategory(linesCat, lsrd.GetName());

                        BackGroundLayer.Logger.Info("Line style " + lsrd.GetName() + " created.");
                    }

                    style.LineColor = lsrd.Color;
                    style.SetLineWeight(lsrd.Weight, GraphicsStyleType.Projection);

                    ElementId patternId = lsrd.LinePattern != null ? lsrd.LinePattern.Id : ElementId.InvalidElementId;

                    if (patternId == ElementId.InvalidElementId)
                    {
                        LinePatternElement defaultPattern;
                        if (PatternExists("Solid", out defaultPattern))
                        {
                            patternId = defaultPattern.Id;
                        }
                        else
                        {
                            patternId = LinePatternElement.GetSolidPatternId();
                        }
                    }

                    style.SetLinePatternId(
                        patternId,
                        GraphicsStyleType.Projection);

                }

                t.Commit();

                BackGroundLayer.Logger.Info("Finished setting line styles.");
            }
        }

        public List<Category> GetExistingLineStyles()
        {
            Category linesCat = BackGroundLayer.CurrentDoc.Settings.Categories.get_Item(BuiltInCategory.OST_Lines);

            IEnumerable<Category> lineStyles =
                linesCat.SubCategories.Cast<Category>();

            return lineStyles.ToList();
        }

        private void DefinePatterns(List<LinePatternRowData> patternRows)
        {
            using (Transaction t = new Transaction(BackGroundLayer.CurrentDoc, "Create Line Patterns"))
            {
                t.Start();

                foreach (LinePatternRowData lprd in patternRows)
                {

                    LinePatternElement patternElement;
                    LinePattern pattern = null;
                    bool patExist = false;

                    if (!PatternExists(lprd.GetName(), out patternElement))
                    {
                        pattern = new LinePattern(lprd.GetName());

                    }
                    else
                    {
                        pattern = patternElement.GetLinePattern();
                        pattern.Name = lprd.GetName();
                        patExist = true;
                    }

                    List<LinePatternSegment> allSegments = new List<LinePatternSegment>();

                    int elementIndex = 0;

                    foreach (var seg in lprd.RowDataList)
                    {
                        if (elementIndex % 2 != 0 && elementIndex != 0)
                        {
                            elementIndex++;
                            continue;
                        }

                        if (elementIndex == lprd.RowDataList.Count - 1)
                        { break; }

                        string next = lprd.RowDataList.ElementAt(elementIndex + 1);

                        elementIndex++;

                        LinePatternSegment lps = new LinePatternSegment();
                        lps.Type = StringHelpers.GetSegmentTypeFromString(seg);

                        double length = 0.0;

                        if (lps.Type != LinePatternSegmentType.Dot)
                        {
                            double.TryParse(next, out double valueInMM);
                            length = UnitUtils.ConvertToInternalUnits(valueInMM, UnitTypeId.Millimeters);
                        }

                        lps.Length = length;
                        allSegments.Add(lps);
                    }

                    pattern.SetSegments(allSegments);

                    // Create the element
                    try
                    {
                        if (patExist)
                        {
                            patternElement.SetLinePattern(pattern);
                        }
                        else
                        {
                            LinePatternElement lpe = LinePatternElement.Create(BackGroundLayer.CurrentDoc, pattern);
                        }

                        string status = patExist ? " Updated " : " Created ";

                        BackGroundLayer.Logger.Info(status + "line pattern " + lprd.GetName());

                    }
                    catch (Exception)
                    {
                        string info = "Could not create line pattern " + lprd.GetName();

                        Console.WriteLine(info);

                        BackGroundLayer.Logger.Error(info);
                    }
                }

                t.Commit();

                BackGroundLayer.Logger.Info("Finished setting line patterns.");
            }
        }

        private bool PatternExists(string v, out LinePatternElement pattern)
        {
            LinePatternElement existing =
    new FilteredElementCollector(BackGroundLayer.CurrentDoc).OfClass(typeof(LinePatternElement))
        .Cast<LinePatternElement>()
        .FirstOrDefault(lp =>
            lp.Name.Trim().ToUpper() == v.Trim().ToUpper());

            pattern = existing;

            return existing != null;
        }

        public void RemoveUnused()
        {

        }

        public List<LinePatternElement> GetCurrentLinePatterns()
        {
            FilteredElementCollector collector = new FilteredElementCollector(BackGroundLayer.CurrentDoc);
            IList<Element> linePatternElements = collector.WherePasses(new ElementClassFilter(typeof(LinePatternElement))).ToElements();

            return linePatternElements.Cast<LinePatternElement>().ToList();
        }

        private List<LinePatternElement> getPatternsNotUsed(UIDocument uIdoc, Document doc)
        {
            List<LinePatternElement> patternsToRemove = new List<LinePatternElement>();

            FilteredElementCollector collector = new FilteredElementCollector(doc);
            IList<Element> linePatternElements = collector.WherePasses(new ElementClassFilter(typeof(LinePatternElement))).ToElements();

            FilteredElementCollector collectorLineStyles = new FilteredElementCollector(doc);
            IList<Element> graphicStyleElements = collectorLineStyles.WherePasses(new ElementClassFilter(typeof(GraphicsStyle))).ToElements();

            foreach (LinePatternElement pattern in linePatternElements)
            {
                if (pattern.Name == "NCS_Lintels")
                {
                    int a = 0;
                }

                List<GraphicsStyle> usesThisPattern = linesThatUsesThisPattern(pattern, graphicStyleElements);
                if (usesThisPattern.Count == 0)
                {
                    patternsToRemove.Add(pattern);
                }
            }

            return patternsToRemove;
        }

        private List<GraphicStyleMappingElement> GetUsedPatternsToMap(List<LinePatternRowData> lineStyleRows, Document doc)
        {
            List<GraphicStyleMappingElement> result = new List<GraphicStyleMappingElement>();

            FilteredElementCollector collector = new FilteredElementCollector(doc);
            IList<Element> linePatternElements = collector.WherePasses(new ElementClassFilter(typeof(LinePatternElement))).ToElements();

            FilteredElementCollector collectorLineStyles = new FilteredElementCollector(doc);
            IList<Element> graphicStyleElements = collectorLineStyles.WherePasses(new ElementClassFilter(typeof(GraphicsStyle))).ToElements();

            foreach (LinePatternElement pattern in linePatternElements)
            {
                bool patternInUse = lineStyleRows.Any(x => x.GetName() == pattern.Name);

                List<GraphicsStyle> usesThisPattern = linesThatUsesThisPattern(pattern, graphicStyleElements);
                if (usesThisPattern.Count > 0 && !patternInUse)
                {
                    GraphicStyleMappingElement gsme = new GraphicStyleMappingElement(pattern, usesThisPattern);
                    result.Add(gsme);
                }
            }

            return result;
        }

        private List<GraphicsStyle> linesThatUsesThisPattern(LinePatternElement pattern, IList<Element> graphicStyleElements)
        {
            List<GraphicsStyle> graphicsStylesThatUsesThisPattern = new List<GraphicsStyle>();

            foreach (Element graphicStyleItem in graphicStyleElements)
            {
                GraphicsStyle gs = graphicStyleItem as GraphicsStyle;
                if (gs.GraphicsStyleType != GraphicsStyleType.Cut && gs.GraphicsStyleType != GraphicsStyleType.Projection)
                {
                    //not valid
                }
                else
                {
                    //The patter in each lineStyle
                    ElementId eid = gs.GraphicsStyleCategory.GetLinePatternId(gs.GraphicsStyleType);

                    if (eid != LinePatternElement.GetSolidPatternId() && eid != ElementId.InvalidElementId)
                    {
                        LinePatternElement lpe = gs.Document.GetElement(eid) as LinePatternElement;
                        if (lpe != null)
                        {
                            LinePattern gs_lp = lpe.GetLinePattern();
                            if (gs_lp.Name == pattern.Name)
                            {
                                graphicsStylesThatUsesThisPattern.Add(gs);
                            }
                        }
                    }
                }
            }


            return graphicsStylesThatUsesThisPattern;
        }

        private void RemoveNotUsedPatterns(List<LinePatternElement> notUsedPatterns, Document doc)
        {
            BackGroundLayer.Logger.Info("Removing line patterns not used in any line style and not compliant.");

            int deleted = 0;

            Transaction t = new Transaction(doc, "Removing line patterns not used");
            t.Start();

            foreach (Element pat in notUsedPatterns)
            {
                string name = pat.Name;
                var res = doc.Delete(pat.Id);

                if (res.Count > 0)
                {
                    ++deleted;
                    BackGroundLayer.Logger.Info("Removed line pattern " + name);
                }
            }
            t.Commit();

            string message = string.Format("The application removed {0} line patterns not compliant and not used in any line style.", deleted);

            Debug.WriteLine(message);

            BackGroundLayer.Logger.Info(message);
        }

        private bool HasCommonSubstring(string a, string b, int minLen = 9, bool ignoreCase = true)
        {
            if (a == null || b == null)
                return false;

            if (ignoreCase)
            {
                a = a.ToUpperInvariant();
                b = b.ToUpperInvariant();
            }

            int la = a.Length;
            int lb = b.Length;

            for (int i = 0; i < la; i++)
            {
                for (int j = 0; j < lb; j++)
                {
                    int k = 0;
                    while (i + k < la && j + k < lb && a[i + k] == b[j + k])
                    {
                        k++;
                        if (k >= minLen)
                            return true;
                    }
                }
            }

            return false;
        }

        internal List<LineStyleRowData> GetExistingLineStylesAsRD()
        {
            List<Category> allLineStyles = GetExistingLineStyles();

            List<LineStyleRowData> result = new List<LineStyleRowData>();
            foreach (Category ls in allLineStyles)
            {
                result.Add(new LineStyleRowData(ls));
            }

            return result;
        }

        internal List<LinePatternRowData> GetExistingLinePatternsAsRd()
        {
            List<LinePatternElement> allLinePatterns = GetCurrentLinePatterns();

            List<LinePatternRowData> result = new List<LinePatternRowData>();
            foreach (LinePatternElement ls in allLinePatterns)
            {
                result.Add(new LinePatternRowData(ls));
            }

            return result;
        }
    }
}