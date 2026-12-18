using System;
using System.Collections.Generic;
using System.Text;
using RColor = Autodesk.Revit.DB.Color;
using SColor = System.Drawing.Color;

namespace GHD_RevitTemplateAutomation.RevitShared.Helpers
{
    internal static class ColorHelpers
    {
        public static bool AreColorsEqual(RColor color1, RColor color2)
        {
            bool r = color1.Red == color2.Red;
            bool g = color1.Green == color2.Green;
            bool b = color1.Blue == color2.Blue;

            return r && g && b;
        }
    }
}
