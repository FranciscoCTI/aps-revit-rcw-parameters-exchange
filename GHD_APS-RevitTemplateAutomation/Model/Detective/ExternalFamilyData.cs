using Autodesk.Revit.DB;
using System;
using System.Collections.Generic;
using System.Text;

namespace GHD_RevitTemplateAutomation.RevitShared.Models.Detective
{
    public class ExternalFamilyData
    {
        public Family Element { get; set; }
        public double Complexity { get; set; }

        public ExternalFamilyData(Family element, double sizeInMB)
        {
            Element = element;
            Complexity = sizeInMB;
        }
    }
}
