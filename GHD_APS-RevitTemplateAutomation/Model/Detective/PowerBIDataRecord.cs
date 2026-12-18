using System;
using System.Collections.Generic;
using System.Text;

namespace GHD_RevitTemplateAutomation.RevitShared.Models.Detective
{
    class PowerBIDataRecord
    {
        public PowerBIDataRecord() {

            ExcelFilePath = @"C:\Users\fcontreras3\OneDrive - GHD\ET-NA-DDTS - Americas - Documents\Project Health Check\Revit\PowerBI-Template\Power BI\GHD_PBI_ExportingDataRecords.xlsx";
        }

        public string ProjectNumber { get; set; }

        public string DataRecord { get; set; }
        public string PersistentRecord { get; set; }

        public string ExcelFilePath { get; set; }
        public string ProjectName { get; internal set; }
    }
}
