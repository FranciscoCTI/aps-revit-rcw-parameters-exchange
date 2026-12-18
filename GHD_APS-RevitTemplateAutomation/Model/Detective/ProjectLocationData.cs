using System;
using System.Collections.Generic;
using System.Text;
using Autodesk.Revit.DB;

namespace GHD_RevitTemplateAutomation.RevitShared.Models.Detective
{
    public class ProjectLocationData
    {
            public XYZ Location { get; set; }
            public double EastWest { get; set; }
            public double NorthSouth { get; set; }
            public double Elevation { get; set; }
            public double AngleToTN { get; set; }
    }
}
