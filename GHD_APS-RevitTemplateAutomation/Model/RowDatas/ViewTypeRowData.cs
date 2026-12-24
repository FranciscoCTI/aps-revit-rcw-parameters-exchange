using Autodesk.Revit.DB;
using GHD_RevitTemplateAutomation.RevitShared.Helpers;
using GHD_RevitTemplateAutomation.RevitShared.Interfaces;
using NPOI.SS.UserModel;
using static GHD_RevitTemplateAutomation.Helpers.Enums;


namespace GHD_RevitTemplateAutomation.RevitShared.Models
{
    public class ViewTypeRowData:IRowData
    {
        private IRow Row;
        private string ViewName;
        public GHDDiscipline Discipline;
        public string TemplateName;
        public ViewType ViewType;

        public ViewTypeRowData(IRow theRow)
        {
            Row = theRow;
            SetProperties();
        }

        public string GetName()
        {
            return ViewName;
        }

        public void SetProperties()
        {
            //Title
            var cellName = Row.GetCell(1);
            string nameString = cellName?.ToString() ?? "";
            ViewName = nameString;

            //Discipline
            var cellDiscipline = Row.GetCell(2);
            string stringDiscipline = cellDiscipline?.ToString() ?? "";
            Discipline = ExcelHelpers.GetAECDisciplineFromString(stringDiscipline);

            //ViewType
            var cellViewType = Row.GetCell(3);
            string stringViewType = cellViewType?.ToString() ?? "";
            ViewType = ExcelHelpers.GetViewTypeFromString(stringViewType);

            //TemplateName
            var cellTemplateName = Row.GetCell(4);
            string templateNameString = cellTemplateName?.ToString() ?? "";
            TemplateName = templateNameString;

            
        }
    }
}
