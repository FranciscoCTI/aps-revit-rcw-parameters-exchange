using Autodesk.Revit.DB;
using GHD_RevitTemplateAutomation.RevitShared.Helpers;
using GHD_RevitTemplateAutomation.RevitShared.Interfaces;
using NPOI.SS.UserModel;
using System;
using System.Collections.Generic;
using System.Linq;
using static GHD_RevitTemplateAutomation.Helpers.Enums;

namespace GHD_RevitTemplateAutomation.RevitShared.Models
{
    public class FillRegionRowData : IRowData
    {
        private string Name;
        private IRow Row;
        public string ForegroundPatternName = "";
        public Color ForegroundPatternColor;
        public string BackgroundPatternName = "";
        public Color BackgroundPatternColor;
        public bool Masking;
        public int LineWeight = 1;
        public string WrongInput = "";
        public Element Element;
        public ElementUpdateStatus FillRegionStatus { get; set; }
        public string NewName { get; set; }

        public FillRegionRowData(IRow theRow)
        {
            Row = theRow;
            SetProperties();
        }

        public FillRegionRowData(FilledRegionType frt)
        { 
            SetPropertiesBasedOnFilledRegionType(frt);
        }

        public string GetName()
        {
            return Name;
        }

        internal void SetName(string newName)
        {
            Name = newName;
        }

        public void SetProperties()
        {
            var cellFillRegionName = Row.GetCell(1);
            string nameString = cellFillRegionName?.ToString() ?? "";
            Name = nameString;

            ForegroundPatternName = Row.GetCell(2)?.ToString() ?? "";

            var cellForeColor = Row.GetCell(3);
            ForegroundPatternColor = ExcelHelpers.GetColorFromExcel(cellForeColor);

            BackgroundPatternName = Row.GetCell(4)?.ToString() ?? "";

            var cellBackColor = Row.GetCell(5);
            BackgroundPatternColor = ExcelHelpers.GetColorFromExcel(cellBackColor);

            LineWeight = (int)(Row.GetCell(6)?.NumericCellValue ?? 0);

            Masking = (Row.GetCell(7)?.ToString() == "1") ? true : false;

            //Status
            var cellStatus = Row.GetCell(8);
            string statusString = cellStatus?.ToString() ?? "";

            if (statusString != null && statusString != "")
            {
                Enum.TryParse<ElementUpdateStatus>(statusString, out ElementUpdateStatus res);
                FillRegionStatus = res;
            }

            //NewName
            var cellNewName = Row.GetCell(9);
            string newNameString = cellNewName?.ToString() ?? string.Empty;
            NewName = newNameString;
        }

        private void SetPropertiesBasedOnFilledRegionType(FilledRegionType frt)
        {
            Element = frt;
            Name = frt.Name;

            var fPatternParam = frt.get_Parameter(BuiltInParameter.FOREGROUND_ANY_PATTERN_ID_PARAM);
            var foregroundPatId = fPatternParam?.AsElementId() ?? ElementId.InvalidElementId;

            if (foregroundPatId != null && ((int)foregroundPatId.Value) != -1)
            {
                Element pat = BackGroundLayer.CurrentDoc.GetElement(foregroundPatId);
                if (pat != null)
                {
                    ForegroundPatternName = pat.Name;
                }
            }

            Parameter fgColorParam = frt.LookupParameter("Foreground Pattern Color");
            int rgbInt = fgColorParam?.AsInteger() ?? 0;
            var rgbColor = StringHelpers.GetColorRGBFromInt(rgbInt);
            ForegroundPatternColor = rgbColor;

            var bPatternParam = frt.get_Parameter(BuiltInParameter.BACKGROUND_DRAFT_PATTERN_ID_PARAM);
            var backgroundPatId = bPatternParam?.AsElementId() ?? ElementId.InvalidElementId;

            if (backgroundPatId != null && ((int)backgroundPatId.Value) != -1)
            {
                Element pat = BackGroundLayer.CurrentDoc.GetElement(backgroundPatId);
                if (pat != null)
                {
                    BackgroundPatternName = pat.Name;
                }
            }

            Parameter bgColorParam = frt.LookupParameter("Background Pattern Color");
            int rgbIntBg = bgColorParam?.AsInteger() ?? 0;
            var rgbBgColor = StringHelpers.GetColorRGBFromInt(rgbIntBg);
            BackgroundPatternColor = rgbBgColor;

            Parameter maskingParam = frt.get_Parameter(BuiltInParameter.FILLED_REGION_MASKING);
            int masking = maskingParam?.AsInteger() ?? 0;
            Masking = (masking == 0) ? false : true;

            Parameter lineWeitghtParam = frt.get_Parameter(BuiltInParameter.LINE_PEN);
            int weightValue = lineWeitghtParam?.AsInteger() ?? 0;
            LineWeight = weightValue;
        }

        public static bool Equality(FillRegionRowData a, FillRegionRowData b)
        {
            bool name = a.Name.Trim() == b.Name.Trim();
            bool foregroundPatternName = a.ForegroundPatternName == b.ForegroundPatternName;
            bool foregroundPatternColor= ColorHelpers.AreColorsEqual(a.ForegroundPatternColor, b.ForegroundPatternColor);
            bool BackgroundPatternName = a.BackgroundPatternName == b.BackgroundPatternName;
            bool backgroundPatternColor = ColorHelpers.AreColorsEqual(a.BackgroundPatternColor, b.BackgroundPatternColor);
            bool lineWeight = a.LineWeight == b.LineWeight;
            bool masking = a.Masking == b.Masking;  

            if (name && foregroundPatternName && foregroundPatternColor && BackgroundPatternName && backgroundPatternColor && lineWeight && masking)
            {
                return true;
            }

            if (name)
            {
                a.SetWrongData(name , foregroundPatternName, foregroundPatternColor, BackgroundPatternName, backgroundPatternColor, lineWeight , masking);
            }

            return false;
        }

        private void SetWrongData(bool name, bool foregroundPatternName, bool foregroundPatternColor, bool BackgroundPatternName, bool backgroundPatternColor, bool lineWeight, bool masking)
        {
            WrongInput = "";

            Dictionary<string, bool> keyValuePairs = new Dictionary<string, bool>
            {
                { "Name", name },
                { "Foreground Pattern Name", foregroundPatternName },
                { "Foreground Pattern Color", foregroundPatternColor },
                { "Background Pattern Name", BackgroundPatternName },
                { "Background Pattern Color", backgroundPatternColor },
                { "Line Weight", lineWeight },
                { "Masking", masking }
            };

            foreach (KeyValuePair<string, bool> item in keyValuePairs)
            {
                if (!item.Value)
                {
                    WrongInput += item.Key;
                    WrongInput += ", ";
                }
            }
        }
    }
}
