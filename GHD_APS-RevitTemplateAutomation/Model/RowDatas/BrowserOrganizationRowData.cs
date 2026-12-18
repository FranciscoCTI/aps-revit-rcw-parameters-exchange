using GHD_RevitTemplateAutomation.RevitShared.Helpers;
using GHD_RevitTemplateAutomation.RevitShared.Interfaces;
using NPOI.SS.UserModel;

namespace GHD_RevitTemplateAutomation.RevitShared.Models
{
    public class BrowserOrganizationRowData: IRowData
    {
        private IRow Row;
        private string Name;
        public string SortingParameter;
        public string SortingOrder;
        public string TypeName;

        public BrowserOrganizationRowData(IRow theRow)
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
            var typeCell = Row.GetCell(1);
            string textType = typeCell?.ToString() ?? "";
            TypeName = textType;

            var nameCell = Row.GetCell(2);
            string textName = nameCell?.ToString() ?? "";
            Name = textName;

            var cellSortingParameter = Row.GetCell(3);
            string sortingParameter = cellSortingParameter?.ToString() ?? "";
            SortingParameter = sortingParameter;

            var cellSortingOrder = Row.GetCell(4);
            string sortingOrder = cellSortingOrder?.ToString() ?? "";
            SortingOrder = sortingOrder;

        }
    }
}
