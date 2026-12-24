using Autodesk.Revit.DB;
using GHD_RevitTemplateAutomation.Helpers;
using GHD_RevitTemplateAutomation.Models;
using GHD_RevitTemplateAutomation.RevitShared.Helpers;
using GHD_RevitTemplateAutomation.RevitShared.Interfaces;
using GHD_RevitTemplateAutomation.RevitShared.Models.Detective;
using System;
using System.Collections.Generic;
using System.Linq;
using View = Autodesk.Revit.DB.View;

namespace GHD_RevitTemplateAutomation.RevitShared.Models.SettingDefiners
{
    internal class ViewSettingsDefiner : ISettingDefiner
    {
        public IExcelReader Reader { get; set; }
        public Enums.RevitSetting SettingType { get; set; }

        public List<string> ValidViewTemplates { get; set; }
        private List<string> ValidViewTypes { get; set; }

        public FamilyTypesHolder TypesHolder { get; set; }

        public ViewSettingsDefiner(FamilyTypesHolder fth)
        {
            Reader = new ViewsExcelReader(BackGroundLayer.ContentFolder);
            Reader.GetExcelInformation(9);
            SettingType = Enums.RevitSetting.Views;
            ValidViewTemplates = new List<string>();
            ValidViewTypes = new List<string>();
            TypesHolder = fth;
        }

        public void RemoveUnused()
        {

        }

        public void SetStuff(string v)
        {
            List<ViewTemplateRowData> vtRowDataList = Reader.GetRowDataList().Where(r => r is ViewTemplateRowData).Select(r => r as ViewTemplateRowData).ToList();
            List<ViewTypeRowData> vTypeRowDataList = Reader.GetRowDataList().Where(r => r is ViewTypeRowData).Select(r => r as ViewTypeRowData).ToList();

            //View templates
            foreach (ViewTemplateRowData row in vtRowDataList)
            {
                CreateViewTemplate(row);
            }

            //Views

            ValidViewTypes.Clear();

            foreach (ViewTypeRowData row in vTypeRowDataList)
            {
                CreateViewType(row);
            }

            DesktopUIContext.UIDoc.ActiveView = BackGroundLayer.CurrentView;

            RemoveNonCompliantViewTypes();
            RemoveNonCompliantTemplates();

            BackGroundLayer.Logger.Info("Views definition completed");
        }

        #region Templates Creation
        private void CreateViewTemplate(ViewTemplateRowData row)
        {
            switch (row.ViewType)
            {
                case ViewType.FloorPlan:
                    CreateFloorPlanTemplate(row, ViewType.FloorPlan);
                    break;
                case ViewType.CeilingPlan:
                    CreateFloorPlanTemplate(row, ViewType.CeilingPlan);
                    break;
                case ViewType.Elevation:
                    CreateElevationViewTemplate(row);
                    break;
                case ViewType.Section:
                    CreateSectionViewTemplate(row);
                    break;
                case ViewType.ThreeD:
                    Create3DViewTemplate(row);
                    break;
                default:
                    break;
            }

        }

