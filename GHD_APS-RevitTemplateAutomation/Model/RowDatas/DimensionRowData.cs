using Autodesk.Revit.DB;
using GHD_RevitTemplateAutomation.Helpers;
using GHD_RevitTemplateAutomation.RevitShared.Helpers;
using GHD_RevitTemplateAutomation.RevitShared.Interfaces;
using NPOI.SS.UserModel;
using System;
using System.Collections.Generic;
using System.Linq;

using Color = Autodesk.Revit.DB.Color;

namespace GHD_RevitTemplateAutomation.RevitShared.Models
{
    public class DimensionRowData: IRowData
    {
        private string Name;
        private IRow Row;
        public string FontName;
        public double FontSize;
        public string TickMarkType;
        public int TickMarkWeight;
        public int LineWeight;
        public Color Color;
        public Enums.GHDDimensionType DimensionType;
        public FamilySymbol Symbol;
        public int ElevationBase;
        public string WrongInput = "";

        private ICollection<string> AvailableFonts = new List<string>();

        public DimensionRowData(IRow theRow)
        {
            Row = theRow;
            AvailableFonts = RevitGeometryHelpers.GetInstalledFonts();
            SetProperties();
        }

        public DimensionRowData(DimensionType dt)
        {
            SetPropertiesBasedOnDimensionType(dt);
        }

        public string GetName()
        {
            return Name;
        }

        public void SetProperties()
        {
            var cellDimensionName = Row.GetCell(1);
            string dimensionName = cellDimensionName?.ToString() ?? "";
            Name = dimensionName.Trim();

            var cellDimensionType = Row.GetCell(2);
            string dimensionTypeStr = cellDimensionType?.ToString() ?? "";
            DimensionType = StringHelpers.GetDimensionTypeFromString(dimensionTypeStr);

            var cellFont = Row.GetCell(3);
            string fontName = cellFont?.ToString() ?? "";
            if (!AvailableFonts.Any() || !AvailableFonts.Contains(fontName))
            {
                FontName = "Arial";
            }else
            { 
                FontName = fontName;
            }

            var cellColor = Row.GetCell(4);
            Color = ExcelHelpers.GetColorFromExcel(cellColor);

            var cellSize = Row.GetCell(5);
            double val = 0;
            ExcelHelpers.TryGetDouble(cellSize, out val);
            if (val != 0)
            { FontSize = val; }

            var cellThickMarkName = Row.GetCell(6);
            string thickMarkName = cellThickMarkName?.ToString() ?? "";
            TickMarkType = thickMarkName;

            var cellThicknessWeight = Row.GetCell(7);
            ExcelHelpers.TryGetDouble(cellThicknessWeight, out val);
            if (val != 0)
            { 
                TickMarkWeight = (int)val;
            }

            var lineWeight = Row.GetCell(10);
            ExcelHelpers.TryGetDouble(lineWeight, out val);
            if (val != 0)
            {
                LineWeight = (int)val;
            }

            var cellSymbol = Row.GetCell(8);
            string symbolName = cellSymbol?.ToString() ?? "";
            var allInfo = symbolName.Split(':');

            var family = allInfo[0].Trim();
            var type = allInfo.Length > 1 ? allInfo[1].Trim() : "";
            Symbol = RevitGeometryHelpers.GetFamilySymbolByName(type, family);

            //ElevationBase
            var elevationBaseCell = Row.GetCell(9);
            string elevationBaseString = elevationBaseCell?.ToString() ?? "";
            ElevationBase = StringHelpers.GetElevationBase(elevationBaseString);
        }

