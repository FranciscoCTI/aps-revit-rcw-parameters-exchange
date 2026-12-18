using Autodesk.Revit.DB;
using GHD_RevitTemplateAutomation.Models;
using GHD_RevitTemplateAutomation.RevitShared.Helpers;
using GHD_RevitTemplateAutomation.RevitShared.Interfaces;
using System;
using System.Collections.Generic;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Runtime.ExceptionServices;
using System.Windows.Media.Animation;
using static GHD_RevitTemplateAutomation.Helpers.Enums;

namespace GHD_RevitTemplateAutomation.RevitShared.Models
{
    public class GridsSettingsDefiner : BaseSettingsDefiner
    {

        public IExcelReader GridInstancesReader;
        public GridsSettingsDefiner()
        {
            Reader = new GridsExcelReader(BackGroundLayer.ContentFolder);
            GridInstancesReader = new GridInstancesExcelReader(BackGroundLayer.ContentFolder);
            Reader.GetExcelInformation(11);
            GridInstancesReader.GetExcelInformation(1);
            SettingType = RevitSetting.Grids;
        }

        public override void SetStuff(string v)
        {
            BackGroundLayer.Logger.Info("Starting grids definition");

            ElementId mainType = null;

            List<ElementId> allValidTypes = new List<ElementId>();

            foreach (var item in Reader.GetRowDataList())
            {
                GridRowData grd = item as GridRowData;

                var createdType = CreateGridType(grd);

                if (createdType != null && mainType == null)
                {
                    mainType = createdType;
                }

                allValidTypes.Add(createdType);

                BackGroundLayer.Logger.Info($"Grid type {grd.GetName()} created or updated");
            }

            TranferInstancesToCorrectGridType(mainType);
            RemoveUnusedTypes(allValidTypes);

            BackGroundLayer.Logger.Info("Grids definition completed");
        }

        private void RemoveUnusedTypes(List<ElementId> allValidTypes)
        {
            var allTypes = GetAllGridTypes();

            using (Transaction t = new Transaction(BackGroundLayer.CurrentDoc, "Removing unused grids"))
            {
                t.Start();

                foreach (var type in allTypes)
                {
                    if (type != null && !allValidTypes.Contains(type.Id))
                    {
                        string removed = type.Name;
                        BackGroundLayer.CurrentDoc.Delete(type.Id);

                        BackGroundLayer.Logger.Info($"Grid type {removed} removed as it is non compliant with the standard");
                    }
                }
                t.Commit();
            }
        }

        private ElementId CreateGridType(GridRowData grd)
        {
            GridType baseType = GetBaseGridType();
            ElementType newType = null;


            if (baseType != null) {

                using (Transaction t = new Transaction(BackGroundLayer.CurrentDoc, "Creating new grid"))
                {
                    t.Start();

                    if (GridExists(grd.GetName(), out ElementType gridExistingType))
                    {
                        newType = gridExistingType;
                    }
                    else
                    {
                        try
                        {
                            newType = baseType.Duplicate(grd.GetName());
                        }
                        catch (Exception e){}
                        
                    }

                    SetGridParameters(newType, grd);
              
                    t.Commit();

                }
            }

            return newType?.Id;
        }

        private void TranferInstancesToCorrectGridType(ElementId mainType)
        {
            var allTheGrids = new FilteredElementCollector(BackGroundLayer.CurrentDoc)
                .OfClass(typeof(Grid)).Cast<Grid>();

            using (Transaction t = new Transaction(BackGroundLayer.CurrentDoc, "Changing grids types"))
            {
                t.Start();
                foreach (var grid in allTheGrids)
                {
                    grid.ChangeTypeId(mainType);
                }
                t.Commit();

                BackGroundLayer.Logger.Info($"{allTheGrids.Count()} grid instances changed to the main grid type");
            }
        }

        private bool GridExists(string v, out ElementType gridExistingType)
        {
            GridType existing =
            new FilteredElementCollector(BackGroundLayer.CurrentDoc)
            .OfClass(typeof(GridType))
            .Cast<GridType>()
            .FirstOrDefault(x => x.Name == v);

            gridExistingType = existing;

            return existing != null;
        }

        private void SetGridParameters(ElementType newType, GridRowData grd)
        {
            //Symbol
            ElementId symbolId = GetSymbolId(grd.Symbol);
            if (symbolId != null)
            {
                newType.get_Parameter(BuiltInParameter.GRID_HEAD_TAG).Set(symbolId);
            }
            
            //Center segment
            /*
            ElementId centerPatternId = grd.CenterSegment != null ? grd.CenterSegment.Id : LinePatternElement.GetSolidPatternId();

            if (centerPatternId != null)
            {
                newType.get_Parameter(BuiltInParameter.GRID_CENTER_SEGMENT_STYLE).Set(centerPatternId);
            }
            */

            //End segment weight
            try
            {
                newType.get_Parameter(BuiltInParameter.GRID_END_SEGMENT_WEIGHT).Set(grd.EndSegmentWeight);
            }
            catch (Exception){}

            //End segment color
            try
            {
                var color = RevitGeometryHelpers.GetLineColorFromSystemColor(grd.EndSegmentColor);
                newType.get_Parameter(BuiltInParameter.GRID_END_SEGMENT_COLOR).Set(color);
            }
            catch (Exception) { }

            //End segment pattern
            ElementId endPatternId = grd.EndSegmentPattern != null ? grd.EndSegmentPattern.Id : LinePatternElement.GetSolidPatternId();

            if (endPatternId != null)
            {
                newType.get_Parameter(BuiltInParameter.GRID_END_SEGMENT_PATTERN).Set(endPatternId);
            }

        }

        private ElementId GetSymbolId(string symbol)
        {
            var allInfo = symbol.Split(':');

            var family = allInfo[0].Trim();
            var type = allInfo.Length > 1 ? allInfo[1].Trim() : "";

            var allGridHeads = RevitGeometryHelpers.GetAllGridHeads();

            var headType = allGridHeads.FirstOrDefault(x => StringHelpers.GetCompressedName(x.Family.Name) == StringHelpers.GetCompressedName(family) 
            && StringHelpers.GetCompressedName(x.Name) == StringHelpers.GetCompressedName(type));

            if (headType != null)
            { return headType.Id; }
            else
            {
                return allGridHeads.FirstOrDefault()?.Id;
            }
        }

        private GridType GetBaseGridType()
        {
            var allGridTypes = GetAllGridTypes();
            return allGridTypes.FirstOrDefault();
        }

        private List<GridType> GetAllGridTypes()
        {
            var allTypes =
             new FilteredElementCollector(BackGroundLayer.CurrentDoc)
             .OfClass(typeof(GridType))
             .Cast<GridType>().ToList();

             return allTypes;
        }
    }
}