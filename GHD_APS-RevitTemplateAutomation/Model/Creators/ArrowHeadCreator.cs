using Autodesk.Revit.DB;
using GHD_RevitTemplateAutomation.RevitShared.Helpers;
using GHD_RevitTemplateAutomation.RevitShared.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;


namespace GHD_RevitTemplateAutomation.RevitShared.Models
{
    public class ArrowHeadCreator : ICreator
    {
        private List<IRowData> rowData;

        public ArrowHeadCreator(List<IRowData> rowDatas)
        {
            this.rowData = rowDatas;
        }

        private List<ElementType> ThickMarks = new List<ElementType>();

        private ElementType DefaultTickmark;

        public List<ElementType> ValidTickMarks = new List<ElementType>();

        public void Create()
        {
            BackGroundLayer.Logger.Info("Creating arrowheads...");

            ThickMarks = RevitGeometryHelpers.GetAllArrowHeads();
            DefaultTickmark= ThickMarks.FirstOrDefault();

            //Remove all unused arrowhead types
            var dimensionTypes = GetAllDimensionTypes();

            using (Transaction t = new Transaction(BackGroundLayer.CurrentDoc, "Set tickmarks to default"))
            {
                t.Start();

                foreach (DimensionType dimensionType in dimensionTypes)
                {
                    SetTickToDefault(dimensionType);
                }

                t.Commit();
            }

            foreach (ArrowHeadRowData rd in rowData)
            {
                 CreateOrModifyArrowHeadType(rd, ThickMarks); 
            }

            DefaultTickmark = ValidTickMarks.FirstOrDefault();

            using (Transaction t2 = new Transaction(BackGroundLayer.CurrentDoc, "Remove unused arrowheads"))
            {
                ThickMarks = RevitGeometryHelpers.GetAllArrowHeads();

                var grouped = ThickMarks.GroupBy(x => x.get_Parameter(BuiltInParameter.ARROW_TYPE).AsInteger());

                foreach (var group in grouped)
                {
                    var validList = group.ToList()
                        .Where(x => x.IsValidObject).ToList();

                    List <ElementType> toRemove = validList
                        .Where(x => !ValidTickMarks.Any(y => y.Id == x.Id)).Distinct().ToList();

                    foreach (var item in toRemove)
                    {

                        if (!item.IsValidObject)
                        {
                            continue;
                        }

                        if (item != null && 
                            item.Name!=null && 
                            item.Name== "Arrow Open 90 Degree 1.25mm")
                        {
                            continue;
                        }

                        /*
                        int index = toRemove.IndexOf(item);
                        if (index == group.Count() -1)
                            continue;
                        */

                        if (item != null && 
                            DefaultTickmark.Name != item.Name &&
                            item.Name != item.FamilyName)
                        {
                            t2.Start();
                            try 
                            {
                                BackGroundLayer.Logger.Info($"Arrowhead {item.Name} removed");
                                BackGroundLayer.CurrentDoc.Delete(item.Id);
                                t2.Commit();

                            }
                            catch (Exception)
                            {
                                t2.RollBack(); 
                            }
                        }
                    }
                }
            }

            //Swap unremovable one
            ThickMarks = RevitGeometryHelpers.GetAllArrowHeads();

            var unremovable = ThickMarks
                .Where(x => !ValidTickMarks.Any(y=>y.Id == x.Id) &&
                x.Name != x.FamilyName)
                .ToList();

            foreach (var item in unremovable)
            {
                Parameter type = item.get_Parameter(BuiltInParameter.ARROW_TYPE);
                int value = type.AsInteger();

                var swapBy = ValidTickMarks.Where(x=>x.get_Parameter(BuiltInParameter.ARROW_TYPE).AsInteger() == value).First();

                using (Transaction t = new Transaction(BackGroundLayer.CurrentDoc, "Swap arrowheads"))
                {
                    t.Start();

                    string newName = swapBy.Name;
                    swapBy.Name = "ToRemove_" + swapBy.Name;
                    ValidTickMarks.Remove(swapBy);
                    
                    ArrowHeadRowData rd = rowData
                        .Where(x => x.GetName() == newName)
                        .FirstOrDefault() as ArrowHeadRowData;

                    SwapValues(item, rd);

                    BackGroundLayer.CurrentDoc.Delete(swapBy.Id);

                    ValidTickMarks.Add(item);

                    t.Commit();                
                }
            }
        }

        private void SwapValues(ElementType typeToEdit, ArrowHeadRowData rd)
        {
            int arrowHeadType = RevitGeometryHelpers.StringToArrowHeadType(rd.ArrowStyle);

            typeToEdit.get_Parameter(BuiltInParameter.ARROW_TYPE).Set(arrowHeadType);

            try
            {
                typeToEdit.get_Parameter(BuiltInParameter.LEADER_ARROW_WIDTH).Set(rd.ArrowClose ? 1 : 0);
            }
            catch (Exception) { }
            try
            {
                typeToEdit.get_Parameter(BuiltInParameter.ARROW_FILLED).Set(rd.FillTick ? 1 : 0);
            }
            catch (Exception) { }

            try
            {
                typeToEdit.get_Parameter(BuiltInParameter.ARROW_CLOSED).Set(rd.ArrowClose ? 1 : 0);
            }
            catch (Exception) { }

            typeToEdit.get_Parameter(BuiltInParameter.ARROW_SIZE).Set(UnitUtils.ConvertToInternalUnits(rd.TickSize, UnitTypeId.Millimeters));

            typeToEdit.Name = rd.GetName();
        }

