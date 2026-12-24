using Autodesk.Revit.DB;
using GHD_RevitTemplateAutomation.Helpers;
using GHD_RevitTemplateAutomation.RevitShared.Helpers;
using GHD_RevitTemplateAutomation.RevitShared.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;

namespace GHD_RevitTemplateAutomation.RevitShared.Models
{
    public class DimensionCreator : ICreator
    {
        private List<IRowData> rowData;

        private List<ElementType> ThickMarks = new List<ElementType>();

        public DimensionCreator(List<IRowData> rowDatas, List<ElementType> tickMarks)
        {
            this.rowData = rowDatas;
            ThickMarks = tickMarks;
        }

        public void Create()
        {
            foreach (DimensionRowData rd in rowData)
            {
                CreateDimension(rd);
            }
        }

        private void CreateDimension(DimensionRowData rowData)
        {
            DimensionStyleType style = RevitGeometryHelpers.GetDimensionStyleType(rowData);

            DimensionType defaultType = GetDimensionDefaultType(style);

            using (Transaction t = new Transaction(BackGroundLayer.CurrentDoc, "Create " + style  + " Dimension Type"))
            {
                t.Start();

                var allDims = RevitGeometryHelpers.GetAllDimensionTypes();

                string compoundName = rowData.GetName();

                var typeToModify = allDims.FirstOrDefault(x => x.Name == compoundName);
               
                if (typeToModify == null)
                {
                    typeToModify = defaultType.Duplicate(compoundName)
                                            as DimensionType;
                }

                Parameter textSize =
                typeToModify.get_Parameter(BuiltInParameter.TEXT_SIZE);
                textSize.Set(UnitUtils.ConvertToInternalUnits(rowData.FontSize, UnitTypeId.Millimeters));

                typeToModify.get_Parameter(BuiltInParameter.TEXT_FONT).Set(rowData.FontName);

                System.Drawing.Color sysColor = System.Drawing.Color.FromArgb(rowData.Color.Red, rowData.Color.Green, rowData.Color.Blue);
                int intColor = StringHelpers.GetLineColorFromSystemColor(sysColor);
                typeToModify.get_Parameter(BuiltInParameter.LINE_COLOR).Set(intColor);

                try
                {
                typeToModify.get_Parameter(BuiltInParameter.TICK_MARK_PEN).Set(rowData.TickMarkWeight);
                }catch (Exception){}

                try
                {
                    typeToModify.get_Parameter(BuiltInParameter.LINE_PEN).Set(rowData.LineWeight);
                }catch (Exception){ }

            ElementId tickMarkId = GetTickMarkIdByName(BackGroundLayer.CurrentDoc, rowData.TickMarkType);

                if (tickMarkId != null)
                {
                    AssignArrowHeadsToDim(typeToModify, tickMarkId, rowData);
                }

                t.Commit();

                BackGroundLayer.Logger.Info("Dimension Type created: " + typeToModify.Name);
            }
        }


        private void AssignArrowHeadsToDim(DimensionType dimensionType, ElementId tickMarkId, DimensionRowData rd)
        {
            try
            {
                dimensionType.get_Parameter(BuiltInParameter.DIM_STYLE_LEADER_TICK_MARK).Set(tickMarkId);
            }
            catch (Exception) { }

            try
            {
                var res = dimensionType.get_Parameter(BuiltInParameter.WITNS_LINE_TICK_MARK).Set(ElementId.InvalidElementId);
            }
            catch (Exception) { }
            
            try
            {
                dimensionType.get_Parameter(BuiltInParameter.DIM_STYLE_CENTERLINE_TICK_MARK).Set(tickMarkId);
            }
            catch (Exception) {}

            try
            {
                dimensionType.get_Parameter(BuiltInParameter.DIM_STYLE_INTERIOR_TICK_MARK).Set(tickMarkId);
            }
            catch (Exception) { }

            try
            {
                dimensionType.get_Parameter(BuiltInParameter.DIM_LEADER_ARROWHEAD).Set(tickMarkId);
            }
            catch (Exception e) { }

            if (dimensionType.StyleType == DimensionStyleType.SpotElevation)
            {
                if (rd.Symbol != null)
                {
                    dimensionType.get_Parameter(BuiltInParameter.SPOT_ELEV_SYMBOL).Set(rd.Symbol.Id);
                }
                
                dimensionType.get_Parameter(BuiltInParameter.SPOT_ELEV_BASE).Set(rd.ElevationBase);
            }
            if (dimensionType.StyleType == DimensionStyleType.SpotCoordinate)
            {
                dimensionType.get_Parameter(BuiltInParameter.SPOT_COORDINATE_BASE).Set(rd.ElevationBase);
            }
        }

        private DimensionType GetDimensionDefaultType(DimensionStyleType type)
        {
            DimensionType baseLinearType =
            new FilteredElementCollector(BackGroundLayer.CurrentDoc)
            .OfClass(typeof(DimensionType))
            .Cast<DimensionType>()
             .First(dt => dt.StyleType == type && dt.Name != dt.FamilyName);

            return baseLinearType;
        }

        private ElementId GetTickMarkIdByName(Document doc, string name)
        {
            var selected = ThickMarks.Where(x => x.Name.Equals(name, StringComparison.OrdinalIgnoreCase)).ToList();

            if (selected.Any())
            {
                return selected.First().Id;
            }
            return null;
        }

    }
}
