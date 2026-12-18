using Autodesk.Revit.DB;
using GHD_RevitTemplateAutomation.RevitShared.Helpers;
using GHD_RevitTemplateAutomation.RevitShared.Interfaces;
using System;
using System.Collections.Generic;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Runtime.ExceptionServices;
using static GHD_RevitTemplateAutomation.Helpers.Enums;

namespace GHD_RevitTemplateAutomation.RevitShared.Models
{
    public class BrowserOrganizationSettingsDefiner : BaseSettingsDefiner
    {
        public List<ElementType> ValidTickMarks = new List<ElementType>(); 

        public BrowserOrganizationSettingsDefiner()
        {
            Reader = new BroswerOrganizationExcelReader(BackGroundLayer.ContentFolder);
            Reader.GetExcelInformation(17);
            SettingType = RevitSetting.BrowserOrganization;
        }

        public override void SetStuff(string v)
        {
            ICreator ac = new ArrowHeadCreator(Reader.GetRowDataList());
            ac.Create();
            ArrowHeadCreator acre = ac as ArrowHeadCreator;
            ValidTickMarks = acre.ValidTickMarks;
        }

        public override void RemoveUnused()
        {
            var allArrowHeads = RevitGeometryHelpers.GetAllArrowHeads();

            var grouped =
                allArrowHeads
                    .GroupBy(x =>x.get_Parameter(BuiltInParameter.ARROW_TYPE)?
                    .AsInteger())
                    .ToList();

            foreach (var group in grouped)
            {
                if (group.Key == 3)
                {
                    continue;
                }

                var groupElements = group.ToList().Where(et =>
                    et.Name != et.FamilyName
                    && !et.Name.Contains(Constants.PROJECT_PREFIX)
                    && !Constants.ARROWS_CANNOT_BE_REMOVED.Contains(et.Name));

                var orderedElements = groupElements.OrderBy(x => x.Id.Value).ToList();

                int index = 0;

                foreach (var et in orderedElements)
                {
                    if (index == 0)
                    {
                        index++;
                        continue;
                    }

                    using (Transaction t = new Transaction(BackGroundLayer.CurrentDoc, "Removing non compliant arrowheads"))
                    {
                        t.Start();

                        try
                        {
                            BackGroundLayer.CurrentDoc.Delete(et.Id);
                        }
                        catch (Exception)
                        {
                            //Cannot be removed, since it´s the las one of its kind
                            index++;
                        }
                        t.Commit();
                    }
                }

                index++;

            }
        }
    }
}