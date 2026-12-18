using Autodesk.Revit.DB;
using System;
using System.Collections.Generic;
using System.Text;

namespace GHD_RevitTemplateAutomation.RevitShared.Models.Detective
{
    public class MonitoringElementData
    {
        public Element Element { get; set; }

        public RevitLinkInstance LinkInstance { get; set; }

        public Category Category { get; set; }

        public MonitoringElementData(Autodesk.Revit.DB.Element item, Autodesk.Revit.DB.RevitLinkInstance link) 
        {
            Element = item;
            LinkInstance = link;
            Category = item.Category;
        }


    }
}
