using GHD_RevitTemplateAutomation.RevitShared.Helpers;
using NPOI.SS.UserModel;
using System.IO;
using System.Linq;

namespace GHD_RevitTemplateAutomation.RevitShared.Models
{
    public class SwappingExcelReader : ExcelReaderBase
    {
        public SwappingExcelReader(string filePath) : base(filePath)
        {
               
        }
        public override void GetExcelInformation(int sheetNum)
        {
            try
            {

                string excelFile = BackGroundLayer.TemplateCorrectExcelFile;

                ISheet sheet = ExcelHelpers.GetSheet(excelFile, sheetNum);

                if (sheet != null)
                {
                    for (int i = 0; i <= sheet.LastRowNum; i++)
                    {
                        var row = sheet.GetRow(i);
                        if (row == null || i < 2) continue;

                        if (RevitGeometryHelpers.IsRowEmpty(row))
                        { continue; }

                        SwappingRowData rd = new SwappingRowData(row);
                        if (rd.NewFamilyName != null &&
                            rd.NewFamilyName != "")
                        {
                            RowDataList.Add(rd);
                        }
                    }
                }
            }
            catch (System.Exception e)
            {
                int a = 0;
            }
        }
    }
}
