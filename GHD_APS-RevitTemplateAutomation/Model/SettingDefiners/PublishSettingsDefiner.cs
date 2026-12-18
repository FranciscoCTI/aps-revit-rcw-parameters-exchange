using Autodesk.Revit.DB;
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
    internal class PublishSettingDefiner : ISettingDefiner
    {
        public IExcelReader Reader { get; set; }
        public Enums.RevitSetting SettingType { get ; set; }
        public PrintManager PrintManager { get; set; }
        ViewSheetSetting ViewSheetSetting { get; set; }

        public PublishSettingDefiner()
        {
            Reader = new PublishSettingsExcelReader(BackGroundLayer.ContentFolder);
            Reader.GetExcelInformation(7);
            SettingType = Enums.RevitSetting.PublishSettings;
            ConfigurePrintManagerToGetSets();
            ViewSheetSetting = PrintManager.ViewSheetSetting;
        }

        public void RemoveUnused()
        {
            
        }

        public void SetStuff(string v)
        {
            BackGroundLayer.Logger.Info("Starting publish settings definition");

            List<View> allViews = GetAllViews();

            RemoveAllSets();

            using (Transaction t = new Transaction(BackGroundLayer.CurrentDoc, "Set publish settings"))
            {
                t.Start();

                foreach (var item in Reader.GetRowDataList())
                {
                    CreatePublishSet(item, allViews);
                }

                t.Commit();
            }

            var defaultSets = GetAllPublishSets().Where(x => x.Name == "Set 1");

            if (defaultSets.Any())
            {
                using (Transaction t = new Transaction(BackGroundLayer.CurrentDoc, "Removing default set"))
                {
                    t.Start();
                    BackGroundLayer.CurrentDoc.Delete(defaultSets.First().Id);

                    var existingPublishSets = defaultSets.Select(x => x.Name).ToList();

                    string names = "<";

                    foreach (var name in existingPublishSets)
                    {
                        names += name + ", ";
                    }

                    names += ">";

                    BackGroundLayer.Logger.Info($"Existing publish sets removed, names: " + names);
                    t.Commit();
                }
                
            }

            BackGroundLayer.Logger.Info("Publish sets definition finished");
        }

        private void ConfigurePrintManagerToGetSets()
        {
            using (Transaction t = new Transaction(BackGroundLayer.CurrentDoc, "Configuring"))
            {
                t.Start();
                PrintManager = BackGroundLayer.CurrentDoc.PrintManager;
                PrintManager.PrintRange = PrintRange.Select;
                PrintManager.Apply();
                t.Commit();
            }
        }

        private List<View> GetAllViews()
        {
      
            List<View> result = new List<View>();
            result.AddRange(RevitGeometryHelpers.Get2DViews());
            result.AddRange(RevitGeometryHelpers.Get3DViews());
            result.AddRange(RevitGeometryHelpers.GetSheets());

            return result.Where(x=>!x.IsTemplate).ToList();
        }

        private void CreatePublishSet(IRowData item, List<View> allViews)
        {
            PublishSettingsRowData rd = item as PublishSettingsRowData;
            ViewSet IRViewSet = new ViewSet();

            var views = GetAllViewsToInclude(rd, allViews);

            foreach (var view in views) 
            {
                IRViewSet.Insert(view);
            }
            try
            {
                ViewSheetSetting.CurrentViewSheetSet.Views = IRViewSet;
                string viewSetName = rd.GetName();
                ViewSheetSetting.SaveAs(viewSetName);
                PrintManager.Apply();

                BackGroundLayer.Logger.Info($"Publish set {viewSetName} created with {views.Count} views/sheets");
            }
            catch (Exception ex)
            {
                BackGroundLayer.Logger.Error($"Error creating publish set {rd.GetName()}: {ex.Message}");
                return;
            }
            
        }

        private List<View> GetAllViewsToInclude(PublishSettingsRowData rd, List<View> allViews)
        {
            List<View> filteredList = allViews;

            if (rd.ViewUses.Any())
            {

                filteredList = allViews
                    .Where(v =>
                    {
                        // Exclude view templates
                        if (v.IsTemplate)
                            return false;

                        Parameter p = v.LookupParameter("View Use");
                        if (p == null)
                            return false;

                        // Ensure it is a string parameter
                        if (p.StorageType != StorageType.String)
                            return false;

                        string value = p.AsString();
                        if (value == null) return false;

                        return rd.ViewUses.Contains(StringHelpers.GetCompressedName(value));
                    })
                    .ToList();
            }

            if (rd.ExclusionPrefixes.Any())
            {
                filteredList = filteredList
                    .Where(v =>
                    {
                        string viewNameCompressed = StringHelpers.GetCompressedName(v.Name);
                        foreach (var prefix in rd.ExclusionPrefixes)
                        {
                            var compressedPrefix = StringHelpers.GetCompressedName(prefix);

                            if (viewNameCompressed.StartsWith(compressedPrefix))
                                return false;

                            if (v is ViewSheet vs && StringHelpers.GetCompressedName(vs.SheetNumber).Contains(compressedPrefix))
                            {
                                return false;
                            }
                        }
                        return true;
                    })
                    .ToList();
            }

            if (!rd.IncludeSheets) 
            {
                filteredList = filteredList
                    .Where(v => !(v is ViewSheet))
                    .ToList();
            }
            if (!rd.Include2DViews)
            {
                filteredList = filteredList
                    .Where(v => v.ViewType == ViewType.DrawingSheet ||
                    v.ViewType == ViewType.ThreeD)
                    .ToList();
            }
            if (!rd.Include3DViews)
            {
                filteredList = filteredList
                                .Where(x => x.ViewType != ViewType.ThreeD)
                                .ToList();
            }

            return filteredList;
        }

        private void RemoveAllSets()
        {
            using (Transaction t = new Transaction(BackGroundLayer.CurrentDoc, "Removing all sets"))
            {
                t.Start();
                FilteredElementCollector collector = new FilteredElementCollector(BackGroundLayer.CurrentDoc)
                    .OfClass(typeof(ViewSheetSet));

                IList<ElementId> setIdsToDelete = collector
                    .Select(e => e.Id)
                    .ToList();

                if (setIdsToDelete.Any())
                {
                    var notRemoving = setIdsToDelete.Where(x => x == (ViewSheetSetting.CurrentViewSheetSet as ViewSheetSet).Id).First();

                    setIdsToDelete.Remove(notRemoving);

                    BackGroundLayer.CurrentDoc.Delete(setIdsToDelete);
                }
              
                t.Commit();

            }
        }

        private List<ViewSheetSet> GetAllPublishSets()
        {
            FilteredElementCollector collector = new FilteredElementCollector(BackGroundLayer.CurrentDoc)
                    .OfClass(typeof(ViewSheetSet));

            return collector.Select(x=>(x as ViewSheetSet)).ToList();
        }

        public void RunDetective(PowerBIData detData)
        {
            throw new NotImplementedException();
        }
    }
}
