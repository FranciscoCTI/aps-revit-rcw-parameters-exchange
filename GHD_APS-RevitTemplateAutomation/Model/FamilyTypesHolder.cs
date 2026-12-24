using Autodesk.Revit.DB;
using GHD_RevitTemplateAutomation.RevitShared.Helpers;
using System.Collections.Generic;
using System.Linq;

namespace GHD_RevitTemplateAutomation.RevitShared.Models
{
    public class FamilyTypesHolder
    {
        public List<ViewFamilyType> AllFloorPlanViewTypes = null;
        public List<ViewFamilyType> AllCeilingPlanViewTypes = null;
        public List<ViewFamilyType> All3DViewtypes = null;
        public List<ViewFamilyType> AllSectionViewTypes = null;
        public List<ViewFamilyType> AllElevationViewTypes = null;

        public List<View> AllFloorPlanTemplates = null;
        public List<View> AllCeilingPlanTemplates = null;
        public List<View3D> All3DViewTemplates = null;
        public List<ViewSection> AllSectionViewTemplates = null;
        public List<ViewSection> AllElevationViewTemplates = null;

        public Level Level = null;
        public ViewFamilyType FloorPlanFamilyType = null;
        public ViewFamilyType CeilingPlanFamilyType = null;
        public ViewFamilyType ElevationFamilyType = null;
        public ViewFamilyType SectionFamilyType = null;
        public ViewFamilyType View3DFamilyType = null;

        public FamilyTypesHolder()
        {
            GetAllFamilyTypes();
            GetAllFamilyTemplates();
            GetLevel();
        }

        private void GetLevel()
        {
            Level = new FilteredElementCollector(BackGroundLayer.CurrentDoc)
                                 .OfClass(typeof(Level))
                                 .Cast<Level>()
                                 .ToList().FirstOrDefault();
        }

        public List<View> GetAllTemplates()
        { 
            List<View> templates = new List<View>();
            templates.AddRange(AllFloorPlanTemplates);
            templates.AddRange(AllCeilingPlanTemplates);
            templates.AddRange (All3DViewTemplates);
            templates.AddRange(AllElevationViewTemplates);
            templates.AddRange(AllSectionViewTemplates);

            return templates;
        }

        public void GetAllFamilyTypes()
        {
            AllFloorPlanViewTypes = new FilteredElementCollector(BackGroundLayer.CurrentDoc)
                .OfClass(typeof(ViewFamilyType)).Where(vft => (vft as ViewFamilyType).ViewFamily == ViewFamily.FloorPlan).Cast<ViewFamilyType>().ToList();
            FloorPlanFamilyType = AllFloorPlanViewTypes.First();

            AllCeilingPlanViewTypes = new FilteredElementCollector(BackGroundLayer.CurrentDoc)
                .OfClass(typeof(ViewFamilyType)).Where(vft => (vft as ViewFamilyType).ViewFamily == ViewFamily.CeilingPlan).Cast<ViewFamilyType>().ToList();
            CeilingPlanFamilyType = AllCeilingPlanViewTypes.First();

            All3DViewtypes = new FilteredElementCollector(BackGroundLayer.CurrentDoc).OfClass(typeof(ViewFamilyType))
               .Cast<ViewFamilyType>()
               .Where(vft => vft.ViewFamily == ViewFamily.ThreeDimensional).ToList();
            View3DFamilyType = All3DViewtypes.First();

            AllSectionViewTypes = new FilteredElementCollector(BackGroundLayer.CurrentDoc).OfClass(typeof(ViewFamilyType))
                .Where(vft => (vft as ViewFamilyType).ViewFamily == ViewFamily.Section).Cast<ViewFamilyType>().ToList();
            SectionFamilyType = AllSectionViewTypes.First();

            AllElevationViewTypes = new FilteredElementCollector(BackGroundLayer.CurrentDoc).OfClass(typeof(ViewFamilyType))
                .Where(vft => (vft as ViewFamilyType).ViewFamily == ViewFamily.Elevation)
                .Cast<ViewFamilyType>()
                .ToList();
            ElevationFamilyType = AllElevationViewTypes.First();

        }

