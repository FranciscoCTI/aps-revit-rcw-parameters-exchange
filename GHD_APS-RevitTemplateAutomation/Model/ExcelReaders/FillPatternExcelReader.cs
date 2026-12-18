using GHD_RevitTemplateAutomation.RevitShared.Helpers;
using GHD_RevitTemplateAutomation.RevitShared.Interfaces;
using GHD_RevitTemplateAutomation.RevitShared.Models;
using NPOI.SS.UserModel;
using System.IO;
using System.Linq;

namespace GHD_RevitTemplateAutomation.Models
{
    public class FillPatternExcelReader : ExcelReaderBase
    {
        public FillPatternExcelReader(string filePath) : base(filePath)
        {

        }


        public override void GetExcelInformation(int sheetNum)
        {
            string excelFile = BackGroundLayer.TemplateCorrectExcelFile;

            ISheet sheetViewports = ExcelHelpers.GetSheet(excelFile, sheetNum);

            //Grids
            for (int i = 0; i <= sheetViewports.LastRowNum; i++)
            {
                var row = sheetViewports.GetRow(i);
                if (row == null || i < 2) continue;

                if (RevitGeometryHelpers.IsRowEmptySimple(row))
                { continue; }

                IRowData rd = new FillPatternRowData(row);
                if (rd != null && rd.GetName() != "")
                {
                    RowDataList.Add(rd);
                }
            }
        }
    }
}