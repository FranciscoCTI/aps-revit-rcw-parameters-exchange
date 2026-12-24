using Autodesk.Revit.DB;
using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Linq;
using System.Text;

namespace GHD_RevitTemplateAutomation.RevitShared.Models.Detective
{
    public class GroupData
    {
        public string Name { get; set; }

        public int ElementCount { get; set; }

        public string GroupType { get; set; }

        

        public GroupData(GroupType groupType) 
        {
            Name = groupType.Name;
            ElementCount = GetElementsInGroupType(groupType);
            GroupType = groupType.FamilyName != null ? groupType.FamilyName : "No Group Type";

        }

        private int GetElementsInGroupType(GroupType groupType)
        {

            var groupInstances = new FilteredElementCollector(BackGroundLayer.CurrentDoc)
                .OfClass(typeof(Group))
                .WhereElementIsNotElementType()
                .Cast<Group>()
                .Where(g => g.GroupType.Id == groupType.Id)
                .ToList();

            if (groupInstances.Count() == 0)
            {
                return 0;
            }

            var elementCount = groupInstances.First().GetMemberIds().Count;
            return elementCount;
        }
    }
}