        public void GetAllFamilyTemplates()
        {
            AllFloorPlanTemplates = new FilteredElementCollector(BackGroundLayer.CurrentDoc)
                .OfClass(typeof(View)).Cast<View>().Where(x => x.IsTemplate && x.ViewType == ViewType.FloorPlan).Cast<View>().ToList();

            AllCeilingPlanTemplates = new FilteredElementCollector(BackGroundLayer.CurrentDoc)
                .OfClass(typeof(View)).Cast<View>().Where(x => x.IsTemplate && x.ViewType == ViewType.CeilingPlan).Cast<View>().ToList();

            All3DViewTemplates = new FilteredElementCollector(BackGroundLayer.CurrentDoc)
                .OfClass(typeof(View3D)).Cast<View3D>().Where(x => x.IsTemplate && x.ViewType == ViewType.ThreeD).Cast<View3D>().ToList();

            AllSectionViewTemplates = new FilteredElementCollector(BackGroundLayer.CurrentDoc)
                .OfClass(typeof(ViewSection)).Cast<ViewSection>().Where(x => x.IsTemplate && (x.ViewType == ViewType.Section || x.ViewType == ViewType.Elevation)).Cast<ViewSection>().ToList();

            AllElevationViewTemplates = new FilteredElementCollector(BackGroundLayer.CurrentDoc)
                .OfClass(typeof(ViewSection)).Cast<ViewSection>().Where(x => x.IsTemplate && (x.ViewType == ViewType.Section || x.ViewType == ViewType.Elevation)).Cast<ViewSection>().ToList();
        }

        internal ElementId GetTemplateId(string viewName, ViewType viewType, string templateName)
        {
            List<View> selectedList;

            switch (viewType)
            {
                case ViewType.FloorPlan:
                    selectedList = AllFloorPlanTemplates;
                    break;
                case ViewType.CeilingPlan:
                    selectedList = AllCeilingPlanTemplates;
                    break;
                case ViewType.ThreeD:
                    selectedList = All3DViewTemplates.Cast<View>().ToList();
                    break;
                case ViewType.Section:
                    selectedList = AllSectionViewTemplates.Cast<View>().ToList();
                    break;
                case ViewType.Elevation:
                    selectedList = AllElevationViewTemplates.Cast<View>().ToList();
                    break;
                default:
                    selectedList = AllFloorPlanTemplates;
                    break;
            }

            List<View> options = selectedList.Where(x => StringHelpers.GetCompressedName(x.Name)==StringHelpers.GetCompressedName(templateName)).ToList();

            ElementId templateId = null;

            if (options.Count > 0)
            {
                templateId = options.First().Id;
            }else
            {
                templateId = selectedList.First().Id;
            }

            return templateId;
        }

        internal void AddViewType(ViewFamilyType vft, ViewType vt)
        {
            switch (vt)
            {
                case ViewType.FloorPlan:
                    AllFloorPlanViewTypes.Add(vft as ViewFamilyType);
                    break;
                case ViewType.CeilingPlan:
                    AllCeilingPlanViewTypes.Add(vft as ViewFamilyType);
                    break;
                case ViewType.Elevation:
                    AllElevationViewTypes.Add(vft as ViewFamilyType);
                    break;
                case ViewType.Section:
                    AllSectionViewTypes.Add(vft as ViewFamilyType);
                    break;
                case ViewType.ThreeD:
                    All3DViewtypes.Add(vft as ViewFamilyType);
                    break;
                default:
                    break;
            }
        }

        internal ViewFamilyType GetCorrectFamilyType(ViewType vt)
        {
            switch (vt)
            {
                case ViewType.FloorPlan:
                    return FloorPlanFamilyType;
                   
                case ViewType.CeilingPlan:
                    return CeilingPlanFamilyType;
                    
                case ViewType.Elevation:
                    return ElevationFamilyType;
                case ViewType.Section:
                    return SectionFamilyType;
                case ViewType.ThreeD:
                    return View3DFamilyType;    
                default:
                    return null;
            }
        }

        internal List<ViewFamilyType> GetCorrectFamilyTypeList(ViewType vt)
        {
            switch (vt)
            {
                case ViewType.FloorPlan:
                    return AllFloorPlanViewTypes;

                case ViewType.CeilingPlan:
                    return AllCeilingPlanViewTypes;

                case ViewType.Elevation:
                    return AllElevationViewTypes;
                    
                case ViewType.Section:
                    return AllSectionViewTypes;
                    
                case ViewType.ThreeD:
                    return All3DViewtypes;
                    
                default:
                    return null;
            }
        }

        internal ElementId GetTemplateByViewType(View item)
        {
            switch (item.ViewType)
            {
         
                case ViewType.FloorPlan:
                    return AllFloorPlanTemplates.First().Id;
                case ViewType.CeilingPlan:
                    return AllCeilingPlanTemplates.First().Id;
                case ViewType.Elevation:
                    return AllElevationViewTemplates.First().Id;
                case ViewType.Section:
                    return AllSectionViewTemplates.First().Id;
                case ViewType.ThreeD:
                    return All3DViewTemplates.First().Id;
                default:
                    return AllFloorPlanTemplates.First().Id;
            }
        }
    }
}
