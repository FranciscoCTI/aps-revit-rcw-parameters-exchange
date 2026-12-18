using Autodesk.Revit.DB;
using GHD_RevitTemplateAutomation.Models;
using GHD_RevitTemplateAutomation.RevitShared.Helpers;
using GHD_RevitTemplateAutomation.RevitShared.Interfaces;
using GHD_RevitTemplateAutomation.RevitShared.Models.Detective;
using System;
using System.Collections.Generic;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Runtime.ExceptionServices;
using System.Windows.Controls;
using System.Windows.Media.Animation;
using static GHD_RevitTemplateAutomation.Helpers.Enums;

namespace GHD_RevitTemplateAutomation.RevitShared.Models
{
    public class LevelsSettingsDefiner : BaseSettingsDefiner
    {
        public IExcelReader LevelInstancesReader;

        public LevelsSettingsDefiner()
        {
            Reader = new LevelsExcelReader(BackGroundLayer.ContentFolder);
            Reader.GetExcelInformation(12);
            LevelInstancesReader = new LevelInstancesExcelReader(BackGroundLayer.ContentFolder);
            LevelInstancesReader.GetExcelInformation(0);
            SettingType = RevitSetting.Levels;
        }

        public override void SetStuff(string v)
        {
            ElementId mainType = null;

            List<ElementId> allValidTypes = new List<ElementId>();

            foreach (var item in Reader.GetRowDataList())
            {
               LevelRowData lrd = item as LevelRowData;

                var createdType = CreateLevelType(lrd);

                if (createdType != null && mainType == null)
                {
                    mainType = createdType;
                }

                allValidTypes.Add(createdType);

                BackGroundLayer.Logger.Info($"Level type '{lrd.GetName()}' created/updated");
            }

            TranferInstancesToCorrectLevelType(mainType);
            RemoveUnusedTypes(allValidTypes);
            
            BackGroundLayer.Logger.Info("Levels definition completed");
        }

        private ElementId CreateLevelType(LevelRowData lrd)
        {
            LevelType baseType = GetBaseLevelType();
            ElementType newType = null;

            if (baseType != null)
            {
                using (Transaction t = new Transaction(BackGroundLayer.CurrentDoc, "Creating new level type"))
                {
                    t.Start();

                    if (LevelExists(lrd.GetName(), out ElementType gridExistingType))
                    {
                        newType = gridExistingType;
                    }
                    else
                    {
                        try
                        {
                            newType = baseType.Duplicate(lrd.GetName());
                        }
                        catch (Exception e) { }
                    }

                    SetLevelParameters(newType, lrd);

                    t.Commit();

                }
            }

            return newType?.Id;
        }

        private bool LevelExists(string v, out ElementType levelExistingType)
        {
            LevelType existing =
            new FilteredElementCollector(BackGroundLayer.CurrentDoc)
            .OfClass(typeof(LevelType))
            .Cast<LevelType>()
            .FirstOrDefault(x => x.Name == v);

            levelExistingType = existing;

            return existing != null;
        }

