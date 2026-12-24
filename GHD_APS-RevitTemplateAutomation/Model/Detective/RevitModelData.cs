using Autodesk.Revit.DB;
using System;
using System.Collections.Generic;
using System.Text;

namespace GHD_RevitTemplateAutomation.RevitShared.Models.Detective
{
    public class RevitModelData
    {
        public string Name { get; set;}
        public string Description { get; set;}
        public int Size { get; set;}
        public string Path { get; internal set; }
        public Guid ServerId { get; internal set; }
        public string LinkedModelId { get; internal set; }
        public bool IsOverlay { get; internal set; }
        public bool IsPinned { get; internal set; }
        public WorksetId Workset { get; internal set; }

        public string Region { get; internal set; }

    }
}
