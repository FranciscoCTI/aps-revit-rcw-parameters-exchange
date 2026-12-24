using Autodesk.Revit.DB;
using GHD_RevitTemplateAutomation.RevitShared.Helpers;
using GHD_RevitTemplateAutomation.RevitShared.Interfaces;
using NPOI.SS.UserModel;
using System.Linq;

namespace GHD_RevitTemplateAutomation.RevitShared.Models
{
    public class LevelRowData:IRowData
    {
        private IRow Row;
        private string Name;
        public string ElevationBase;
        public int LineWeight;
        public Color Color;
        public LinePatternElement LinePattern { get; set; }

        public string Symbol;
        public bool End1Def;
        public bool End2Def;

        public LevelRowData(IRow theRow)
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
            var cellLevelName = Row.GetCell(1);
            string nameString = cellLevelName?.ToString() ?? "";
            Name = nameString;

            //ElevationBase
            var elevationBaseCell = Row.GetCell(2);
            string elevationBaseString = elevationBaseCell?.ToString() ?? "";
            ElevationBase = elevationBaseString;

            //Line weight
            var lineWeightCell = Row.GetCell(3);
            double val = 0;
            ExcelHelpers.TryGetDouble(lineWeightCell, out val);
            if (val != 0)
            { LineWeight = (int)val; }

            //EndSegmentColor
            var cellColor = Row.GetCell(4);
            var theColor = ExcelHelpers.GetColorFromExcel(cellColor);
            if (theColor != null)
            {
                Color = theColor;
            }
            else
            {
                Color = new Color(0, 0, 0);
            }

            //Line pattern
            var cellPattern = Row.GetCell(5);
            string linePatternName = cellPattern?.ToString() ?? "";

            var allPatterns = RevitGeometryHelpers.GetAllLinePatterns(BackGroundLayer.CurrentDoc);

            if (allPatterns != null && allPatterns.Any(x => x.Name == linePatternName))
            {
                LinePattern = allPatterns.FirstOrDefault(x => x.Name == linePatternName);
            }
            else
            {
                LinePattern = BackGroundLayer.CurrentDoc.GetElement(LinePatternElement.GetSolidPatternId()) as LinePatternElement;
            }

            //Symbol
            var cellSymbol = Row.GetCell(6);
            string nameSymbol = cellSymbol?.ToString() ?? "";
            Symbol = nameSymbol;

            //End1Def
            var cellEnd1Def = Row.GetCell(7);
            string stringEnd1Def = cellEnd1Def?.ToString() ?? "";
            if (int.TryParse(stringEnd1Def, out int valueInt))
            {
                End1Def = valueInt == 0 ? false : true;
            }

            //End1Def
            var cellEnd2Def = Row.GetCell(8);
            string stringEnd2Def = cellEnd2Def?.ToString() ?? "";
            if (int.TryParse(stringEnd2Def, out valueInt))
            {
                End2Def = valueInt == 0 ? false : true;
            }
        }
    }
}
