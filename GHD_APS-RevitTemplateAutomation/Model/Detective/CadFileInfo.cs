using Autodesk.Revit.DB;
using System;
using System.Collections.Generic;
using System.Text;

namespace GHD_RevitTemplateAutomation.RevitShared.Models.Detective
{
    public class CadFileInfo
    {
        public string Name { get; set; }
        public string Path { get; set; }

        public bool IsLink { get; set; }

        public bool IsPinned { get; set; }
        public WorksetId WorkSetId { get; internal set; }

        public string Region { get; internal set; }
    }
}
