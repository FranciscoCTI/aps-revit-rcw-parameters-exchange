using Autodesk.Revit.DB;
using System;
using System.Collections.Generic;
using System.Text;

namespace GHD_RevitTemplateAutomation.RevitShared.Models.Detective
{
    public class RoomData
    {
        public ElementId Id { get; set; }

        public string Name { get; set; }
        public string Description { get; set; }
        public string Number { get; set; }

        public double Area { get; set; }

        public double Volume { get; set; }

        public string Level { get; set; }

        public double UnboundedHeight { get; set; }

        public bool IsPlaced { get; set; }

        public bool HasBoundedHeight { get; set; }

        public bool IsEnclosed { get; set; }





        public RoomData() { }


    }
}
