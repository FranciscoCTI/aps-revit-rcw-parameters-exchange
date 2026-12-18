using Autodesk.Revit.DB;
using GHD_RevitTemplateAutomation.RevitShared.Helpers;
using GHD_RevitTemplateAutomation.RevitShared.Interfaces;
using GHD_RevitTemplateAutomation.RevitShared.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using static GHD_RevitTemplateAutomation.Helpers.Enums;

namespace GHD_RevitTemplateAutomation.Models
{
    public class DimensionsSettingDefiner : BaseSettingsDefiner
    {
        public List<ElementType> TickMarks = new List<ElementType>();

        public DimensionsSettingDefiner()
        {
            Reader = new DimensionsExcelReader(BackGroundLayer.ContentFolder);
            Reader.GetExcelInformation(4);
            SettingType = RevitSetting.Dimensions;
            TickMarks = BackGroundLayer.ValidTickMarks;
        }

        public override void SetStuff(string v)
        {
            try
            {
                ICreator dc = new DimensionCreator(Reader.GetRowDataList(), TickMarks);
                dc.Create();
            }
            catch (Exception)
            {
                BackGroundLayer.Logger.Error("There was a problem running the dimension creator");
            }
        }

        public override void RemoveUnused()
        {
            var validDims = Reader.GetRowDataList().Cast<DimensionRowData>().ToList();

            var allNonCompliantDimensions = new FilteredElementCollector(BackGroundLayer.CurrentDoc)
                .OfClass(typeof(DimensionType))
                .Cast<DimensionType>()
                .Where(x => !validDims.Any(z => z.GetName().Trim() == x.Name.Trim() && z.DimensionType == RevitGeometryHelpers.GetDimensionTypeGHD(x.StyleType)))
                .ToList();

            var allCompliantDimensions = new FilteredElementCollector(BackGroundLayer.CurrentDoc)
                .OfClass(typeof(DimensionType))
                .Cast<DimensionType>()
                .Where(x => validDims.Any(z => z.GetName().Trim() == x.Name.Trim() && z.DimensionType == RevitGeometryHelpers.GetDimensionTypeGHD(x.StyleType)))
                .ToList();

            var grouped = allNonCompliantDimensions.GroupBy(x => x.StyleType).ToList();

            foreach (var group in grouped)
            {
                if (group.Key == DimensionStyleType.AlignmentStationLabel)
                {
                    continue;
                }

                DimensionType dim = group.OrderBy(x => x.Id.Value).FirstOrDefault();

                List<DimensionType> toRemove = new List<DimensionType>();

                toRemove = group.ToList();

                if (!allCompliantDimensions.Any(x => x.StyleType == dim.StyleType))
                {
                    toRemove.RemoveAt(0);
                }

                foreach (var item in toRemove)
                {
                    try
                    {
                        if (item.Name != item.FamilyName)
                        {
                            RemapAllCurrentInstancesOfThisDim(item, allCompliantDimensions);

                            using (Transaction t = new Transaction(BackGroundLayer.CurrentDoc, "Removing dimension types"))
                            {
                                t.Start();

                                string name = item.Name;
                                BackGroundLayer.CurrentDoc.Delete(item.Id);

                                BackGroundLayer.Logger.Info($"Unused dimension type {name} removed");

                                t.Commit();
                            }
                        }
                    }
                    catch (Exception)
                    {
                        //Cannot be removed
                        BackGroundLayer.Logger.Error($"Dimension type {item.Name} could not be removed");
                    }
                }
            }
        }

        private void RemapAllCurrentInstancesOfThisDim(DimensionType targetType, List<DimensionType> allCompliantDimensions)
        {
            Document doc = BackGroundLayer.CurrentDoc;
            if (doc == null) throw new System.ArgumentNullException(nameof(doc));
            if (targetType == null) throw new System.ArgumentNullException(nameof(targetType));

            var typeId = targetType.Id;

            var dims = new FilteredElementCollector(doc)
                .OfClass(typeof(Dimension))
                .Cast<Dimension>()
                .Where(d => d.GetTypeId() == typeId)
                .ToList();

            var newDef = allCompliantDimensions.First(x => x.FamilyName == targetType.FamilyName).Id;

            using (Transaction t = new Transaction(doc, "Remapping dim"))
            {
                t.Start();

                foreach (var dim in dims)
                {
                    dim.ChangeTypeId(newDef);
                }

                t.Commit();
            }
        }

        internal List<DimensionRowData> GetCurrentDimensionTypesAsRD()
        {
            List<DimensionType> allDimensionTypes = RevitGeometryHelpers. GetAllDimensionTypes();

            List<DimensionRowData> result = new List<DimensionRowData>();
            foreach (DimensionType dmt in allDimensionTypes)
            {
                result.Add(new DimensionRowData(dmt));
            }

            return result;
        }
    }
}