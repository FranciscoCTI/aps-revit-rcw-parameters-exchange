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
    public class LinesPatternDefiner : BaseSettingsDefiner
    {
        public LinesPatternDefiner()
        {
            Reader = new LinesExcelReader(BackGroundLayer.ContentFolder);
            Reader.GetExcelInformation(2);
            SettingType = RevitSetting.LinePatterns;
        }

        public override void SetStuff(string v)
        {
            BackGroundLayer.Logger.Info("Setting line elements...");

            //Define line patterns
            List<LinePatternRowData> patternRows = Reader.GetRowDataList().FindAll(r => r is LinePatternRowData).Select(y => y as LinePatternRowData).ToList();

            List<LinePatternRowData> processedListOfCompliantPatterns = DetectiveHelpers.ProcessListOfCompliantLinePatterns(patternRows);

            DefinePatterns(processedListOfCompliantPatterns);

            #region Remove not used and map line patterns

            var validPatterns = processedListOfCompliantPatterns;

            List<GraphicStyleMappingElement> patternsToMap = GetUsedPatternsToMap(validPatterns, BackGroundLayer.CurrentDoc);

            MapPatternsToTheClosest(patternsToMap, validPatterns);

            List<LinePatternElement> notUsedPatterns = getPatternsNotUsed(DesktopUIContext.UIDoc, BackGroundLayer.CurrentDoc);

            notUsedPatterns = notUsedPatterns.Where(x => !validPatterns.Any(y => y.GetName() == x.Name)).ToList();

            RemoveNotUsedPatterns(notUsedPatterns, BackGroundLayer.CurrentDoc);
            #endregion
        }

        private void MapPatternsToTheClosest(List<GraphicStyleMappingElement> patternsToMap, List<LinePatternRowData> validPats)
        {
            BackGroundLayer.Logger.Info("Mapping line non compliant patterns to the closest named compliant pattern");

            foreach (GraphicStyleMappingElement gsme in patternsToMap)
            {
                var validPat = gsme.GetClosestValidPattern(validPats);

                if (validPat == null)
                {
                    validPat = patternsToMap.First().GetClosestValidPattern(validPats);
                }

                if (validPat != null)
                {
                    using (Transaction t = new Transaction(BackGroundLayer.CurrentDoc, "Map Line Pattern"))
                    {
                        t.Start();
                        foreach (GraphicsStyle gs in gsme.GraphicStylesUsingIt)
                        {
                            gs.GraphicsStyleCategory.SetLinePatternId(
                                validPat.Id,
                                gs.GraphicsStyleType);
                        }
                        t.Commit();

                        BackGroundLayer.Logger.Info("Mapped line pattern " + gsme.LinePattern.Name + " to " + validPat.Name);
                    }
                }
            }

            BackGroundLayer.Logger.Info("Finished mapping non compliant line patterns.");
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
                        if (elementIndex % 2 != 0 && elementIndex!=0)
                        {
                            elementIndex++;
                            continue; 
                        }

                        if (elementIndex==lprd.RowDataList.Count-1)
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

            return existing!= null;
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
            List <GraphicStyleMappingElement> result = new List<GraphicStyleMappingElement>();

            FilteredElementCollector collector = new FilteredElementCollector(doc);
            IList<Element> linePatternElements = collector.WherePasses(new ElementClassFilter(typeof(LinePatternElement))).ToElements();

            FilteredElementCollector collectorLineStyles = new FilteredElementCollector(doc);
            IList<Element> graphicStyleElements = collectorLineStyles.WherePasses(new ElementClassFilter(typeof(GraphicsStyle))).ToElements();

            foreach (LinePatternElement pattern in linePatternElements)
            {
                bool patternInUse = lineStyleRows.Any(x => x.GetName() == pattern.Name);

                List<GraphicsStyle> usesThisPattern = linesThatUsesThisPattern(pattern, graphicStyleElements);
                if (usesThisPattern.Count> 0 && !patternInUse)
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