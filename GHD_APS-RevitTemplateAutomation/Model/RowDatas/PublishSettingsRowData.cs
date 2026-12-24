using GHD_RevitTemplateAutomation.RevitShared.Helpers;
using GHD_RevitTemplateAutomation.RevitShared.Interfaces;
using NPOI.SS.UserModel;
using System.Collections.Generic;

namespace GHD_RevitTemplateAutomation.RevitShared.Models
{
    public class PublishSettingsRowData: IRowData
    {
        private IRow Row;
        private string Name;
        public List<string> ExclusionPrefixes { get; set; }
        public List<string> ViewUses { get; set; }
        public bool Include2DViews { get; set; }
        public bool Include3DViews { get; set; }
        public bool IncludeSheets { get; set; }

        public PublishSettingsRowData(IRow theRow)
        {
            Row = theRow;
            ViewUses = new List<string>();
            ExclusionPrefixes = new List<string>();
            SetProperties();
        }

        public string GetName()
        {
            return Name;
        }

        public void SetProperties()
        {
            //Set name
            var cellSetName = Row.GetCell(1);
            string setNameString = cellSetName?.ToString() ?? "";
            Name = setNameString;

            //Exclude prefixes
            var cellExcludePrefixes = Row.GetCell(2);
            string excludePrefixesString = cellExcludePrefixes?.ToString() ?? "";
            ExclusionPrefixes = RevitGeometryHelpers.GetListFromCommaSeparatedString(excludePrefixesString);

            //View uses
            var cellViewUses = Row.GetCell(3);
            string viewUsesString = cellViewUses?.ToString() ?? "";
            ViewUses = RevitGeometryHelpers.GetListFromCommaSeparatedString(viewUsesString);

            //2d
            var cell2d = Row.GetCell(4);
            string twoDstring = cell2d?.ToString() ?? "";
            if (double.TryParse(twoDstring, out double val))
            {
                Include2DViews = (int)val == 0 ? false : true;
            }

            //3d
            var cell3d = Row.GetCell(5);
            string threeDString = cell3d?.ToString() ?? "";
            if (double.TryParse(threeDString, out val))
            {
                Include3DViews = (int)val == 0 ? false : true;
            }

            //Sheets
            var cellSheets = Row.GetCell(6);
            string sheetsString = cellSheets?.ToString() ?? "";
            if (double.TryParse(sheetsString, out val))
            {
                IncludeSheets = (int)val == 0 ? false : true;
            }
        }
    }
}
