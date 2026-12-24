using GHD_RevitTemplateAutomation.RevitShared.Helpers;
using GHD_RevitTemplateAutomation.RevitShared.Interfaces;
using GHD_RevitTemplateAutomation.RevitShared.Models;
using NPOI.SS.UserModel;
using System.IO;
using System.Linq;

namespace GHD_RevitTemplateAutomation.Models
{
    public class ViewsExcelReader : ExcelReaderBase
    {
        public ViewsExcelReader(string filePath) : base(filePath)
        {

        }


        public override void GetExcelInformation(int sheetNum)
        {
            string excelFile = BackGroundLayer.TemplateCorrectExcelFile;

            ISheet sheetViewTemplates = ExcelHelpers.GetSheet(excelFile, sheetNum);
            ISheet sheetViewTypes = ExcelHelpers.GetSheet(excelFile, sheetNum+1);

            //Templates
            for (int i = 0; i <= sheetViewTemplates.LastRowNum; i++)
            {
                var row = sheetViewTemplates.GetRow(i);
                if (row == null || i < 2) continue;

                if (RevitGeometryHelpers.IsRowEmpty(row))
                { continue; }

                IRowData rd = new ViewTemplateRowData(row);
                if (rd != null && rd.GetName() != "" && RevitGeometryHelpers.FitCategory(rd as ViewTemplateRowData))
                {
                    RowDataList.Add(rd);
                }
            }

            //ViewTypes
            for (int i = 0; i <= sheetViewTypes.LastRowNum; i++)
            {
                var row = sheetViewTypes.GetRow(i);
                if (row == null || i < 2) continue;

                if (RevitGeometryHelpers.IsRowEmpty(row))
                { continue; }

                IRowData rd = new ViewTypeRowData(row);
                if (rd != null && rd.GetName() != "" && RevitGeometryHelpers.FitCategory(rd as ViewTypeRowData))
                {
                    RowDataList.Add(rd);
                }
            }
        }
    }
}