using GHD_RevitTemplateAutomation.RevitShared.Helpers;
using GHD_RevitTemplateAutomation.RevitShared.Interfaces;
using GHD_RevitTemplateAutomation.RevitShared.Models;
using NPOI.SS.UserModel;
using System.IO;
using System.Linq;

namespace GHD_RevitTemplateAutomation.Models
{
    public class WorksetExcelReader : ExcelReaderBase
    {
        public WorksetExcelReader(string filePath) : base(filePath)
        {

        }


        public override void GetExcelInformation(int sheetNum)
        {
            string excelFile = BackGroundLayer.TemplateCorrectExcelFile;

            ISheet sheetWorkSets = ExcelHelpers.GetSheet(excelFile, sheetNum);
            
            //Templates
            for (int i = 0; i <= sheetWorkSets.LastRowNum; i++)
            {
                var row = sheetWorkSets.GetRow(i);
                if (row == null || i < 2) continue;

                if (RevitGeometryHelpers.IsRowEmptyWorksets(row))
                { continue; }

                IRowData rd = new WorksetRowData(row);

                if (rd != null && rd.GetName() != "")
                {
                    RowDataList.Add(rd);
                }
            }
        }
    }
}