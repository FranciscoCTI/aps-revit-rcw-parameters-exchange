
using GHD_RevitTemplateAutomation.RevitShared.Helpers;
using GHD_RevitTemplateAutomation.RevitShared.Interfaces;
using GHD_RevitTemplateAutomation.RevitShared.Models;
using NPOI.SS.UserModel;
using System.IO;
using System.Linq;

namespace GHD_RevitTemplateAutomation.Models
{
    internal class DimensionsExcelReader : ExcelReaderBase
    {
        public DimensionsExcelReader(string filePath) : base(filePath)
        {

        }


        public override void GetExcelInformation(int sheetNum)
        {
            string excelFile = BackGroundLayer.TemplateCorrectExcelFile;

            ISheet sheetDimensions = ExcelHelpers.GetSheet(excelFile, sheetNum);

            for (int i = 0; i <= sheetDimensions.LastRowNum; i++)
            {
                var row = sheetDimensions.GetRow(i);
                if (row == null || i < 2) continue;

                if (row.GetCell(1) == null || row.GetCell(1).ToString() == string.Empty)
                {
                    break;
                }

                if (RevitGeometryHelpers.IsRowEmpty(row))
                { continue; }

                IRowData rd = new DimensionRowData(row);
                if (rd != null && rd.GetName() != "")
                {
                    RowDataList.Add(rd);
                }
            }
        }
    }
}