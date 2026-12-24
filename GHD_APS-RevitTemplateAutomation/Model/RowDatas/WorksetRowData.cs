using GHD_RevitTemplateAutomation.RevitShared.Helpers;
using GHD_RevitTemplateAutomation.RevitShared.Interfaces;
using NPOI.SS.UserModel;
using static GHD_RevitTemplateAutomation.Helpers.Enums;

namespace GHD_RevitTemplateAutomation.RevitShared.Models
{
    public class WorksetRowData:IRowData
    {
        private IRow Row;
        private string WorksetName;
        public GHDDiscipline Discipline;
        public bool Visibility;
        public int NumberOfLevels;

        public WorksetRowData(IRow theRow)
        {
            Row = theRow;
            SetProperties();
        }

        public string GetName()
        {
            return WorksetName;
        }

        public void SetProperties()
        {
            //Discipline
            var cellDiscipline = Row.GetCell(1);
            string stringDiscipline = cellDiscipline?.ToString() ?? "";
            Discipline = ExcelHelpers.GetAECDisciplineFromString(stringDiscipline);

            //Title
            var cellName = Row.GetCell(2);
            string nameString = cellName?.ToString() ?? "";
            WorksetName = nameString;

            //Visibility
            var cellVisibility = Row.GetCell(3);
            string stringVisibility = cellVisibility?.ToString() ?? "";
            if (stringVisibility != "")
            {
                double stringVisibilityDouble = double.Parse(stringVisibility);
                Visibility = ((int)stringVisibilityDouble) == 1 ? true : false;
            }
            else
            { Visibility = false; }

            //Number of Levels
            var cellNumberOfLevels = Row.GetCell(4);
            string levelsString = cellNumberOfLevels?.ToString() ?? "";
            if (levelsString != "")
            {
                double levelsDouble = double.Parse(levelsString);
                NumberOfLevels = (int)levelsDouble;
            }

            if (!BackGroundLayer.DisciplinesToUse.Contains(Discipline) ||
                NumberOfLevels != 1)
            {
                WorksetName = "";
            }
        }
    }
}
