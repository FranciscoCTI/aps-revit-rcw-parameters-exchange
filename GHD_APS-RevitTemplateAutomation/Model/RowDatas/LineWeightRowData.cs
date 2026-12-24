using GHD_RevitTemplateAutomation.RevitShared.Helpers;
using GHD_RevitTemplateAutomation.RevitShared.Interfaces;
using NPOI.SS.UserModel;

namespace GHD_RevitTemplateAutomation.RevitShared.Models
{
    public class LineWeightRowData:IRowData
    {
        private string Name;
        private IRow Row;
        private double Thickness;

        public LineWeightRowData(IRow theRow)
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
            //Name
            var cellFamilyName = Row.GetCell(1);
            string nameFamilyName = cellFamilyName?.ToString() ?? "";
            Name = nameFamilyName;

            //Thickness
            var cellThickness = Row.GetCell(2);
            double val = 0;
            ExcelHelpers.TryGetDouble(cellThickness, out val);
            if (val != 0)
            { Thickness = val; }

        }
    }
}
