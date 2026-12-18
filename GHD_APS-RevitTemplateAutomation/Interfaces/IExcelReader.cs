using GHD_RevitTemplateAutomation.RevitShared.Interfaces;
using NPOI.SS.UserModel;
using System.Collections.Generic;

namespace GHD_RevitTemplateAutomation.RevitShared.Interfaces
{
    public interface IExcelReader
    {
         IRow Row { get; set; }
         string FilePath { get; set; }
         List<IRowData> GetRowDataList();
         void GetExcelInformation(int sheetNum);
         void ClearRowDataList();
    }
}