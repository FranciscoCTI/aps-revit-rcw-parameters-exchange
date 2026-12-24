using GHD_RevitTemplateAutomation.RevitShared.Helpers;
using GHD_RevitTemplateAutomation.RevitShared.Interfaces;
using GHD_RevitTemplateAutomation.RevitShared.Models;
using NPOI.SS.UserModel;
using System.IO;
using System.Linq;

namespace GHD_RevitTemplateAutomation.Models
{
    internal class LinesExcelReader : ExcelReaderBase
    {
        public LinesExcelReader(string filePath) : base(filePath)
        {

        }


        public override void GetExcelInformation(int sheetNum)
        {
            string excelFile = BackGroundLayer.TemplateCorrectExcelFile;

            ISheet sheetRevitPatterns = ExcelHelpers.GetSheet(excelFile, sheetNum);
            ISheet sheetLineStyles = ExcelHelpers.GetSheet(excelFile, sheetNum + 1);

            //LinePatterns
            for (int i = 0; i <= sheetRevitPatterns.LastRowNum; i++)
            {
                var row = sheetRevitPatterns.GetRow(i);
                if (row == null || i < 2) continue;

                if (RevitGeometryHelpers.IsRowEmptySimple(row))
                { continue; }

                IRowData rd = new LinePatternRowData(row);
                if (rd != null && rd.GetName() != "")
                {
                    RowDataList.Add(rd);
                }
            }

            //Line styles

            var mappedLinePatterns = RowDataList.Where(x => x is LinePatternRowData).Select(y => y as LinePatternRowData).ToList();
            for (int i = 0; i <= sheetLineStyles.LastRowNum; i++)
            {
                var row = sheetLineStyles.GetRow(i);
                if (row == null || i < 2) continue;

                if (RevitGeometryHelpers.IsRowEmpty(row))
                { continue; }

                IRowData rd = new LineStyleRowData(row, mappedLinePatterns);
                if (rd != null && rd.GetName() != "" && rd.GetName() != "<Invisible>")
                {
                    RowDataList.Add(rd);
                }
            }
        }
    }
}