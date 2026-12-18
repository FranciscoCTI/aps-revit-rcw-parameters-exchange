using GHD_RevitTemplateAutomation.Helpers;
using GHD_RevitTemplateAutomation.RevitShared.Models;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace GHD_RevitTemplateAutomation.RevitShared.Helpers
{
    public static class UnitSystemHelpers
    {
        public static string SwapPatternUnitSystem(LinePatternRowData rd)
        {
            if (BackGroundLayer.UnitSystemOfThisFile == Enums.UnitSystem.IMP)
            {
                return SwapPatternToImperial(rd);
            }
            else
            {
                return SwapPatternToMetric(rd);
            }
        }

        internal static string SwapLineStyleUnitSystem(LineStyleRowData rd, List<LineStyleRowData> complaint)
        {

            if (BackGroundLayer.UnitSystemOfThisFile == Enums.UnitSystem.IMP)
            {
                SwapLineStyleToImperial(rd);
            }
            else
            {
                SwapLineStyleToMetric(rd);
            }
            return rd.GetName();
        }

        private static void SwapLineStyleToMetric(LineStyleRowData rd)
        {
            //Change the name
            string originalName = rd.GetName();

            bool hasMetricUnits =
                originalName.Contains("mm") ||
                originalName.Contains("cm") ||
                originalName.Contains(" m");

            bool hasImperialUnits = originalName.Contains('"') ||
                originalName.Contains('\'') ||
                originalName.Contains('/')
                ;

            if (hasImperialUnits)
            {
                string result = ConvertPatternNameToMetric(originalName);
                rd.SetName(result);
            }
            else if (hasMetricUnits)
            {
                rd.SetName(originalName);
            }else
            {
                //Get a distance and set the name




            }

            //Change the patt

            
        }

        private static void SwapLineStyleToImperial(LineStyleRowData rd)
        {
            
        }

        public static string SwapPatternToMetric(LinePatternRowData rd)
        {
            string originalName = rd.GetName();

            bool hasMetricUnits =
                originalName.Contains("mm") ||
                originalName.Contains("cm") ||
                originalName.Contains(" m");

            bool hasImperialUnits = originalName.Contains('"') ||
                originalName.Contains('\'') ||
                originalName.Contains('/')
                ;

            if (hasImperialUnits)
            {
                string result = ConvertPatternNameToMetric(originalName);
                return result;
            }
            else if (hasMetricUnits)
            {
                return originalName;
            }
            else
            {
                var measure = rd.RowDataList[3];
                double mm = double.Parse(measure);
                mm = Math.Round(mm / 0.5) * 0.5;

                string newName = originalName + " (" + mm.ToString() + "mm)";
                return newName;
            }
        }

        public static string SwapPatternToImperial(LinePatternRowData rd)
        {
            string originalName = rd.GetName();

            bool hasMetricUnits =
                originalName.Contains("mm") ||
                originalName.Contains("cm") ||
                originalName.Contains(" m");

            bool hasImperialUnits = originalName.Contains('"') ||
                originalName.Contains('\'') ||
                originalName.Contains('/')
                ;

            if (hasMetricUnits)
            {
                string result = ConvertPatternNameToImperial(originalName);
                return result;
            }
            else if (hasImperialUnits)
            {
                return originalName;
            }

            else
            {
                var measure = rd.RowDataList[3];

                double mm = double.Parse(measure);

                string imperialValue = MmToImperialString(mm);

                string newName = $"{originalName} ({imperialValue})";

                return newName;
            }
        }

        private static string MmToImperialString(double mm)
        {
            double inches = mm / 25.4;

            // Round to nearest 1/16"
            double rounded = Math.Round(inches * 16) / 16;

            return ToFractionalInches(rounded);
        }

        private static string ToFractionalInches(double inches)
        {
            int whole = (int)Math.Floor(inches);

            double fraction = inches - whole;

            int numerator = (int)Math.Round(fraction * 16);
            int denominator = 16;

            // Simplify fraction
            int gcd = Gcd(numerator, denominator);

            numerator /= gcd;
            denominator /= gcd;

            if (numerator == 0)
                return $"{whole}\"";

            if (whole == 0)
                return $"{numerator}/{denominator}\"";

            return $"{whole} {numerator}/{denominator}\"";
        }

        private static int Gcd(int a, int b)
        {
            while (b != 0)
            {
                int t = b;
                b = a % b;
                a = t;
            }

            return Math.Abs(a);
        }

        public static string ConvertPatternNameToMetric(string patternName)
        {
            if (patternName.Contains('_'))
            {
                var parts = patternName.Split('_');

                string partA = parts[0];
                string partAClean = Regex.Replace(partA, @"\d+$", "");

                patternName = partAClean + parts[1];
            }

            Match match = Regex.Match(patternName, @"\b(\d+\s+\d+/\d+|\d+/\d+)\b(?:"")?");

            if (!match.Success)
                return patternName;

            string imperialValue = match.Groups[1].Value;

            double inches = ParseImperialInches(imperialValue);

            double mm = inches * 25.4;

            mm = Math.Round(mm / 0.5) * 0.5;

            string prefix = patternName.Substring(0, match.Index).Trim();

            return $"{prefix} ({mm:F1}mm)";
        }

        private static string ConvertPatternNameToImperial(string patternName)
        {
            return Regex.Replace(
                patternName,
                @"\(?\s*(\d+(\.\d+)?)\s*mm\s*\)?",
                match =>
                {
                    double mm = double.Parse(
                        match.Groups[1].Value,
                        CultureInfo.InvariantCulture);

                    double inches = mm / 25.4;

                    // Round to nearest 1/16"
                    inches = Math.Round(inches * 16) / 16.0;

                    return InchesToFraction(inches);
                },
                RegexOptions.IgnoreCase);
        }

        private static string InchesToFraction(double inches)
        {
            int whole = (int)Math.Floor(inches);

            int denominator = 16;
            int numerator = (int)Math.Round((inches - whole) * denominator);

            if (numerator == denominator)
            {
                whole++;
                numerator = 0;
            }

            if (numerator > 0)
            {
                int gcd = Gcd(numerator, denominator);
                numerator /= gcd;
                denominator /= gcd;
            }

            if (numerator == 0)
            {
                return $"{whole}\"";
            }

            if (whole == 0)
            {
                return $"{numerator}/{denominator}\"";
            }

            return $"{whole} {numerator}/{denominator}\"";
        }

        private static double ParseImperialInches(string value)
        {
            value = value.Trim();

            // 1 1/2
            if (value.Contains(' '))
            {
                string[] parts = value.Split(' ');
                return double.Parse(parts[0]) + ParseFraction(parts[1]);
            }

            // 1/2
            if (value.Contains('/'))
            {
                return ParseFraction(value);
            }

            // 2.5
            return double.Parse(value, CultureInfo.InvariantCulture);
        }

        private static double ParseFraction(string fraction)
        {
            string[] parts = fraction.Split('/');

            return double.Parse(parts[0]) /
                   double.Parse(parts[1]);
        }

       
    }
}
