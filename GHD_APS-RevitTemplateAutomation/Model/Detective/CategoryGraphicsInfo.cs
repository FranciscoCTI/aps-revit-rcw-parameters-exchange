using Autodesk.Revit.DB;
using System;
using System.Collections.Generic;
using System.Text;

namespace GHD_RevitTemplateAutomation.RevitShared.Models.Detective
{

    public class CategoryGraphicsInfo
    {
        public int? LineWeightProj { get; set; }

        public int? LineWeightCut { get; set; }
        public Color LineColor { get; set; }
        public LinePatternElement LinePattern { get; set; }
        public Material Material { get; set; }

        public static CategoryGraphicsInfo GetCategoryGraphics(
    Document doc,
    Category category)
        {
            if (category == null)
                throw new ArgumentNullException(nameof(category));

            var result = new CategoryGraphicsInfo();

            // ✅ Color
            result.LineColor = category.LineColor;

            // ✅ Line weight proj (thickness)
            try
            {
                result.LineWeightProj = category.GetLineWeight(GraphicsStyleType.Projection);
            }
            catch
            {
                result.LineWeightProj = null;
            }
            // ✅ Line weight cut (thickness)
            try
            {
                result.LineWeightCut = category.GetLineWeight(GraphicsStyleType.Cut);
            }
            catch
            {
                result.LineWeightProj = null;
            }

            // ✅ Line pattern
            try
            {
                ElementId patternId = category.GetLinePatternId(GraphicsStyleType.Projection);
                if (patternId != ElementId.InvalidElementId)
                {
                    result.LinePattern = doc.GetElement(patternId) as LinePatternElement;
                }
            }
            catch
            {
                result.LinePattern = null;
            }

            // ✅ Material
            try
            {
                result.Material = category.Material;
            }
            catch
            {
                result.Material = null;
            }

            return result;
        }
    }
}
