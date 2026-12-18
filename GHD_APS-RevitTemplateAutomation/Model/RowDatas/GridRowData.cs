using Autodesk.Revit.DB;
using GHD_RevitTemplateAutomation.RevitShared.Helpers;
using GHD_RevitTemplateAutomation.RevitShared.Interfaces;
using NPOI.SS.UserModel;
using System.Linq;

namespace GHD_RevitTemplateAutomation.RevitShared.Models
{
    public class GridRowData:IRowData
    {
        private string Name;
        private IRow Row;
        public string Symbol;
        public LinePatternElement CenterSegment { get; set; }
        public int EndSegmentWeight;
        public Color EndSegmentColor;
        public LinePatternElement EndSegmentPattern { get; set; }
      


        public GridRowData(IRow theRow)
        {
            Row = theRow;
            SetProperties();
        }

        public string GetName()
        {
            return Name;
        }

        public void SetProperties()
        {
            //Title
            var cellGridName = Row.GetCell(1);
            string nameString = cellGridName?.ToString() ?? "";
            Name = nameString;

            //Symbol
            var cellSymbol = Row.GetCell(2);
            string nameSymbol = cellSymbol?.ToString() ?? "";
            Symbol = nameSymbol;

            //Center segment
            var cellPattern = Row.GetCell(3);
            string patternName = cellPattern?.ToString() ?? "";
            //Not for now

            //End segment weight
            var cellWeight = Row.GetCell(4);
            double val = 0;
            ExcelHelpers.TryGetDouble(cellWeight, out val);
            if (val != 0)
            { EndSegmentWeight = (int)val; }

            //EndSegmentColor
            var cellColor = Row.GetCell(5);
            var theColor = ExcelHelpers.GetColorFromExcel(cellColor);
            if (theColor != null)
            {
                EndSegmentColor = theColor;
            }
            else
            {
                EndSegmentColor = new Color(0, 0, 0);
            }

            //End segment pattern
            var cellEndSegmentPattern = Row.GetCell(6);
            string endSegmentPatternName = cellEndSegmentPattern?.ToString() ?? "";

            var allPatterns = RevitGeometryHelpers.GetAllLinePatterns(BackGroundLayer.CurrentDoc);

            if (allPatterns != null && allPatterns.Any(x => x.Name == endSegmentPatternName))
            {
                EndSegmentPattern = allPatterns.FirstOrDefault(x => x.Name == endSegmentPatternName);
            }
            else
            {
                EndSegmentPattern = BackGroundLayer.CurrentDoc.GetElement(LinePatternElement.GetSolidPatternId()) as LinePatternElement;
            }
        }
    }
}
