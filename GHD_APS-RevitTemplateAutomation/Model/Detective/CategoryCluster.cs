using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using NPOI.POIFS.Properties;
using System;
using System.Collections.Generic;
using System.Text;

namespace GHD_RevitTemplateAutomation.RevitShared.Models.Detective
{
    internal class CategoryCluster
    {
        public Category Main { get; set; }

        public List<Category> SubCategories { get; set; } = new List<Category>();

        public CategoryCluster(Category parent) 
        {
            Main = parent;

            foreach (Category sub in Main.SubCategories)
            {
                // Built-in categories always map to BuiltInCategory enum
                if (!Enum.IsDefined(typeof(BuiltInCategory), sub.Id.Value))
                {
                    SubCategories.Add(sub);
                }
            }
        }
    }
}