        private void Create3DViewTemplate(ViewTemplateRowData row)
        {
            if (TypesHolder.Level == null)
            {
                return;
            }

            using (Transaction t = new Transaction(BackGroundLayer.CurrentDoc, "Creating view template"))
            {
                t.Start();

                View view = View3D.CreateIsometric(BackGroundLayer.CurrentDoc, TypesHolder.View3DFamilyType.Id);

                if (view != null)
                {
                    view.DetailLevel = row.DetailLevel;
                    view.DisplayStyle = row.DisplayStyle;

                    if (view.IsViewValidForTemplateCreation())
                    {
                        View newViewTemplate;
                        bool templateExist = false;

                        if (TypesHolder.All3DViewTemplates.Any(x => StringHelpers.GetCompressedName(x.Name) == StringHelpers.GetCompressedName(row.GetName())))
                        {
                            //This viewTemplate already exists 
                            newViewTemplate = TypesHolder.All3DViewTemplates.First(x => StringHelpers.GetCompressedName(x.Name) == StringHelpers.GetCompressedName(row.GetName()));
                            templateExist = true;
                        }
                        else
                        {
                            newViewTemplate = view.CreateViewTemplate();
                        }

                        newViewTemplate.Name = row.GetName();

                        newViewTemplate.Discipline = row.RevitDiscipline;
                        if (templateExist)
                        {
                            TypesHolder.All3DViewTemplates.RemoveAll(x => x.Name == newViewTemplate.Name);
                        }
                        TypesHolder.All3DViewTemplates.Add(newViewTemplate as View3D);
                    }
                    //Here we set the template properties

                    BackGroundLayer.CurrentDoc.Delete(view.Id);

                    ValidViewTemplates.Add(row.GetName());

                    BackGroundLayer.Logger.Info($"3D view template {row.GetName()} created successfully");
                }
                t.Commit();
            }
        }

        private void CreateFloorPlanTemplate(ViewTemplateRowData row, ViewType vt)
        {
            if (TypesHolder.Level == null)
            {
                return;
            }

            List<View> viewSource = vt == ViewType.FloorPlan ? TypesHolder.AllFloorPlanTemplates : TypesHolder.AllCeilingPlanTemplates;
            ViewFamilyType viewFamilyType = vt == ViewType.FloorPlan ? TypesHolder.FloorPlanFamilyType : TypesHolder.CeilingPlanFamilyType;

            using (Transaction t = new Transaction(BackGroundLayer.CurrentDoc, "Creating planView template"))
            {
                t.Start();

                View view = ViewPlan.Create(BackGroundLayer.CurrentDoc, viewFamilyType.Id, TypesHolder.Level.Id);

                if (view != null)
                {
                    if (view.IsViewValidForTemplateCreation())
                    {
                        View newViewTemplate;
                        bool templateExist = false;

                        if (viewSource.Any(x => StringHelpers.GetCompressedName(x.Name) == StringHelpers.GetCompressedName(row.GetName())))
                        {
                            //This viewTemplate already exists 
                            newViewTemplate = viewSource.First(x => StringHelpers.GetCompressedName(x.Name) == StringHelpers.GetCompressedName(row.GetName()));
                            templateExist = true;
                        }
                        else
                        {
                            newViewTemplate = view.CreateViewTemplate();
                        }
                        newViewTemplate.Name = row.GetName();
                        newViewTemplate.Discipline = row.RevitDiscipline;
                        newViewTemplate.DetailLevel = row.DetailLevel;
                        newViewTemplate.DisplayStyle = row.DisplayStyle;

                        if (templateExist)
                        {
                            if (vt == ViewType.FloorPlan)
                            {
                                TypesHolder.AllFloorPlanTemplates.RemoveAll(x => x.Name == newViewTemplate.Name);
                            }
                            else
                            {
                                TypesHolder.AllCeilingPlanTemplates.RemoveAll(x => x.Name == newViewTemplate.Name);
                            }
                        }

                        if (vt == ViewType.FloorPlan)
                        {
                            TypesHolder.AllFloorPlanTemplates.Add(newViewTemplate);
                        }
                        else
                        {
                            TypesHolder.AllCeilingPlanTemplates.Add(newViewTemplate);
                        }

                        ValidViewTemplates.Add(row.GetName());

                        BackGroundLayer.Logger.Info($"Floor view template {row.GetName()} created successfully");
                    }

                    BackGroundLayer.CurrentDoc.Delete(view.Id);
                }
                t.Commit();
            }
        }

