using Autodesk.Revit.DB;
using GHD_RevitTemplateAutomation.RevitShared.Helpers;
using GHD_RevitTemplateAutomation.RevitShared.Interfaces;
using NPOI.SS.UserModel;
using System;
using System.Collections.Generic;
using System.Linq;
using Color = Autodesk.Revit.DB.Color;
using Parameter = Autodesk.Revit.DB.Parameter;

namespace GHD_RevitTemplateAutomation.RevitShared.Models
{
    public class TextStyleRowData : IRowData
    {
        private string Name;
        public string StyleName;
        private IRow Row;
        public string FontName;
        private ICollection<string> AvailableFonts = new List<string>();
        public double Size;
        public double WidthFactor;
        public double Border;
        public Color Color;
        public string ArrowHeadType;
        public string WrongInput = "";

        public TextStyleRowData(IRow theRow, ICollection<string> availableFonts)
        {
            Row = theRow;
            AvailableFonts = availableFonts;
            SetProperties();
        }

        public TextStyleRowData(Autodesk.Revit.DB.TextNoteType tnt)
        {
            SetPropertiesBasedOnTextNoteType(tnt);
        }

        public string GetName()
        {
            return Name;
        }

        public void SetProperties()
        {
            var cellTextStyleName = Row.GetCell(1);
            string textStyleName = cellTextStyleName?.ToString() ?? "";
            Name = textStyleName;

            var cellFont = Row.GetCell(2);
            string fontName = cellFont?.ToString() ?? "";
            if (!AvailableFonts.Any() || !AvailableFonts.Contains(fontName))
            {
                FontName = "Arial";
            }
            else
            {
                FontName = fontName;
            }

            var cellSize = Row.GetCell(3);
            double val = 0;
            ExcelHelpers.TryGetDouble(cellSize, out val);
            if (val != 0)
            { Size = val; }

            var cellWidthFactor = Row.GetCell(4);
            double valWf = 0;
            ExcelHelpers.TryGetDouble(cellWidthFactor, out valWf);
            if (valWf != 0)
            { WidthFactor = valWf; }

            var cellColor = Row.GetCell(5);
            Color = ExcelHelpers.GetColorFromExcel(cellColor);

            var cellBorder = Row.GetCell(6);
            double valBor = 0;
            ExcelHelpers.TryGetDouble(cellBorder, out valBor);
            if (valBor != 0)
            { Border = valBor; }

            //Arrowhead
            var cellArrowHeadName = Row.GetCell(7);
            string arrowHeadName = cellArrowHeadName?.ToString() ?? "";
            ArrowHeadType = arrowHeadName;

            //Style
            var cellStyle = Row.GetCell(8);
            string styleName = cellStyle?.ToString() ?? "";
            StyleName = styleName;


        }

        private void SetPropertiesBasedOnTextNoteType(TextNoteType tnt)
        {
            Name = tnt.Name;

            var font = tnt.get_Parameter(Autodesk.Revit.DB.BuiltInParameter.TEXT_FONT);
            string fontName = font?.AsString() ?? "";
            FontName = fontName;

            Parameter sizeParam = tnt.get_Parameter(Autodesk.Revit.DB.BuiltInParameter.TEXT_SIZE);

            double size = sizeParam?.AsDouble() ?? 0;
            double sizeReal = UnitUtils.ConvertFromInternalUnits(
                    size,
                BackGroundLayer.GetCorrectUnitTypeBasedOnFile());
            Size = sizeReal;

            Parameter widthFactorParam = tnt.get_Parameter(Autodesk.Revit.DB.BuiltInParameter.TEXT_WIDTH_SCALE);
            double widthFactor = widthFactorParam?.AsDouble() ?? 0;
            WidthFactor = widthFactor;

            Parameter borderParam = tnt.get_Parameter(BuiltInParameter.LEADER_OFFSET_SHEET);
            double border = borderParam?.AsDouble() ?? 0;
            double borderReal = UnitUtils.ConvertFromInternalUnits(
                    border,
                BackGroundLayer.GetCorrectUnitTypeBasedOnFile());
            Border = borderReal;

            Parameter arrowHeadParam = tnt.LookupParameter("Leader Arrowhead");
            ElementId arrowHeadName = arrowHeadParam?.AsElementId() ?? null;
            if (arrowHeadName != null && arrowHeadName.Value != -1)
            {
                var arrowHeadElement = tnt.Document.GetElement(arrowHeadName);
                ArrowHeadType = arrowHeadElement.Name;
            }
            else
            { 
                ArrowHeadType = ""; 
            }

                Parameter colorParam = tnt.LookupParameter("Color");
            int rgbInt = colorParam?.AsInteger() ?? 0;

            var rgbColor = StringHelpers.GetColorRGBFromInt(rgbInt);
            Color = rgbColor;

            string styleName = "";

            Parameter styleUnderline = tnt.get_Parameter(BuiltInParameter.TEXT_STYLE_UNDERLINE);
            double valueUnderline = styleUnderline?.AsInteger() ?? 0;
            if (valueUnderline == 1)
            {
                styleName += "Underline ";
            }

            Parameter styleItalic = tnt.get_Parameter(BuiltInParameter.TEXT_STYLE_ITALIC);
            double valueItalic = styleItalic?.AsInteger() ?? 0;
            if (valueItalic == 1)
            {
                styleName += "/ Italic ";
            }

            Parameter styleBold = tnt.get_Parameter(BuiltInParameter.TEXT_STYLE_BOLD);
            double valueBold = styleBold?.AsInteger() ?? 0;
            if (valueBold == 1)
            {
                styleName += "/ Bold";
            }

            StyleName = styleName;
        }

        public static bool Equality(TextStyleRowData a, TextStyleRowData b)
        {
            bool name = a.Name == b.Name;
            bool styleName = a.StyleName == b.StyleName;
            bool fontname = a.FontName == b.FontName;
            bool size = a.Size - b.Size < 0.1; 
            bool widthFactor= a.WidthFactor-b.WidthFactor < 0.1;
            bool border = a.Border == b.Border;
            bool color = ColorHelpers.AreColorsEqual(a.Color, b.Color);
            bool arrowHeadType = a.ArrowHeadType == b.ArrowHeadType;

            if (name && styleName && fontname && size && widthFactor && border && color &&arrowHeadType)
            {
                return true;
            }

            if (name)
            {
                a.SetWrongData(name, styleName, fontname, size, widthFactor, border, color, arrowHeadType);
            }

            return false;
        }

        private void SetWrongData(bool name, bool styleName, bool fontName, bool size, bool widthFactor, bool border, bool color, bool arrowHeadType)
        {
            WrongInput = "";

            Dictionary<string, bool> keyValuePairs = new Dictionary<string, bool>
            {
                { "Name", name },
                { "StyleName", styleName },
                { "FontName", fontName },
                { "Size", size },
                { "WidthFactor", widthFactor },
                { "Border", border },
                { "Color", color },
                { "ArrowHeadType", arrowHeadType }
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
