using GHD_RevitTemplateAutomation.RevitShared.Helpers;
using GHD_RevitTemplateAutomation.RevitShared.Interfaces;
using NPOI.SS.UserModel;
using System.IO;
using System.Linq;

namespace GHD_RevitTemplateAutomation.RevitShared.Models
{
    public class TextStylesExcelReader:ExcelReaderBase
    {
        public TextStylesExcelReader(string filePath) : base(filePath)
        {

        }

        public override void GetExcelInformation(int sheetNum)
        {
            string excelFile = BackGroundLayer.TemplateCorrectExcelFile;

            ISheet sheet = ExcelHelpers.GetSheet(excelFile, sheetNum);

            var availableFonts = RevitGeometryHelpers.GetInstalledFonts();

            for (int i = 0; i <= sheet.LastRowNum; i++)
            {
                var row = sheet.GetRow(i);
                if (row == null || i < 2) continue;

                if (RevitGeometryHelpers.IsRowEmpty(row))
                { continue; }

                IRowData rd = new TextStyleRowData(row, availableFonts);
                if (rd != null && rd.GetName() != "")
                {
                    RowDataList.Add(rd);
                }
            }
        }
    }
}