        private void CreateSectionViewTemplate(ViewTemplateRowData row)
        {
            if (TypesHolder.Level == null)
            {
                return;
            }

            List<ViewSection> viewSource = TypesHolder.AllSectionViewTemplates;
            ViewFamilyType viewFamilyType = TypesHolder.SectionFamilyType;

            using (Transaction t = new Transaction(BackGroundLayer.CurrentDoc, "Creating section template"))
            {
                t.Start();

                BoundingBoxXYZ sectionBox = new BoundingBoxXYZ();
                sectionBox.Min = new XYZ(0, 0, 0);
                sectionBox.Max = new XYZ(10, 10, 10);

                ViewSection view = ViewSection.CreateSection(BackGroundLayer.CurrentDoc, viewFamilyType.Id, sectionBox);

                if (view != null)
                {
                    if (view.IsViewValidForTemplateCreation())
                    {
                        ViewSection newViewTemplate;
                        bool templateExist = false;

                        if (viewSource.Any(x => StringHelpers.GetCompressedName(x.Name) == StringHelpers.GetCompressedName(row.GetName())))
                        {
                            //This viewTemplate already exists 
                            newViewTemplate = viewSource.First(x => StringHelpers.GetCompressedName(x.Name) == StringHelpers.GetCompressedName(row.GetName()));
                            templateExist = true;
                        }
                        else
                        {
                            newViewTemplate = view.CreateViewTemplate() as ViewSection;
                        }

                        newViewTemplate.Name = row.GetName();
                        newViewTemplate.Discipline = row.RevitDiscipline;

                        newViewTemplate.DetailLevel = row.DetailLevel;
                        newViewTemplate.DisplayStyle = row.DisplayStyle;

                        if (templateExist)
                        {

                            TypesHolder.AllSectionViewTemplates.RemoveAll(x => x.Name == newViewTemplate.Name);

                        }

                        TypesHolder.AllSectionViewTemplates.Add(newViewTemplate);
                        ValidViewTemplates.Add(row.GetName());

                        BackGroundLayer.Logger.Info($"Section view template {row.GetName()} created successfully");
                    }

                    BackGroundLayer.CurrentDoc.Delete(view.Id);
                }

                t.Commit();
            }
        }

        private void CreateElevationViewTemplate(ViewTemplateRowData row)
        {
            var activeView = BackGroundLayer.CurrentDoc.ActiveView;
            if (!(activeView is ViewPlan))
            {
                DesktopUIContext.UIDoc.ActiveView = RevitViewsHelpers.GetLevelViewPlan(TypesHolder.Level);
            }

            if (TypesHolder.Level == null)
            {
                return;
            }

            List<ViewSection> viewSource = TypesHolder.AllElevationViewTemplates;
            ViewFamilyType viewFamilyType = TypesHolder.ElevationFamilyType;

            using (Transaction t = new Transaction(BackGroundLayer.CurrentDoc, "Creating elevation template"))
            {
                t.Start();

                ElevationMarker marker = ElevationMarker.CreateElevationMarker(BackGroundLayer.CurrentDoc,
                    viewFamilyType.Id, new XYZ(0, 0, 0), 100);

                ViewSection view = marker.CreateElevation(BackGroundLayer.CurrentDoc, BackGroundLayer.CurrentDoc.ActiveView.Id, 0);

                if (view != null)
                {
                    if (view.IsViewValidForTemplateCreation())
                    {
                        ViewSection newViewTemplate;
                        bool templateExist = false;

                        if (viewSource.Any(x => StringHelpers.GetCompressedName(x.Name) == StringHelpers.GetCompressedName(row.GetName())))
                        {
                            //This viewTemplate already exists 
                            newViewTemplate = viewSource.First(x => StringHelpers.GetCompressedName(x.Name) == StringHelpers.GetCompressedName(row.GetName()));
                            templateExist = true;
                        }
                        else
                        {
                            newViewTemplate = view.CreateViewTemplate() as ViewSection;
                        }

                        newViewTemplate.Name = row.GetName();
                        newViewTemplate.Discipline = row.RevitDiscipline;

                        newViewTemplate.DetailLevel = row.DetailLevel;
                        newViewTemplate.DisplayStyle = row.DisplayStyle;

                        if (templateExist)
                        {
                            TypesHolder.AllElevationViewTemplates.RemoveAll(x => x.Name == newViewTemplate.Name);
                        }

                        TypesHolder.AllElevationViewTemplates.Add(newViewTemplate);
                        ValidViewTemplates.Add(row.GetName());

                        BackGroundLayer.Logger.Info($"Elevation view template {row.GetName()} created successfully");
                    }
                }

                BackGroundLayer.CurrentDoc.Delete(view.Id);
                BackGroundLayer.CurrentDoc.Delete(marker.Id);

                t.Commit();
            }
        }

