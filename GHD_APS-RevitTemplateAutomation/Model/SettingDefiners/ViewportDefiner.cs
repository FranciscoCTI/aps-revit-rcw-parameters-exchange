using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using GHD_RevitTemplateAutomation.Helpers;
using GHD_RevitTemplateAutomation.Models;
using GHD_RevitTemplateAutomation.RevitShared.Helpers;
using GHD_RevitTemplateAutomation.RevitShared.Interfaces;
using GHD_RevitTemplateAutomation.RevitShared.Models.Detective;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace GHD_RevitTemplateAutomation.RevitShared.Models.SettingDefiners
{
    internal class ViewportDefiner : ISettingDefiner
    {
        public IExcelReader Reader { get; set; }
        public Enums.RevitSetting SettingType { get ; set; }

        public ViewportDefiner()
        {
            Reader = new ViewportExcelReader(BackGroundLayer.ContentFolder);
            Reader.GetExcelInformation(5);
            SettingType = Enums.RevitSetting.Viewports;
        }

        public void RemoveUnused()
        {
            
        }

        public void SetStuff(string v)
        {
            var viewportTypes = RevitViewsHelpers.GetAllViewportTypes();

            List<Viewport> allViewPorts = RevitViewsHelpers.GetAllViewports();

            List<ElementType> currentValidViewportTypes = new List<ElementType>();

            Dictionary<string, string> viewsValuePairs = CreateDictionaryWithValidViewPortNames();

            List<string> viewportTypesToCreate = new List<string>();

            foreach (var item in viewsValuePairs)
            {
                if (!viewportTypes.Any(x => RevitViewsHelpers.GetCompressedViewPortName(x.Name) == item.Value))
                {
                    viewportTypesToCreate.Add(item.Key);
                }
                else
                {
                    currentValidViewportTypes.Add(viewportTypes.FirstOrDefault(x => RevitViewsHelpers.GetCompressedViewPortName(x.Name) == item.Value) as ElementType);
                }
            }

            ElementType defaultViewPortType = GetDefaultViewportType(viewportTypes, viewsValuePairs.First().Key);

            List<ElementType> toDelete = GetViewportTypesToDelete(viewportTypes, viewsValuePairs, defaultViewPortType);

           CreateTheNewViewportTypes(viewportTypesToCreate, allViewPorts, ref currentValidViewportTypes, ref toDelete, ref defaultViewPortType);

           var viewPortsThatDoesNotComply = allViewPorts.Where(existing => !currentValidViewportTypes.Any(viepType => viepType.Id == existing.GetTypeId())).ToList();

           defaultViewPortType = currentValidViewportTypes.First();

            ChangeTypeOfDependentElements( defaultViewPortType);

           ChangingViewportTypes(viewPortsThatDoesNotComply, defaultViewPortType.Id);

           RemoveUnnededViewportTypes(ref toDelete);

           SetTheFinalViewportValues();
           
            BackGroundLayer.Logger.Info("Finished setting up viewport types");
        }

        private void ChangeTypeOfDependentElements(ElementType defaultViewPortType)
        {
            var viewportTypes = RevitViewsHelpers.GetAllViewportTypes();

            foreach (var viewportType in viewportTypes)
            {
                Transaction t = new Transaction(BackGroundLayer.CurrentDoc, "Purgeable detection");

                t.Start();

                var depIds = viewportType.GetDependentElements(null);

                int count = 0;

                foreach (var dep in depIds)
                {
                    var depElementToBeRemoved = BackGroundLayer.CurrentDoc.GetElement(dep);
                    if (depElementToBeRemoved != null &&
                        (
                        (depElementToBeRemoved is ScheduleSheetInstance) ||
                        (depElementToBeRemoved is ViewSheet) ||
                        (depElementToBeRemoved is ViewDrafting) ||
                        (depElementToBeRemoved is Viewport)
                        )
                        )
                    {
                        try
                        {
                            depElementToBeRemoved.ChangeTypeId(defaultViewPortType.Id);
                        }
                        catch (Exception) { }
                    }
                }

                t.Commit();
            }
        }

        private Dictionary<string, string> CreateDictionaryWithValidViewPortNames()
        {
            List<string> originalValidTypes = Reader.GetRowDataList()
                .Select(x => x.GetName())
                .ToList();

            List<string> compressedValidTypes = Reader.GetRowDataList()
                .Select(x => RevitViewsHelpers.GetCompressedViewPortName(x.GetName()))
                .ToList();

            Dictionary<string, string> viewsValuePairs = new Dictionary<string, string>();

            int i = 0;

            foreach (var item in originalValidTypes)
            {
                viewsValuePairs.Add(item, compressedValidTypes[i]);
                i++;
            }
            return viewsValuePairs;
        }

        private ElementType GetDefaultViewportType(List<Element> viewportTypes, string def)
        {
            ElementType defaultViewPortType = viewportTypes.FirstOrDefault(vt => RevitViewsHelpers.GetCompressedViewPortName(vt.Name) == RevitViewsHelpers.GetCompressedViewPortName(def)) as ElementType;

            if (defaultViewPortType == null)
            {
                defaultViewPortType = viewportTypes.FirstOrDefault() as ElementType;
            }
            return defaultViewPortType;
        }

        private List<ElementType> GetViewportTypesToDelete(List<Element> viewportTypes, Dictionary<string, string> viewsValuePairs, ElementType defaultViewPortType)
        {
            List<String> compressedValidTypes = viewsValuePairs.Values.ToList();

            var viewPortTypesThatDoesNotComply = viewportTypes.Where(vt => !compressedValidTypes.Contains(RevitViewsHelpers.GetCompressedViewPortName(vt.Name))).Cast<ElementType>().ToList();

            List<ElementType> toDelete = viewPortTypesThatDoesNotComply.OrderBy(q => q.Id.Value).ToList();

            foreach (var item in viewsValuePairs)
            {
                var viewPortTypesWithThatName = viewportTypes.Where(x => RevitViewsHelpers.GetCompressedViewPortName(x.Name) == item.Value).ToList();

                if (viewPortTypesWithThatName.Count < 2)
                {
                    continue;
                }

                foreach (var v in viewPortTypesWithThatName)
                {
                    if (v.Id != defaultViewPortType.Id)
                    {
                        toDelete.Add(v as ElementType);
                    }
                }
            }

            return toDelete;
        }

        private void CreateTheNewViewportTypes(List<string> viewportTypesToCreate, List<Viewport> allViewPorts, ref List<ElementType> currentValidViewportTypes, ref List<ElementType> toDelete, ref ElementType defaultViewPortType)
        {
            if (toDelete.Any() && !viewportTypesToCreate.Any())
            {
                ReuseTheOldestType(ref toDelete, allViewPorts, ref defaultViewPortType);
            }

            foreach (var vtc in viewportTypesToCreate)
            {
                CreateANewViewportType(vtc, ref currentValidViewportTypes, ref toDelete, defaultViewPortType);
                BackGroundLayer.Logger.Info(String.Format("{0} viewport created", vtc));
            }
        }

        private void CreateANewViewportType(string vtc, ref List<ElementType> currentValidViewportTypes, ref List<ElementType> toDelete, ElementType defaultViewPortType)
        {
            using (Transaction t = new Transaction(BackGroundLayer.CurrentDoc, "create new viewport types"))
            {
                t.Start();

                ElementType newType = null;

                if (toDelete.Any())
                {
                    newType = toDelete.First();
                    newType.Name = vtc;
                    toDelete.RemoveAt(0);
                }
                else

                {
                    newType = RevitViewsHelpers.CopyAViewportType(vtc, defaultViewPortType);
                }

                currentValidViewportTypes.Add(newType);
                t.Commit();
            }
        }

        private void ReuseTheOldestType(ref List<ElementType> toDelete, List<Viewport> allViewPorts, ref ElementType defaultViewPortType)
        {
            using (Transaction t = new Transaction(BackGroundLayer.CurrentDoc, "Reuse uldest viewport types"))
            {
                t.Start();

                ElementId id = defaultViewPortType.Id;

                var newType = toDelete.First();
                newType.Name = defaultViewPortType.Name;

                var viewPortsUsingCurrentDefaultType = allViewPorts.Where(vp => vp.GetTypeId() == id).ToList();

                toDelete.Add(defaultViewPortType);
                defaultViewPortType = newType;
                toDelete.RemoveAt(0);

                foreach (var item in viewPortsUsingCurrentDefaultType)
                {
                    item.ChangeTypeId(defaultViewPortType.Id);
                }
                t.Commit();
            }
        }

        private void ChangingViewportTypes(List<Viewport> viewPortsThatDoesNotComply, ElementId id)
        {
            using (Transaction t = new Transaction(BackGroundLayer.CurrentDoc, "Changing viewport type"))
            {
                t.Start();

                foreach (var vp in viewPortsThatDoesNotComply)
                {
                    if (id != null)
                    {
                        vp.ChangeTypeId(id);
                    }
                }

                t.Commit();
            }
        }

        private void RemoveUnnededViewportTypes(ref List<ElementType> toDelete)
        {
            string removedElements = "";

            foreach (var itemToRemove in toDelete)
            {
                using (Transaction t = new Transaction(BackGroundLayer.CurrentDoc, "Removing not needed viewport types"))
                {
                    t.Start();

                    var depending = itemToRemove.GetDependentElements(null);

                    foreach (var dependentElement in depending)
                    { 
                        Element e = BackGroundLayer.CurrentDoc.GetElement(dependentElement);
                        if (e != null)
                        {
                            removedElements += "\n" + e.Name; 
                        }
                    }

                    var removed = BackGroundLayer.CurrentDoc.Delete(itemToRemove.Id);

                    t.Commit();
                }
            }

            TaskDialog.Show("These are the elements removed", removedElements);
        }
        private void SetTheFinalViewportValues()
        {
            List<Element> viewportTypesFinal = RevitViewsHelpers.GetAllViewportTypes();

            ViewportParameterSetter setter = new ViewportParameterSetter(Reader.GetRowDataList().Select(x=>x as ViewportRowData).ToList());

            foreach (var item in viewportTypesFinal)
            {
                setter.SetPropertiesForAViewportType(item as ElementType);
            }
        }

        public void RunDetective(PowerBIData detData)
        {
            throw new NotImplementedException();
        }
    }
}
