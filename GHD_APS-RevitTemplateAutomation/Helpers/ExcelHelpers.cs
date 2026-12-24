using GHD_RevitTemplateAutomation.Helpers;
using NPOI.SS.UserModel;
using NPOI.XSSF.UserModel;
using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Color= Autodesk.Revit.DB.Color;

namespace GHD_RevitTemplateAutomation.RevitShared.Helpers
{
    public class ExcelHelpers
    {
        public static ISheet GetSheet(string excelfilePath, int sheetNum)
        {
            ISheet sheet = null;

            try
            {
                var fs = new FileStream(excelfilePath, FileMode.Open, FileAccess.Read);
                var workbook = new XSSFWorkbook(fs);
                sheet = workbook.GetSheetAt(sheetNum);

                return sheet;
            }
            catch (System.Exception)
            {
                return sheet;
            }
        }

        public static bool TryGetDouble(ICell cell, out double value)
        {
            value = 0;

            if (cell == null)
                return false;

            switch (cell.CellType)
            {
                case CellType.Numeric:
                    value = cell.NumericCellValue;
                    return true;

                case CellType.String:
                    return double.TryParse(
                        cell.StringCellValue,
                        NumberStyles.Any,
                        CultureInfo.InvariantCulture,
                        out value);

                case CellType.Boolean:
                    value = cell.BooleanCellValue ? 1.0 : 0.0;
                    return true;

                default:
                    return false;
            }
        }

        public static bool TryParseLength(string text, out double value)
        {
            value = 0;

            if (string.IsNullOrWhiteSpace(text))
                return false;

            text = text.Trim();

            // First try normal decimal number
            if (double.TryParse(
                text,
                NumberStyles.Any,
                CultureInfo.InvariantCulture,
                out value))
            {
                return true;
            }

            // Architectural format: -8' 11 9/32"
            bool negative = text.StartsWith("-");

            if (negative)
                text = text.Substring(1).Trim();

            int feet = 0;
            double inches = 0;

            // Feet
            int footIndex = text.IndexOf('\'');

            if (footIndex >= 0)
            {
                if (!int.TryParse(text.Substring(0, footIndex).Trim(), out feet))
                    return false;

                text = text.Substring(footIndex + 1).Trim();
            }

            // Remove inch symbol
            text = text.TrimEnd('"').Trim();

            if (!string.IsNullOrEmpty(text))
            {
                string[] parts = text.Split(
                    ' ',
                    StringSplitOptions.RemoveEmptyEntries);

                foreach (string part in parts)
                {
                    // Fraction: 9/32
                    if (part.Contains('/'))
                    {
                        string[] fraction = part.Split('/');

                        if (fraction.Length != 2 ||
                            !double.TryParse(fraction[0], NumberStyles.Any,
                                CultureInfo.InvariantCulture, out double numerator) ||
                            !double.TryParse(fraction[1], NumberStyles.Any,
                                CultureInfo.InvariantCulture, out double denominator) ||
                            denominator == 0)
                        {
                            return false;
                        }

                        inches += numerator / denominator;
                    }
                    else
                    {
                        // Whole inches
                        if (!double.TryParse(
                            part,
                            NumberStyles.Any,
                            CultureInfo.InvariantCulture,
                            out double wholeInches))
                        {
                            return false;
                        }

                        inches += wholeInches;
                    }
                }
            }

            value = feet + inches / 12.0;

            if (negative)
                value = -value;

            return true;
        }

        public static Color GetColorFromExcel(ICell cell)
        {
            Color Color = null;

            string stringValue = cell?.ToString() ?? "No color";

            if (string.IsNullOrEmpty(stringValue))
            {
                return new Color(0,0,0);
            }

            //If is an revit color written as string
            if (Constants.REVIT_COLORS.Contains(stringValue.ToUpper()))
            {
                int valueR = 0;
                int valueG = 0;
                int valueB = 0;

                GetColorValuesFromString(stringValue, out valueR, out valueG, out valueB);

                Color = new Color((byte)valueR, (byte)valueG, (byte)valueB);
                return Color;
            }

            //If it´s a comma separated RGB
            if (IsCommaSeparated(stringValue))
            {
                int[] parts = stringValue
                .Split(',')
                .Select(p => p.Trim())
                .Where(p => int.TryParse(p, out _))
                .Select(int.Parse)
                .ToArray();

                if (parts.Length == 3)
                {
                    int r = parts[0];
                    int g = parts[1];
                    int b = parts[2];

                    // Valid RGB components, each should be 0–255

                    Color = new Color((byte)r, (byte)g, (byte)b);
                }
                else
                {
                    // Not a valid RGB string
                    return new Color(0, 0, 0);
                }
            }

            return Color;
        }