        private void SetLevelParameters(ElementType newType, LevelRowData lrd)
        {
            //ElevationBase
            try
            {
                Parameter param = newType.get_Parameter(BuiltInParameter.LEVEL_RELATIVE_BASE_TYPE);
                bool elevationBase = StringHelpers.GetCompressedName(lrd.ElevationBase) == "SURVEYPOINT" ? true : false;
                if (param != null && !param.IsReadOnly)
                {
                    param.Set(elevationBase ? 1 : 0);
                }
            }
            catch
            { }

            //Lineweight
            try
            {
                Parameter param = newType.get_Parameter(BuiltInParameter.LINE_PEN);
                param.Set(lrd.LineWeight);
            }
            catch
            { }

            //Color
            try
            {
                var color = RevitGeometryHelpers.GetLineColorFromSystemColor(lrd.Color);
                newType.get_Parameter(BuiltInParameter.LINE_COLOR).Set(color);
            }
            catch (Exception) { }

            //DATUM_BUBBLE_END_1 int
            try
            {
                Parameter param = newType.get_Parameter(BuiltInParameter.DATUM_BUBBLE_END_1);
                param.Set(lrd.End1Def==true? 1: 0);
            }
            catch
            { }

            //DATUM_BUBBLE_END_2  int
            try
            {
                Parameter param = newType.get_Parameter(BuiltInParameter.DATUM_BUBBLE_END_2);
                param.Set(lrd.End2Def == true ? 1 : 0);
            }
            catch
            { }

            //End segment pattern
            ElementId patternId = lrd.LinePattern != null ? lrd.LinePattern.Id : LinePatternElement.GetSolidPatternId();

            if (patternId != null)
            {
                newType.get_Parameter(BuiltInParameter.LINE_PATTERN).Set(patternId);
            }

            //Symbol
            ElementId symbolId = GetSymbolId(lrd.Symbol);
            if (symbolId != null)
            {
                newType.get_Parameter(BuiltInParameter.LEVEL_HEAD_TAG).Set(symbolId);
            }
        }

        private ElementId GetSymbolId(string symbol)
        {
            var allInfo = symbol.Split(':');

            var family = allInfo[0].Trim();
            var type = allInfo.Length > 1 ? allInfo[1].Trim() : "";

            var allLevelHeads = GetAllLevelHeads();

            var headType = allLevelHeads.FirstOrDefault(x => StringHelpers.GetCompressedName(x.Family.Name) == StringHelpers.GetCompressedName(family)
            && StringHelpers.GetCompressedName(x.Name) == StringHelpers.GetCompressedName(type));

            if (headType != null)
            {
                return headType.Id; 
            }
            else
            {
                return allLevelHeads.FirstOrDefault()?.Id;
            }
        }

        private List<FamilySymbol> GetAllLevelHeads()
        {
            var collector = new FilteredElementCollector(BackGroundLayer.CurrentDoc)
            .OfCategory(BuiltInCategory.OST_LevelHeads)
            .OfClass(typeof(FamilySymbol))
            .Cast<FamilySymbol>()
            .ToList();

            return collector;
        }

        private LevelType GetBaseLevelType()
        {
            var allLevelTypes = GetAllLevelTypes();
            return allLevelTypes.FirstOrDefault();
        }

        private List<LevelType> GetAllLevelTypes()
        {
            var allTypes =
             new FilteredElementCollector(BackGroundLayer.CurrentDoc)
             .OfClass(typeof(LevelType))
             .Cast<LevelType>().ToList();

            return allTypes;
        }

        private void TranferInstancesToCorrectLevelType(ElementId mainType)
        {
            var allTheLevels = new FilteredElementCollector(BackGroundLayer.CurrentDoc)
                .OfClass(typeof(Level)).Cast<Level>();

            using (Transaction t = new Transaction(BackGroundLayer.CurrentDoc, "Changing level types"))
            {
                t.Start();
                foreach (var lev in allTheLevels)
                {
                    lev.ChangeTypeId(mainType);
                }
                t.Commit();

                BackGroundLayer.Logger.Info($"{allTheLevels.Count()} level instances changed to a compliant level type");
            }
        }

        private void RemoveUnusedTypes(List<ElementId> allValidTypes)
        {
            var allTypes = GetAllLevelTypes();

            using (Transaction t = new Transaction(BackGroundLayer.CurrentDoc, "Removing unused level types"))
            {
                t.Start();

                foreach (var type in allTypes)
                {
                    if (type != null && !allValidTypes.Contains(type.Id))
                    {
                        string removed = type.Name;
                        BackGroundLayer.CurrentDoc.Delete(type.Id);

                        BackGroundLayer.Logger.Info($"Level type '{removed}' as it is not compliant with the standard");
                    }
                }
                t.Commit();
            }
        }
    }
}