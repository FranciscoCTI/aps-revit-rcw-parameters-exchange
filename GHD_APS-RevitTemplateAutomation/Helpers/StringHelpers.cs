using Autodesk.Revit.DB;
using GHD_RevitTemplateAutomation.Helpers;
using Microsoft.Win32;
using System;
using System.IO;
using System.Linq;
using System.Reflection;

namespace GHD_RevitTemplateAutomation.RevitShared.Helpers
{
    internal static class StringHelpers
    {

        internal static string GetApplicationName(this string s) 
        {
            string assembly = Assembly.GetExecutingAssembly().GetName().ToString();
            string fullName = assembly.Split(',').First();
            string year = fullName.Split('_').Last();

            string nameOfTheApp = "GHD_RevitTemplateAutomation";

            return nameOfTheApp + "_" + year;
        }

        public static string SelectFolder(string info)
        {
            var ofd = new OpenFileDialog
            {
                Title = info,
                CheckFileExists = false,
                CheckPathExists = true,
                Filter = "Folder|*.thisfolder",
                FileName = "Folder selected",
            };


            if (ofd.ShowDialog() == true)
            {
                string realFileName = Path.GetDirectoryName(ofd.FileName);
                return realFileName;
            }

            return null;
        }

        internal static LinePatternSegmentType GetSegmentTypeFromString(string lps)
        {
            switch (lps.Trim())
            {
                case "Dash":
                    return LinePatternSegmentType.Dash;
                case "Dot":
                    return LinePatternSegmentType.Dot;
                case "Space":
                    return LinePatternSegmentType.Space;
                default:
                    return LinePatternSegmentType.Invalid;
            }
        }

        internal static Enums.GHDDimensionType GetDimensionTypeFromString(string dimensionTypeStr)
        {
            Enum.TryParse<Enums.GHDDimensionType>(dimensionTypeStr, true, out var style);

            return (Enums.GHDDimensionType)style;
        }

        public static int GetLineColorFromSystemColor(System.Drawing.Color color)
        {
            return color.R | (color.G << 8) | (color.B << 16);
        }


        public static string RevitColorToRgbString(Autodesk.Revit.DB.Color c)
        {
            if (c == null || !c.IsValid) return "";
            return $"RGB({c.Red},{c.Green},{c.Blue})";
        }


        public static string GetCompressedName(string name)
        {
            string noSpaces = name.Replace(" ", "");
            string noDash = noSpaces.Replace("-", "");
            string noBotDash = noDash.Replace("_", "");

            return noBotDash.ToUpper();
        }

        internal static int GetElevationBase(string elevationBaseString)
        {
            if (elevationBaseString == "Project Base Point")
            {
                return 0;
            }
            else if (elevationBaseString == "Survey Point")
            {
                return 1;
            }
            else if (elevationBaseString == "Relative")
            {
                return 2; 
            }
            else if (elevationBaseString == "Internal Origin")
            { 
                return 2; 
            }
            return 0;
        }

        internal static Color GetColorRGBFromInt(int rgbInt)
        {
            byte r = (byte)(rgbInt & 0xFF);
            byte g = (byte)((rgbInt >> 8) & 0xFF);
            byte b = (byte)((rgbInt >> 16) & 0xFF);

            return new Color(r, g, b);
        }

        internal static string GetPrefix(string name)
        {
            if (name.Contains("_"))
            {
                string[] parts = name.Split('_');
                return parts[0];
            }
            else if (name.Contains("-"))
            {
                string[] parts = name.Split('-');
                return parts[0];
            }
            else
            {
                return "No prefix";
            }
        }
    }
}