        public static bool IsCommaSeparated(string input)
        {
            return Regex.IsMatch(input, @"^\d+,\d+,\d+$");
        }

        private static void GetColorValuesFromString(string stringValue, out int valueR, out int valueG, out int valueB)
        {
            switch (stringValue.ToUpper())
            {
                case "RED":
                    valueR = 255;
                    valueG = 0;
                    valueB = 0;
                    break;
                case "YELLOW":
                    valueR = 255;
                    valueG = 255;
                    valueB = 0;
                    break;
                case "GREEN":
                    valueR = 0;
                    valueG = 255;
                    valueB = 0;
                    break;
                case "CYAN":
                    valueR = 0;
                    valueG = 255;
                    valueB = 255;
                    break;
                case "BLUE":
                    valueR = 0;
                    valueG = 0;
                    valueB = 255;
                    break;
                case "MAGENTA":
                    valueR = 255;
                    valueG = 0;
                    valueB = 255;
                    break;
                case "WHITE":
                    valueR = 255;
                    valueG = 255;
                    valueB = 255;
                    break;
                case "BLACK":
                    valueR = 0;
                    valueG = 0;
                    valueB = 0;
                    break;
                default:
                    valueR = 0;
                    valueG = 0;
                    valueB = 0;
                    break;
            }
        }

        internal static Enums.GHDDiscipline GetAECDisciplineFromString(string stringDiscipline)
        {
            switch (StringHelpers.GetCompressedName(stringDiscipline))
            {
                case "ARCHITECTURAL":
                    return Enums.GHDDiscipline.AR;
                case "ARCHITECTURE":
                    return Enums.GHDDiscipline.AR;
                case "STRUCTURAL":
                    return Enums.GHDDiscipline.ST;
                case "STRUCTURE":
                    return Enums.GHDDiscipline.ST;
                case "PLUMBING":
                    return Enums.GHDDiscipline.PP;
                case "HVAC":
                    return Enums.GHDDiscipline.MH;
                case "FIREPROTECTION":
                    return Enums.GHDDiscipline.FI;
                case "CIVIL":
                    return Enums.GHDDiscipline.CI;
                case "ELECTRICAL":
                    return Enums.GHDDiscipline.EE;
                case "COMMUNICATIONS":
                    return Enums.GHDDiscipline.TT;
                case "TELECOMMUNICATIONS":
                    return Enums.GHDDiscipline.TT;
                case "TELECOMUNICATIONS":
                    return Enums.GHDDiscipline.TT;
                case "MECHANICAL":
                    return Enums.GHDDiscipline.MH;
                case "PROCESS":
                    return Enums.GHDDiscipline.DM;
                case "COORDINATION":
                    return Enums.GHDDiscipline.ES;
                default:
                    return Enums.GHDDiscipline.None;
            }
        }

        internal static Autodesk.Revit.DB.ViewDiscipline GetRevitDisciplineFromString(string stringDiscipline)
        {
            switch (StringHelpers.GetCompressedName(stringDiscipline))
            {
                case "ARCHITECTURAL":
                    return Autodesk.Revit.DB.ViewDiscipline.Architectural;
                case "ARCHITECTURE":
                    return Autodesk.Revit.DB.ViewDiscipline.Architectural;
                case "STRUCTURAL":
                    return Autodesk.Revit.DB.ViewDiscipline.Structural;
                case "STRUCTURE":
                    return Autodesk.Revit.DB.ViewDiscipline.Structural;
                case "PLUMBING":
                    return Autodesk.Revit.DB.ViewDiscipline.Plumbing;
                case "HVAC":
                    return Autodesk.Revit.DB.ViewDiscipline.Mechanical;
                case "FIREPROTECTION":
                    return Autodesk.Revit.DB.ViewDiscipline.Mechanical;
                case "CIVIL":
                    return Autodesk.Revit.DB.ViewDiscipline.Structural;
                case "ELECTRICAL":
                    return Autodesk.Revit.DB.ViewDiscipline.Electrical;
                case "COMMUNICATIONS":
                    return Autodesk.Revit.DB.ViewDiscipline.Electrical;
                case "MECHANICAL":
                    return Autodesk.Revit.DB.ViewDiscipline.Mechanical;
                case "PROCESS":
                    return Autodesk.Revit.DB.ViewDiscipline.Mechanical;
                case "COORDINATION":
                    return Autodesk.Revit.DB.ViewDiscipline.Coordination;
                default:
                    return Autodesk.Revit.DB.ViewDiscipline.Coordination;
            }
        }