        private void RemoveNonCompliantTemplates()
        {
            List<View> allTemplates = TypesHolder.GetAllTemplates();
            var nonCompliant = allTemplates.Where(x => !ValidViewTemplates.Contains(x.Name)).ToList();

            using (Transaction t = new Transaction(BackGroundLayer.CurrentDoc, "Changing template"))
            {
                t.Start();

                foreach (var template in nonCompliant)
                {
                    TypesHolder.GetAllFamilyTemplates();

                    try
                    {
                        var usingIt = GetViewsUsingTemplate(BackGroundLayer.CurrentDoc, template);

                        foreach (var item in usingIt)
                        {
                            item.ViewTemplateId = TypesHolder.GetTemplateByViewType(item);
                        }

                        BackGroundLayer.CurrentDoc.Delete(template.Id);

                        BackGroundLayer.Logger.Info($"{template.Name}  ({template.ViewType.ToString()}) template was not compliant with the standard and was removed successfully");
                    }
                    catch (Exception)
                    {

                    }
                    
                }
                t.Commit();
            }
        }


        IEnumerable<View> GetViewsUsingTemplate(Document doc, View template)
        {
            if (template == null || !template.IsTemplate)
                throw new System.ArgumentException("The provided view must be a template (IsTemplate == true).", nameof(template));

            ElementId templateId = template.Id;

            var views = new FilteredElementCollector(doc)
                .OfClass(typeof(View))
                .Cast<View>()
                .Where(v => !v.IsTemplate && v.ViewTemplateId == templateId)
                .ToList();

            return views;
        }

        #endregion

