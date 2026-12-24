using Autodesk.Revit.DB;
using System;
using System.Collections.Generic;
using System.Text;

namespace GHD_RevitTemplateAutomation.RevitShared.Models.Detective
{
    public class ImageInformation
    {
        public string Name { get; set; }
        public string Description { get; set; }
        public double Width { get; set; }
        public double Weight { get; set; }
        public double Height { get; set; }
        public XYZ Location { get; internal set; }
        public bool IsLink { get; internal set; }
        public bool IsLoaded { get; internal set; }


        public ImageInformation() { }

    }
}
