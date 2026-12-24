using Autodesk.Revit.DB;
using System;
using System.Collections.Generic;
using System.Text;

namespace GHD_RevitTemplateAutomation.RevitShared.Models.Detective
{
    public class SkpInformation
    {
        public string Name { get; set; }

        public bool IsLink { get; set; }
        public XYZ Location { get; internal set; }

        public WorksetId WorksetId { get; internal set; }

        public bool IsPinned { get; internal set; }

        public bool IsCloud { get; internal set; }

        public SkpInformation() 
        { 
            
        }
    }
}
