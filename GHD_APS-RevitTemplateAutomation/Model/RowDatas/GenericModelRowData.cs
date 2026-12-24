using GHD_RevitTemplateAutomation.RevitShared.Helpers;
using GHD_RevitTemplateAutomation.RevitShared.Interfaces;
using NPOI.SS.UserModel;

namespace GHD_RevitTemplateAutomation.RevitShared.Models
{
    public class GenericModelRowData : IRowData
    {
        private IRow Row;
        private string Name;

        public GenericModelRowData(IRow theRow)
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
            var cellArrowHeadName = Row.GetCell(1);
            string textStyleName = cellArrowHeadName?.ToString() ?? "";
            Name = textStyleName;
        }
    }
}
