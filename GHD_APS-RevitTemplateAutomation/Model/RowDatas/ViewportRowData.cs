using Autodesk.Revit.DB;
using GHD_RevitTemplateAutomation.RevitShared.Helpers;
using GHD_RevitTemplateAutomation.RevitShared.Interfaces;
using NPOI.SS.UserModel;
using System.Linq;

namespace GHD_RevitTemplateAutomation.RevitShared.Models
{
    public class ViewportRowData:IRowData
    {
        private string Name;
        private IRow Row;
        public bool ShowExtensionLine;
        public bool PreserveTitlePosition;
        public bool ShowTitle;
        public int LineWeight;
        public Color Color;
        public string TitleComponent; 
        public LinePatternElement LinePattern { get; set; }


        public ViewportRowData(IRow theRow)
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
            var cellName = Row.GetCell(1);
            string nameString = cellName?.ToString() ?? "";
            Name = nameString;

            //Show extension line
            var cellShowExtensionLine = Row.GetCell(2);
            string stringShowExtensionLineValue = cellShowExtensionLine?.ToString() ?? "";
            if (int.TryParse(stringShowExtensionLineValue, out int valueInt))
            {
                ShowExtensionLine = valueInt == 0 ? false : true;
            }

            //Preserve title position
            var cellPreserveTitlePosition = Row.GetCell(3);
            string stringPreserveTitlePosition = cellPreserveTitlePosition?.ToString() ?? "";
            if (int.TryParse(stringPreserveTitlePosition, out valueInt))
            {
                PreserveTitlePosition = valueInt == 0 ? false : true;
            }

            //Lineweight
            var cellLineWeight = Row.GetCell(4);
            double val = 0;
            ExcelHelpers.TryGetDouble(cellLineWeight, out val);
            if (val != 0)
            { LineWeight = (int)val; }

            //Color
            var cellColor = Row.GetCell(5);
            var theColor = ExcelHelpers.GetColorFromExcel(cellColor);
            if (theColor != null)
            {
                Color = theColor;
            }
            else
            {
                Color = new Color(0, 0, 0);
            }

            //LinePattern
            var cellPattern = Row.GetCell(6);
            string patternName = cellPattern?.ToString() ?? "";

            var allPatterns = RevitGeometryHelpers.GetAllLinePatterns(BackGroundLayer.CurrentDoc);

            if (allPatterns != null && allPatterns.Any(x => x.Name == patternName))
            {
                LinePattern = allPatterns.FirstOrDefault(x => x.Name == patternName);
            }
            else
            {
                LinePattern = null;
            }

            //Title component
            var cellTC = Row.GetCell(7);
            string titleComponentString = cellTC?.ToString() ?? "";
            TitleComponent = titleComponentString;

            //Show title
            var cellShowTitle = Row.GetCell(8);
            string stringShowTitle = cellShowTitle?.ToString() ?? "";
            if (int.TryParse(stringShowTitle, out valueInt))
            {
                ShowTitle = valueInt == 0 ? false : true;
            }
        }
    }
}
