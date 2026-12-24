using Autodesk.Revit.DB;
using GHD_RevitTemplateAutomation.RevitShared.Helpers;
using GHD_RevitTemplateAutomation.RevitShared.Interfaces;
using NPOI.SS.UserModel;

namespace GHD_RevitTemplateAutomation.RevitShared.Models
{
    public class ImportRowData:IRowData
    {
        private Family Family;
        private string Name;
        private IRow Row;


        public ImportRowData(IRow theRow)
        {
            Row = theRow;
            SetProperties();
        }

        public Family GetFamily()
        {
            return Family;
        }

        public string GetName()
        {
            return Name;
        }

        public void SetFamily(Family fam)
        {
            Family = fam;
        }

        public void SetProperties()
        {
            //Names GHD
            var cellFamilyName = Row.GetCell(1);
            string nameFamilyName = cellFamilyName?.ToString() ?? "";
            Name = nameFamilyName;

            //Family
            Family = RevitGeometryHelpers.GetFamilyByName(nameFamilyName);

        }
    }
}