        internal static Autodesk.Revit.DB.ViewType GetViewTypeFromString(string stringViewType)
        {
            switch (StringHelpers.GetCompressedName(stringViewType))
            {
                case "PLANVIEW":
                    return Autodesk.Revit.DB.ViewType.FloorPlan;
                case "FLOOR":
                    return Autodesk.Revit.DB.ViewType.FloorPlan;
                case "FLOORPLAN":
                    return Autodesk.Revit.DB.ViewType.FloorPlan;
                case "CEILINGPLAN":
                    return Autodesk.Revit.DB.ViewType.CeilingPlan;
                case "CEILING":
                    return Autodesk.Revit.DB.ViewType.CeilingPlan;
                case "CEILINGVIEW":
                    return Autodesk.Revit.DB.ViewType.CeilingPlan;
                case "REFLECTEDCEILINGPLAN":
                    return Autodesk.Revit.DB.ViewType.CeilingPlan;
                case "3D":
                    return Autodesk.Revit.DB.ViewType.ThreeD;
                case "3DVIEW":
                    return Autodesk.Revit.DB.ViewType.ThreeD;
                case "PERSPECTIVE":
                    return Autodesk.Revit.DB.ViewType.ThreeD;
                case "CAMERA":
                    return Autodesk.Revit.DB.ViewType.ThreeD;
                case "SECTION":
                    return Autodesk.Revit.DB.ViewType.Section;
                case "SECTIONVIEW":
                    return Autodesk.Revit.DB.ViewType.Section;
                case "ELEVATION":
                    return Autodesk.Revit.DB.ViewType.Elevation;
                case "ELEVATIONVIEW":
                    return Autodesk.Revit.DB.ViewType.Elevation;
                case "DETAIL":
                    return Autodesk.Revit.DB.ViewType.Detail;
                default:
                    return Autodesk.Revit.DB.ViewType.Undefined;
            }
        }

        internal static Autodesk.Revit.DB.ViewDetailLevel GetDetailLevelFromString(string stringDetailLevel)
        {
            switch (StringHelpers.GetCompressedName(stringDetailLevel))
            {
                case "COARSE":
                    return Autodesk.Revit.DB.ViewDetailLevel.Coarse;
                case "MEDIUM":
                    return Autodesk.Revit.DB.ViewDetailLevel.Medium;
                case "FINE":
                    return Autodesk.Revit.DB.ViewDetailLevel.Fine;
                default:
                    return Autodesk.Revit.DB.ViewDetailLevel.Coarse;
            }
        }

        internal static Autodesk.Revit.DB.DisplayStyle GetDisplayStyleFromString(string stringDisplayStyle)
        {
            switch (StringHelpers.GetCompressedName(stringDisplayStyle))
            {
                case "WIREFRAME":
                    return Autodesk.Revit.DB.DisplayStyle.Wireframe;
                case "HIDDENLINE":
                    return Autodesk.Revit.DB.DisplayStyle.HLR;
                case "HLR":
                    return Autodesk.Revit.DB.DisplayStyle.HLR;
                case "SHADING":
                    return Autodesk.Revit.DB.DisplayStyle.Shading;
                case "REALISTIC":
                    return Autodesk.Revit.DB.DisplayStyle.Realistic;
                case "SHADINGWITHEDGES":
                    return Autodesk.Revit.DB.DisplayStyle.ShadingWithEdges;
                case "RENDERING":
                    return Autodesk.Revit.DB.DisplayStyle.Rendering;
                case "FLATCOLORS":
                    return Autodesk.Revit.DB.DisplayStyle.FlatColors;
                case "TEXTURES":
                    return Autodesk.Revit.DB.DisplayStyle.Textures;
                default:
                    return Autodesk.Revit.DB.DisplayStyle.ShadingWithEdges;
            }
        }
    }
}
