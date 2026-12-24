using Autodesk.Revit.DB;
using System;
using System.Collections.Generic;
using System.Linq;

namespace GHD_RevitTemplateAutomation.RevitShared.Models
{
    internal class GraphicStyleMappingElement
    {
        public LinePatternElement LinePattern { get; set; }
        
        public List<GraphicsStyle> GraphicStylesUsingIt { get; set; } = new List<GraphicsStyle>();

        public GraphicStyleMappingElement(LinePatternElement lp, List<GraphicsStyle> gs) 
        {
            LinePattern = lp;
            GraphicStylesUsingIt = gs;
        }

        internal LinePatternElement GetClosestValidPattern(List<LinePatternRowData> validPats)
        {
            List <string> options = validPats.Select(x => x.GetName())
                .ToList();

            var (best, score) = JaroWinkler.BestMatch(LinePattern.Name, options);

            var existing = PatternExists(best);
            return existing;
        }

        private LinePatternElement PatternExists(string v)
        {
            LinePatternElement existing =
            new FilteredElementCollector(BackGroundLayer.CurrentDoc).OfClass(typeof(LinePatternElement))
             .Cast<LinePatternElement>()
             .FirstOrDefault(lp =>
            lp.Name.Equals(v, StringComparison.OrdinalIgnoreCase));

            return existing;
        }
    }
}