        #region ViewTypes creation
        private void CreateViewType(ViewTypeRowData row)
        {
            TypesHolder.GetAllFamilyTypes();

            ValidViewTypes.Add(row.GetName());

            string viewName = row.GetName();

            try
            {
                List<ViewFamilyType> types = TypesHolder.GetCorrectFamilyTypeList(row.ViewType);

                if (types.Any(x => StringHelpers.GetCompressedName(x.Name) == StringHelpers.GetCompressedName(viewName)))
                {
                    return;
                }

                ElementId templateId = TypesHolder.GetTemplateId(viewName, row.ViewType, row.TemplateName);

                using (Transaction tx = new Transaction(BackGroundLayer.CurrentDoc, "Create View Types"))
                {
                    tx.Start();

                    ViewFamilyType selectedFt = TypesHolder.GetCorrectFamilyType(row.ViewType);
                    ElementType newType = selectedFt.Duplicate(viewName) as ElementType;

                    Parameter param = newType.get_Parameter(BuiltInParameter.DEFAULT_VIEW_TEMPLATE);
                    if (param != null && !param.IsReadOnly)
                    {
                        param.Set(templateId);
                    }

                    TypesHolder.AddViewType(newType as ViewFamilyType, row.ViewType);

                    BackGroundLayer.Logger.Info($"{row.GetName()} ({row.ViewType.ToString()}) view type created successfully");

                    tx.Commit();
                }
            }
            catch (Exception)
            {
                BackGroundLayer.Logger.Error($"{row.GetName()} ({row.ViewType.ToString()}) view type could not be created");
            }
        }
        private void RemoveNonCompliantViewTypes()
        {
               
            List<View> AllViewInstancesInDocument = GetAllViewInstancesInDoc();

            List<ViewFamilyType> allViewTypesInProject = new FilteredElementCollector(BackGroundLayer.CurrentDoc)
                    .OfClass(typeof(ViewFamilyType))
                    .Cast<ViewFamilyType>()
                    .Where(vft => vft.ViewFamily == ViewFamily.FloorPlan || vft.ViewFamily == ViewFamily.CeilingPlan || vft.ViewFamily == ViewFamily.Section || vft.ViewFamily == ViewFamily.Elevation)
                    .ToList();

                
            List<ViewFamilyType> allCompliantViews = new List<ViewFamilyType>();
            List<ViewFamilyType> allNonCompliantViewTypes = new List<ViewFamilyType>();

            var compliantDataRows = Reader.GetRowDataList().Where(r => r is ViewTypeRowData).Select(r => r as ViewTypeRowData).ToList();

            foreach (var item in allViewTypesInProject)
            {
                if (compliantDataRows.Any(x => x.GetName() == item.Name && x.ViewType == RevitViewsHelpers.GetViewTypeFromViewFamily(item.ViewFamily)))
                {
                    allCompliantViews.Add(item);
                }
                else
                {
                    allNonCompliantViewTypes.Add(item);
                }
            }

            ViewFamilyType defaultFamily = allCompliantViews.FirstOrDefault();

            var allNonCompliantViewsOrderedByType = allNonCompliantViewTypes
                .GroupBy(vft => vft.ViewFamily)
                .ToList();

            foreach (var group in allNonCompliantViewsOrderedByType)
            {
                ViewFamily vf = group.First().ViewFamily;

                if (group.Count() > 0)
                {
                    int total = group.Count();

                    while (total > 0)
                    {
                        var itemToRemove = group.ElementAt(total - 1);

                        try
                        {
                            using (Transaction ty = new Transaction(BackGroundLayer.CurrentDoc, "Remove non compliant View types"))
                            {
                                ty.Start();

                                AllViewInstancesInDocument = GetAllViewInstancesInDoc();

                                //Foreach view that is using it, change it to a default one
                                var allViewsThatUsesThisVFT = AllViewInstancesInDocument.Where(vft => vft.GetTypeId().Value == itemToRemove.Id.Value).ToList();

                                ViewFamilyType replaceFam = allCompliantViews.FirstOrDefault(x => x.ViewFamily == itemToRemove.ViewFamily && x.Id != itemToRemove.Id);

                                foreach (var v in allViewsThatUsesThisVFT)
                                {
                                    try
                                    {
                                        v.ChangeTypeId(replaceFam.Id);
                                    }
                                    catch (Exception) { }
                                }

                                ty.Commit();
                            }

                            using (Transaction tz = new Transaction(BackGroundLayer.CurrentDoc, "Remove non compliant View types"))
                            {
                                tz.Start();

                                if (DesktopUIContext.UIDoc.ActiveView.GetTypeId() != itemToRemove.Id)
                                {
                                    BackGroundLayer.CurrentDoc.Delete(itemToRemove.Id);
                                    allViewTypesInProject.Remove(itemToRemove);

                                    BackGroundLayer.Logger.Info($"{itemToRemove.Name}  ({itemToRemove.ViewFamily.ToString()}) view type was not compliant with the standard and was removed successfully");
                                }
                                tz.Commit();
                            }
                        }
                        catch (Exception) { }

                        total--;
                    }
                }
            }
        }

        private List<View> GetAllViewInstancesInDoc()
        {
            List<View> AllViewInstancesInDocument = new FilteredElementCollector(BackGroundLayer.CurrentDoc)
                 .OfClass(typeof(View))
                 .WhereElementIsNotElementType()
                 .Where(x => (x is ViewPlan) || (x is ViewSection) || (x is View3D))
                 .Cast<View>()
                 .Where(y => !y.IsTemplate)
                 .ToList();

            return AllViewInstancesInDocument;
        }

        public void RunDetective(PowerBIData detData)
        {
            throw new NotImplementedException();
        }
        #endregion
    }
}
