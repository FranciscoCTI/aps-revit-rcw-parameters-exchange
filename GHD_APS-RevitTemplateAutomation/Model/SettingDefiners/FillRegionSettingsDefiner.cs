using Autodesk.Revit.DB;
using GHD_RevitTemplateAutomation.Models;
using GHD_RevitTemplateAutomation.RevitShared.Helpers;
using GHD_RevitTemplateAutomation.RevitShared.Interfaces;
using System;
using System.Collections.Generic;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Runtime.ExceptionServices;
using static GHD_RevitTemplateAutomation.Helpers.Enums;

namespace GHD_RevitTemplateAutomation.RevitShared.Models
{
    public class FillRegionSettingsDefiner : BaseSettingsDefiner
    {
        public List<ElementType> ValidTickMarks = new List<ElementType>();

        public FillRegionSettingsDefiner()
        {
            Reader = new FillRegionExcelReader(BackGroundLayer.ContentFolder);
            Reader.GetExcelInformation(15);
            SettingType = RevitSetting.FillPatterns;
        }

        public override void SetStuff(string v)
        {
            //Get all the current fill regions as RD
            IList<FillRegionRowData> currentFillRegions = GetAllFilledRegionTypesAsRd();

            //Get all the valid FR from Reader
            List<FillRegionRowData> validFR = Reader.GetRowDataList().Select(x => x as FillRegionRowData).ToList();

            List<FillRegionRowData> processedListOfCompliantFillRegions = DetectiveHelpers.ProcessListOfCompliantFillRegions(validFR);

            //Get a default FR to replace instances
            FillRegionRowData defaultFR = currentFillRegions.Where(x => validFR.Any(z => z.GetName() == x.GetName())).FirstOrDefault();

            if (defaultFR == null)
            {
                defaultFR = currentFillRegions.First();
            }

            //Foreach valid FR, if exists replace values, if not, create
            foreach (var fr in processedListOfCompliantFillRegions)
            {
                if (currentFillRegions.Any(x => x.GetName().Trim() == fr.GetName().Trim()))
                {
                    //Assign values
                    FilledRegionType existingFrt = currentFillRegions.Where(x => x.GetName().Trim() == fr.GetName().Trim()).FirstOrDefault().Element as FilledRegionType;

                    using (Transaction t = new Transaction(BackGroundLayer.CurrentDoc, "Setting up FR"))
                    {
                        t.Start();

                        AssignFRValues(existingFrt, fr);
                        BackGroundLayer.Logger.Info("Values assigned to to fillRegion: " + existingFrt.Name);

                        t.Commit();
                    }
                }
                else
                {
                    //Create new
                    FilledRegionType frToCopy = currentFillRegions.First().Element as FilledRegionType;

                    FilledRegionType newType;

                    if (frToCopy != null)
                    {
                        using (Transaction t = new Transaction(BackGroundLayer.CurrentDoc, "Creating FR"))
                        {
                            t.Start();

                            try
                            {

                                newType = frToCopy.Duplicate(fr.GetName().Trim()) as FilledRegionType;

                                AssignFRValues(newType, fr);
                                BackGroundLayer.Logger.Info("New fillregion created: " + newType.Name);

                                t.Commit();
                            }
                            catch (Exception)
                            {
                                //Could not create it
                                t.RollBack();
                            }

                        }
                    }

                }
            }

            //Replace all the instances existent
            var allFRInstances = getallFillRegionInstances();

            var allNeededToChange = allFRInstances.Where(x => !processedListOfCompliantFillRegions.Any(y => y.GetName() == x.Name));

            allFRInstances = allFRInstances.Where(x => x.GetTypeId() != defaultFR.Element.Id).ToList();

            using (Transaction t = new Transaction(BackGroundLayer.CurrentDoc, "Creating FR"))
            {
                t.Start();

                foreach (var frt in allFRInstances)
                {
                    frt.ChangeTypeId(defaultFR.Element.Id);
                }

                t.Commit();
            }


            //Remove all unneded FR
            currentFillRegions = GetAllFilledRegionTypesAsRd();
            var toRemove = currentFillRegions.Where(x => !processedListOfCompliantFillRegions.Any(y => x.GetName().Trim() == y.GetName().Trim())).ToList();

            using (Transaction t = new Transaction(BackGroundLayer.CurrentDoc, "Removing FR"))
            {
                t.Start();

                foreach (var frt in toRemove)
                {
                    BackGroundLayer.Logger.Info($"Fill region '{frt.GetName()}' removed");
                    BackGroundLayer.CurrentDoc.Delete(frt.Element.Id);
                }

                t.Commit();
            }
        }

        private List<FilledRegion> getallFillRegionInstances()
        {
            var regions = new FilteredElementCollector(BackGroundLayer.CurrentDoc)
                .OfClass(typeof(FilledRegion))
                .WhereElementIsNotElementType()
                .Cast<FilledRegion>()
                .ToList();

            return regions;
        }

        private void AssignFRValues(FilledRegionType existingFrt, FillRegionRowData fr)
        {
            FillPatternSettingsDefiner fpsd = new FillPatternSettingsDefiner();
            var allPatTypes = fpsd.GetAllFillPatternTypes(BackGroundLayer.CurrentDoc);

            var draftingPats = allPatTypes.Where(x => x.GetFillPattern().Target == FillPatternTarget.Drafting);

            try
            {
                var foreGroundPat = allPatTypes.Where(x => x.Name == fr.ForegroundPatternName).FirstOrDefault();

                if (foreGroundPat != null)
                {
                    existingFrt.ForegroundPatternId = foreGroundPat.Id;
                    existingFrt.ForegroundPatternColor = fr.ForegroundPatternColor;
                }
                else
                {
                    //Default values
                    existingFrt.ForegroundPatternId = ElementId.InvalidElementId;
                    existingFrt.ForegroundPatternColor = new Color(0, 0, 0);
                }

                var backGroundPat = draftingPats.Where(x => x.Name == fr.BackgroundPatternName).FirstOrDefault();

                if (backGroundPat != null)
                {
                    existingFrt.BackgroundPatternId = backGroundPat.Id;
                    existingFrt.BackgroundPatternColor = fr.BackgroundPatternColor;
                }
                else
                {
                    existingFrt.BackgroundPatternId = ElementId.InvalidElementId;
                    existingFrt.BackgroundPatternColor = new Color(0, 0, 0);
                }

                existingFrt.LineWeight = fr.LineWeight;
                existingFrt.IsMasking = fr.Masking;


            }
            catch (Exception)
            {
                //Could not sert up it

            }
        }

        public override void RemoveUnused()
        {


        }

        public List<FilledRegionType> GetAllFillRegionTypes(Document doc)
        {
            if (doc == null) throw new System.ArgumentNullException(nameof(doc));
            return new FilteredElementCollector(doc)
                .OfClass(typeof(FilledRegionType))
                .Cast<FilledRegionType>()
                .Where(di => di.FamilyName != di.Name)
                .ToList();
        }

        internal IList<FillRegionRowData> GetAllFilledRegionTypesAsRd()
        {
            List<FilledRegionType> allFillRegionTypes = GetAllFillRegionTypes(BackGroundLayer.CurrentDoc);

            List<FillRegionRowData> result = new List<FillRegionRowData>();

            foreach (FilledRegionType frt in allFillRegionTypes)
            {
                result.Add(new FillRegionRowData(frt));
            }

            return result;
        }
    }
}