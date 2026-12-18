using System;
using System.Collections.Generic;
using Color= Autodesk.Revit.DB.Color;

namespace GHD_RevitTemplateAutomation.RevitShared.Helpers
{
    public static class Constants
    {
        public static Color RED_COLOR = new Color(255, 0, 0);
        public static Color BLUE_COLOR = new Color(0, 0, 255);
        public static Color YELLOW_COLOR = new Color(255, 255, 0);

        public static List<string> REVIT_COLORS = new List<String>()
        {
            "RED",
            "YELLOW",
            "GREEN",
            "CYAN",
            "BLUE",
            "MAGENTA",
            "WHITE",
            "BLACK"
        };

        public static string PROJECT_PREFIX = "GHD";

        public static List<string> ARROWS_CANNOT_BE_REMOVED = new List<string>()
        {
            "Arrow Open 90 Degree 1.5mm",
            "",
            "Arrow"
        };
    }
}
