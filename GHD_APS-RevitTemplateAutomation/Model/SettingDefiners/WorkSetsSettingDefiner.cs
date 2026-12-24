using Autodesk.Revit.DB;
using GHD_RevitTemplateAutomation.Helpers;
using GHD_RevitTemplateAutomation.Models;
using GHD_RevitTemplateAutomation.RevitShared.Helpers;
using GHD_RevitTemplateAutomation.RevitShared.Interfaces;
using GHD_RevitTemplateAutomation.RevitShared.Models.Detective;
using System;
using System.Collections.Generic;
using System.Linq;
using BL = GHD_RevitTemplateAutomation.BackGroundLayer;

namespace GHD_RevitTemplateAutomation.RevitShared.Models.SettingDefiners
{
    internal class WorksetSettingDefiner : ISettingDefiner
    {
        public IExcelReader Reader { get; set; }
        public Enums.RevitSetting SettingType { get; set; }

        public List<string> ValidWorkSets { get; set; }

        public bool Result { get; set; }
     
        public WorksetSettingDefiner()
        {
            Reader = new WorksetExcelReader(BackGroundLayer.ContentFolder);
            Reader.GetExcelInformation(13);
            SettingType = Enums.RevitSetting.Viewports;
            ValidWorkSets = new List<string>();
            Result = true;
        }

        public void RemoveUnused()
        {

        }

        public void SetStuff(string v)
        {
            if (!BL.CurrentDoc.IsWorkshared)
            {
                Autodesk.Revit.UI.TaskDialog.Show("GHD", "The current document is not workshared. Worksets cannot be created.");
                Result = false;

                BL.Logger.Error("The current document is not workshared. Worksets cannot be created.");

                return;
            }

            var fwc = new FilteredWorksetCollector(BL.CurrentDoc).OfKind(WorksetKind.UserWorkset);

            var groupedWorksets = Reader.GetRowDataList()
                .Select(x => x as WorksetRowData)
                .GroupBy(y => y.Discipline).ToList();

            foreach (var discGroup in groupedWorksets)
            {
                foreach (var rowData in discGroup)
                {
                    using (Transaction t = new Transaction(BL.CurrentDoc, "Worksets creation"))
                    {
                        t.Start();

                        Workset wsToEdit = null;

                        if (fwc.Any(x => x.Name == rowData.GetName()))
                        {
                            wsToEdit = fwc.FirstOrDefault(x => x.Name == rowData.GetName());
                            BL.Logger.Info($"Workset '{rowData.GetName()}' already exists, its visibility settings will be updated");
                        }
                        else
                        {
                            wsToEdit = Workset.Create(BL.CurrentDoc, rowData.GetName());
                            BL.Logger.Info($"Workset '{rowData.GetName()}' created");
                        }

                        var defaultVisibility = WorksetDefaultVisibilitySettings.GetWorksetDefaultVisibilitySettings(BL.CurrentDoc);
                        defaultVisibility.SetWorksetVisibility(wsToEdit.Id, rowData.Visibility);

                        
                        t.Commit();
                    }
                }
            }

            ValidWorkSets = Reader.GetRowDataList()
                .Select(x => x as WorksetRowData)
                .Select(y => y.GetName())
                .ToList();
        }

        public void CleanupNonCompliantWS()
        {
            var fwc = new FilteredWorksetCollector(BL.CurrentDoc).OfKind(WorksetKind.UserWorkset);

            Workset def = fwc.FirstOrDefault(x => x.Name == ValidWorkSets.First());

            var wsTable = BL.CurrentDoc.GetWorksetTable();
            wsTable.SetActiveWorksetId(def.Id);

            List<Workset> wsToCheckOut = fwc
                .Where(x => !ValidWorkSets.Contains(x.Name))
                .ToList();

            foreach (Workset wsToCheck in wsToCheckOut)
            {
                var idsToCheckout = new List<WorksetId> { wsToCheck.Id };

                try
                {
                    ICollection<WorksetId> owned = WorksharingUtils.CheckoutWorksets(BL.CurrentDoc, idsToCheckout);
                }
                catch (Exception e) 
                {
                    BL.Logger.Error("Could not check-out the Workset: " + wsToCheck.Name + ". Error information :" + e.Message);
                }
                
            }

            foreach (Workset ws in wsToCheckOut)
            {
                using (Transaction t1 = new Transaction(BL.CurrentDoc, "Worksets prefixing"))
                {
                    t1.Start();
                    
                    string newName = "Non-Compliant_" + ws.Name;

                    int i = 0;

                    while(!WorksetTable.IsWorksetNameUnique(BL.CurrentDoc, newName))
                    {
                        newName += "-" + i.ToString();
                        i++;
                    }

                    WorksetTable.RenameWorkset(BackGroundLayer.CurrentDoc, ws.Id, newName);

                    BL.Logger.Info($"Renamed workset {ws.Name} to {newName}, you must relocate its content to a compliant WorkSet then and remove it");

                    t1.Commit();
                }
            }
        }


        private static bool IsUserWorksetEmpty(Document doc, WorksetId wsId)
        {
            var filter = new ElementWorksetFilter(wsId, false);

            return !new FilteredElementCollector(doc)
                .WherePasses(filter)
                .WhereElementIsNotElementType()
                .Take(1)
                .Any();
        }


        public void RelinquishOwnership()
        {
            var doc = BL.CurrentDoc;

            // --- Preflight ---
            if (doc == null) return;
            if (!doc.IsWorkshared) return;
            if (doc.IsModifiable) return;   // ensure no transaction/group/subtransaction is open
            if (doc.IsReadOnly) return;
            if (doc.IsDetached) return;

            try
            {
                // 1) Reload Latest (no tunable options)
                doc.ReloadLatest(new ReloadLatestOptions());

                // 2) Mandatory local save before first SWC (server/cloud locals)
                doc.Save();

                // 3) Prepare options
                var transOpts = new TransactWithCentralOptions();

                var relinquish = new RelinquishOptions(false)
                {
                    CheckedOutElements = true,
                    UserWorksets = true,
                    ViewWorksets = true,
                    FamilyWorksets = true,
                    StandardWorksets = true
                };

                var syncOpts = new SynchronizeWithCentralOptions
                {
                    SaveLocalBefore = true,
                    SaveLocalAfter = true,
                    Comment = "Relinquish all via automation"
                };
                syncOpts.SetRelinquishOptions(relinquish);

                // 4) SWC
                doc.SynchronizeWithCentral(transOpts, syncOpts);
            }
            catch (Exception ex)
            {
               BL.Logger.Error(ex);
                throw;
            }
        }

        public void RunDetective(PowerBIData detData)
        {
            throw new NotImplementedException();
        }
    }
}