        private void SetTickToDefault(DimensionType dimensionType)
        {
            try
            {
                //Leader tickmark
                dimensionType.get_Parameter(BuiltInParameter.DIM_STYLE_LEADER_TICK_MARK).Set(DefaultTickmark.Id);
                
            }
            catch (Exception){ }

            try
            {
               //Tickmark
                dimensionType.get_Parameter(BuiltInParameter.DIM_LEADER_ARROWHEAD).Set(DefaultTickmark.Id);
               
                
            }
            catch (Exception) {}

            try
            {
                //Wittness line tickmark
                dimensionType.get_Parameter(BuiltInParameter.WITNS_LINE_TICK_MARK).Set(DefaultTickmark.Id);
                
            }
            catch (Exception) {  }

            try
            {
                //Centerline tickmark
                dimensionType.get_Parameter(BuiltInParameter.DIM_STYLE_CENTERLINE_TICK_MARK).Set(DefaultTickmark.Id);
                
            }
            catch (Exception) { }

            try
            {
                //Interior tickmark
                dimensionType.get_Parameter(BuiltInParameter.DIM_STYLE_INTERIOR_TICK_MARK).Set(DefaultTickmark.Id);
                
            }
            catch (Exception) { }

            if (dimensionType.StyleType == DimensionStyleType.SpotCoordinate ||
                dimensionType.StyleType == DimensionStyleType.SpotElevation ||
                dimensionType.StyleType == DimensionStyleType.SpotSlope)
            {
                try
                {
                    //Spot elevation leader arrowhead
                    dimensionType.get_Parameter(BuiltInParameter.SPOT_ELEV_LEADER_ARROWHEAD).Set(DefaultTickmark.Id);

                }
                catch (Exception) { }
            }
        }

        private List<DimensionType> GetAllDimensionTypes()
        {
            List<DimensionType> dimTypes =
                new FilteredElementCollector(BackGroundLayer.CurrentDoc)
                .OfClass(typeof(DimensionType))
                .Cast<DimensionType>().ToList();
            return dimTypes;
        }

        private void CreateOrModifyArrowHeadType(ArrowHeadRowData rd, List<ElementType> thickMarks)
        {
            int arrowHeadType = RevitGeometryHelpers.StringToArrowHeadType(rd.ArrowStyle);

            var baseType = thickMarks.Where(x => x.get_Parameter(BuiltInParameter.ARROW_TYPE).AsInteger() == arrowHeadType).FirstOrDefault();

            if (baseType == null)
            {
                //Create a new arrowhead with this tip
                baseType = CreateNewArrowHead(thickMarks.First(x=>x.Name != x.FamilyName), arrowHeadType, rd.GetName());
                thickMarks.Add(baseType);
            }

            if (baseType != null)
            {
                var typeToEdit = thickMarks.Where(x => x.Name == rd.GetName()).FirstOrDefault();

                using (Transaction t = new Transaction(BackGroundLayer.CurrentDoc, "Creating arrowheads"))
                {
                    t.Start();

                    if (typeToEdit == null)
                    {
                        typeToEdit = baseType.Duplicate(rd.GetName());
                    }

                    if (DefaultTickmark == null)
                    {
                        DefaultTickmark = typeToEdit;
                    }

                    typeToEdit.get_Parameter(BuiltInParameter.ARROW_TYPE).Set(arrowHeadType);

                    try
                    {
                        typeToEdit.get_Parameter(BuiltInParameter.LEADER_ARROW_WIDTH).Set(rd.ArrowClose ? 1 : 0);
                    }
                    catch (Exception) { }
                    try
                    {
                        typeToEdit.get_Parameter(BuiltInParameter.ARROW_FILLED).Set(rd.FillTick ? 1 : 0);
                    }
                    catch (Exception) { }

                    try
                    {
                        typeToEdit.get_Parameter(BuiltInParameter.ARROW_CLOSED).Set(rd.ArrowClose ? 1 : 0);
                    }
                    catch (Exception) { }

                    var tickSize = UnitUtils.ConvertToInternalUnits(rd.TickSize, BackGroundLayer.GetCorrectUnitTypeBasedOnFile());
                    typeToEdit.get_Parameter(BuiltInParameter.ARROW_SIZE).Set(tickSize);

                    ValidTickMarks.Add(typeToEdit);

                    t.Commit();

                    BackGroundLayer.Logger.Info($"Arrowhead {rd.GetName()} created or modified");
                }
            }

        }

        private ElementType CreateNewArrowHead(ElementType baseType, int arrowHeadType, string arrowStyle)
        {
            ElementType newType;

            using (Transaction t = new Transaction(BackGroundLayer.CurrentDoc, "Creating arrowhead"))
            {
                t.Start();

                newType = baseType.Duplicate(arrowStyle);

                newType.get_Parameter(BuiltInParameter.ARROW_TYPE)
                .Set(arrowHeadType);

                t.Commit();
            }
            return newType; 
        }
    }
}
