using Autodesk.Revit.DB;
using System;
using System.Collections.Generic;
using System.Linq;

namespace GHD_RevitTemplateAutomation.RevitShared.Helpers
{
    internal static class RevitViewsHelpers
    {
        public static List<Element> GetAllViewportTypes()
        {
            FilterRule rule = ParameterFilterRuleFactory.CreateEqualsRule(new ElementId((Int64)BuiltInParameter.SYMBOL_FAMILY_NAME_PARAM), "Viewport");
            ElementParameterFilter filter = new ElementParameterFilter(rule);
            IEnumerable<Element> viewportTypes = new FilteredElementCollector(BackGroundLayer.CurrentDoc)
                                .WhereElementIsElementType()
                                .WherePasses(filter);

            return viewportTypes.ToList();
        }

        public static string GetCompressedViewPortName(string name)
        {
            string noSpaces = name.Replace(" ", "");
            string noDash = noSpaces.Replace("-", "");
            string noBotDash = noDash.Replace("_", "");

            return noBotDash.ToUpper();
        }

        public static ElementType CreateDefaultViewportType(Element element)
        {
            ElementType existingViewportType = element as ElementType;

            if (existingViewportType == null)
            {
                throw new InvalidOperationException("Element is not a Viewport type.");
            }

            //Rename existing type
            existingViewportType.Name = "NCS-Bubble - Num";
            
            return existingViewportType;
        }

        internal static List<Viewport> GetAllViewports()
        {
            ElementCategoryFilter viewportsFilter = new ElementCategoryFilter(BuiltInCategory.OST_Viewports);

            IEnumerable<Viewport> viewportInstances = new FilteredElementCollector       (BackGroundLayer.CurrentDoc)
                                .WhereElementIsNotElementType()
                                .WherePasses(viewportsFilter).Cast<Viewport>();

            return viewportInstances.ToList();
        }

        internal static ElementType CopyAViewportType(string item, ElementType defaultViewPortType)
        {
            ElementType newType = defaultViewPortType.Duplicate(item);
    
            return newType;
        }

        internal static List<FamilySymbol> GetAllViewTitles()
        {

            FilteredElementCollector collector = new FilteredElementCollector(BackGroundLayer.CurrentDoc)
                .OfClass(typeof(FamilySymbol))
                .OfCategory(BuiltInCategory.OST_ViewportLabel);

            List<FamilySymbol> viewTitleTypes = collector.Cast<FamilySymbol>().ToList();

            return viewTitleTypes;

        }

        internal static ViewPlan GetLevelViewPlan(Level l)
        {

            ViewPlan planView = new FilteredElementCollector(BackGroundLayer.CurrentDoc)
                    .OfClass(typeof(ViewPlan))
                    .WhereElementIsNotElementType()
                    .Where(t => !(t as View).IsTemplate)
                    .Cast<ViewPlan>()
                    .FirstOrDefault();

            return planView;
        }

        internal static ViewType GetViewTypeFromViewFamily(ViewFamily viewFamily)
        {
            switch (viewFamily)
            {
                case ViewFamily.FloorPlan:
                    return ViewType.FloorPlan;
                case ViewFamily.CeilingPlan:
                    return ViewType.CeilingPlan;
                case ViewFamily.Section:
                    return ViewType.Section;
                case ViewFamily.Elevation:
                    return ViewType.Elevation;
                default:
                    return ViewType.FloorPlan;
            }
        }
    }
}
