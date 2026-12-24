
using GHD_RevitTemplateAutomation.RevitShared.Interfaces;
using NPOI.SS.UserModel;
using System;
using System.Collections.Generic;

namespace GHD_RevitTemplateAutomation.RevitShared.Models
{
    public abstract class ExcelReaderBase:IExcelReader
    {
        public string FilePath { get; set; }
        public virtual IRow Row { get; set; }

        public List<IRowData> RowDataList = new List<IRowData>();

        public List<IRowData> GetRowDataList()
        {
            return RowDataList;
        }
        public ExcelReaderBase(string filePath)
        {
            try
            {
                FilePath = filePath;
            }
            catch (Exception)
            {
                throw;
            }
        }

        public virtual void GetExcelInformation(int sheetNum)
        {
           
        }

        public void ClearRowDataList()
        {
            RowDataList.Clear();
        }
    }
}