        private void SetPropertiesBasedOnDimensionType(DimensionType dt)
        {
            Name = dt.Name;

            var fontParam = dt.get_Parameter(Autodesk.Revit.DB.BuiltInParameter.TEXT_FONT);
            string fontName = fontParam?.AsString() ?? "";
            FontName = fontName;

            var sizeParam = dt.get_Parameter(BuiltInParameter.TEXT_SIZE);
            double size = sizeParam?.AsDouble() ?? 0;
            double sizeReal = UnitUtils.ConvertFromInternalUnits(
                    size,
                BackGroundLayer.GetCorrectUnitTypeBasedOnFile());
            FontSize = sizeReal;

            var thickMarkTypeParam = dt.get_Parameter(BuiltInParameter.DIM_LEADER_ARROWHEAD);
            var thickMarkTypeId = thickMarkTypeParam?.AsElementId() ?? ElementId.InvalidElementId;

            if (thickMarkTypeId != null && ((int)thickMarkTypeId.Value) != -1)
            {
                Element thickMark = BackGroundLayer.CurrentDoc.GetElement(thickMarkTypeId);
                if (thickMark != null)
                {
                    TickMarkType = thickMark.Name;
                }
            }
            else
            { 
                TickMarkType = ""; 
            }

            Parameter tckWeightParam = dt.get_Parameter(BuiltInParameter.TICK_MARK_PEN);
            int weight = tckWeightParam?.AsInteger() ?? 0;
            TickMarkWeight = weight;

            Parameter lineWeightParam = dt.get_Parameter(BuiltInParameter.LINE_PEN);
            int lineWeight = lineWeightParam?.AsInteger() ?? 0;
            LineWeight = lineWeight;

            Parameter colorParam = dt.LookupParameter("Color");
            int rgbInt = colorParam?.AsInteger() ?? 0;
            var rgbColor = StringHelpers.GetColorRGBFromInt(rgbInt);
            Color = rgbColor;

            var dimStyle = dt.StyleType;
            var dimensionStyleGHD = RevitGeometryHelpers.GetDimensionTypeGHD(dimStyle);
            DimensionType = dimensionStyleGHD;

            if (DimensionType == Enums.GHDDimensionType.SpotElevation)
            {
                Parameter symbolParam = dt.get_Parameter(BuiltInParameter.SPOT_ELEV_SYMBOL);
                var symbolId = symbolParam?.AsElementId() ?? null;
                var symbolElement = BackGroundLayer.CurrentDoc.GetElement(symbolId);

                if (symbolElement != null && symbolElement is FamilySymbol fs)
                {
                    Symbol = fs;
                }

                Parameter elevBaseParam = dt.get_Parameter(BuiltInParameter.SPOT_COORDINATE_BASE);

                int elevBaseValue = elevBaseParam?.AsInteger()?? 0;
                ElevationBase = elevBaseValue;

            }
        }

        public static bool Equality(DimensionRowData a, DimensionRowData b)
        {
            bool name = a.Name == b.Name;
            bool fontname = a.FontName == b.FontName;
            bool fontSize = Math.Round(a.FontSize,2) == Math.Round(b.FontSize,2);
            bool tickMarkType = a.TickMarkType == b.TickMarkType;
            bool tickMarkWeight = a.TickMarkWeight == b.TickMarkWeight;
            bool lineWeight = a.LineWeight == b.LineWeight;
            bool color = ColorHelpers.AreColorsEqual(a.Color, b.Color);
            bool dimensionType = a.DimensionType == b.DimensionType;
            bool elevationBase = true;
            bool symbol = true;

            if (a.DimensionType == Enums.GHDDimensionType.SpotElevation)
            {
                elevationBase = a.ElevationBase == b.ElevationBase;

                if (a.Symbol == null && b.Symbol == null)
                {
                    symbol = true;
                }

                else if ((a.Symbol == null && b.Symbol!=null) || (a.Symbol != null && b.Symbol == null))
                {
                    symbol = false;
                }

                else if (a.Symbol != null && b.Symbol != null)
                {
                    symbol = a.Symbol.Name == b.Symbol.Name;
                }
            }

            if (name && fontname && fontSize && tickMarkType && tickMarkWeight && lineWeight && color && dimensionType && elevationBase && symbol)
            {
                return true;
            }

            if (name && dimensionType)
            {
                a.SetWrongData(name, fontname, fontSize, tickMarkType, tickMarkWeight, lineWeight, color, dimensionType, elevationBase, symbol);
            }
            
            return false;
        }

        private void SetWrongData(bool name, bool fontname, bool fontSize, bool tickMarkType, bool tickMarkWeight, bool lineWeight, bool color, bool dimensionType, bool elevationBase, bool symbol)
        {
            WrongInput = "";

            Dictionary<string, bool> keyValuePairs = new Dictionary<string, bool>
            {
                { "Name", name },
                { "FontName", fontname },
                { "FontSize", fontSize },
                { "TickMarkType", tickMarkType },
                { "TickMarkWeight", tickMarkWeight },
                { "LineWeight", lineWeight },
                { "Color", color },
                { "DimensionType", dimensionType },
                { "ElevationBase", elevationBase },
                { "Symbol", symbol }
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
