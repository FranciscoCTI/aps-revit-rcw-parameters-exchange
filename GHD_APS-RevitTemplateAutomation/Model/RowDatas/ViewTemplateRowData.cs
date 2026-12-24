using Autodesk.Revit.DB;
using GHD_RevitTemplateAutomation.RevitShared.Helpers;
using GHD_RevitTemplateAutomation.RevitShared.Interfaces;
using NPOI.SS.UserModel;
using static GHD_RevitTemplateAutomation.Helpers.Enums;

namespace GHD_RevitTemplateAutomation.RevitShared.Models
{
    public class ViewTemplateRowData:IRowData
    {
        private IRow Row;
        private string TemplateName;
        public GHDDiscipline Discipline;
        public ViewDiscipline RevitDiscipline;
        public ViewType ViewType;
        public ViewDetailLevel DetailLevel;
        public DisplayStyle DisplayStyle;

        public ViewTemplateRowData(IRow theRow)
        {
            Row = theRow;
            SetProperties();
        }

        public string GetName()
        {
            return TemplateName;
        }

        public void SetProperties()
        {
            //Title
            var cellName = Row.GetCell(1);
            string nameString = cellName?.ToString() ?? "";
            TemplateName = nameString;

            //Discipline
            var cellDiscipline = Row.GetCell(2);
            string stringDiscipline = cellDiscipline?.ToString() ?? "";
            Discipline = ExcelHelpers.GetAECDisciplineFromString(stringDiscipline);

            //Revit Discipline
            var cellRevitDiscipline = Row.GetCell(3);
            string stringRevitDiscipline = cellRevitDiscipline?.ToString() ?? "";
            RevitDiscipline = ExcelHelpers.GetRevitDisciplineFromString(stringRevitDiscipline);

            //ViewType
            var cellViewType = Row.GetCell(4);
            string stringViewType = cellViewType?.ToString() ?? "";
            ViewType = ExcelHelpers.GetViewTypeFromString(stringViewType);

            //Detail level
            var cellDetailLevel = Row.GetCell(5);
            string stringDetailLevel = cellDetailLevel?.ToString() ?? "";
            DetailLevel = ExcelHelpers.GetDetailLevelFromString(stringDetailLevel);

            //DisplayStyle
            var cellDisplayStyle = Row.GetCell(6);
            string stringDisplayStyle = cellDisplayStyle?.ToString() ?? "";
            DisplayStyle = ExcelHelpers.GetDisplayStyleFromString(stringDisplayStyle);
        }
    }
}
