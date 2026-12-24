using Autodesk.Revit.DB;
using GHD_RevitTemplateAutomation.Helpers;
using GHD_RevitTemplateAutomation.RevitShared.Helpers;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;

namespace GHD_RevitTemplateAutomation.RevitShared.Models
{
    public class FamilyMappingContentLoader : BaseContentLoader
    {
        public FamilyMappingContentLoader()
        {
            Reader = new SwappingExcelReader(BackGroundLayer.ContentFolder);
            Reader.GetExcelInformation(0);
            ContentType = Enums.TypeOfContent.Families;
        }

        public override void LoadContent(string explanation)
        {
            PurgeAnnotationFamiliesNotUsed();

            AlwaysLoadFamilyOptions loadOptions = new AlwaysLoadFamilyOptions();

            var allElements = Reader.GetRowDataList().Select(x => x as SwappingRowData).ToList();

            var elementsFromTheCurrentDiscipline = allElements.Where(x => x.DisciplinesWhereApplies.Contains(BackGroundLayer.DisciplinesToUse.First()));

            var elementsToLoad = elementsFromTheCurrentDiscipline.Where(x => x.PreviousFamilyName == null && x.ContentType == Enums.ContentType.ExternalFamily);

            var elementsToSwap = elementsFromTheCurrentDiscipline.Where(x => x.PreviousFamilyName != null && x.ContentType == Enums.ContentType.ExternalFamily);

            LoadElementsInFile(elementsToLoad);
            SwapElementsInFile(elementsToSwap);
            FamilyTypeReplacer.RunFamilyTypeReplacer(BackGroundLayer.CurrentDoc);
        }

        private void PurgeAnnotationFamiliesNotUsed()
        {
            var annotationSystemFamilies = FamilyTypeReplacer.GetTypesReferencingAnnotationSymbols(BackGroundLayer.CurrentDoc);

            //The anno fams that are referenced by any element in the project
            var allReferencedAnnotationFamilies = annotationSystemFamilies.Select(x => x.Refs).ToList().SelectMany(x=>x).Select(x=>x.Symbol);

            //The annotation families that are instantiated free in the project
            var allInstantiatedAnnotationFamilies = new FilteredElementCollector(BackGroundLayer.CurrentDoc)
                    .OfClass(typeof(FamilyInstance))
                    .WhereElementIsNotElementType()
                    .Cast<FamilyInstance>()
                    .Where(x => x.Category != null && x.Category.CategoryType == CategoryType.Annotation)
                    .ToList()
                    .Select(x => x.Symbol.Family)
                    .ToList();

            //get all annotation families in the project
            var allAnnotationFamiliesInProject = new FilteredElementCollector(BackGroundLayer.CurrentDoc)
                    .OfClass(typeof(Family)).Cast<Family>()
                    .Where(x =>x.FamilyCategory.CategoryType == CategoryType.Annotation)
                    .ToList();

            var allFamilySymbolNotReferenced = allAnnotationFamiliesInProject
                .Where(fam => !allReferencedAnnotationFamilies.Any(refFam => refFam.Family.Name == fam.Name))
                .Where(fam => !allInstantiatedAnnotationFamilies.Any(instFam => instFam.Name == fam.Name))
                .ToList();

            using (Transaction t = new Transaction(BackGroundLayer.CurrentDoc, "Purging annotation families"))
            {
                t.Start();

                foreach (var item in allFamilySymbolNotReferenced)
                {
                    try
                    {
                        string name = item.Name;
                        BackGroundLayer.CurrentDoc.Delete(item.Id);
                        BackGroundLayer.Logger.Info(string.Format("Family {0} deleted", name));
                    }
                    catch (Exception)
                    {
                        string message = string.Format("Could not delete family: {0}", item.Name);
                        Debug.WriteLine(message);
                        BackGroundLayer.Logger.Warn(message);
                    }
                }
                
                t.Commit();
            }
            BackGroundLayer.Logger.Info("Finished purge on annotation families not used");
        }

        private void LoadElementsInFile(IEnumerable<SwappingRowData> elementsToLoad)
        {
            BackGroundLayer.Logger.Info(string.Format("Started loading {0} families", elementsToLoad.Count()));

            AlwaysLoadFamilyOptions loadOptions = new AlwaysLoadFamilyOptions();

            IEnumerable<string> files = Directory.EnumerateFiles(
                    BackGroundLayer.ContentFolder,
                    "*.rfa",
                    SearchOption.AllDirectories);

            int elementsLoaded = 0;

            foreach (SwappingRowData item in elementsToLoad)
            {
                string message = "";

                try
                {
                    if (files.Any(f => Path.GetFileNameWithoutExtension(f).Equals(item.NewFamilyName, StringComparison.OrdinalIgnoreCase)))
                    {
                        string familyPath = files.Where(f => Path.GetFileNameWithoutExtension(f).Equals(item.NewFamilyName, StringComparison.OrdinalIgnoreCase)).FirstOrDefault();

                        Family fam;

                        var familyExists = RevitGeometryHelpers.GetFamilyByName(item.NewFamilyName);

                        Document famDoc = BackGroundLayer.CurrentDoc.Application.OpenDocumentFile(familyPath);

                        if (familyExists != null)
                        {
                            //Activate the types
                            using (Transaction t = new Transaction(BackGroundLayer.CurrentDoc, "Activate types"))
                            {
                                t.Start();
                                foreach (var fsId in familyExists.GetFamilySymbolIds())
                                {
                                    var fs = BackGroundLayer.CurrentDoc.GetElement(fsId) as FamilySymbol;
                                    if (fs != null && !fs.IsActive) fs.Activate();
                                }
                                t.Commit();
                            }

                            if (famDoc.IsFamilyDocument)
                            {
                                Family loaded = null;

                                try
                                {
                                    loaded = famDoc.LoadFamily(BackGroundLayer.CurrentDoc, loadOptions);
                                }
                                catch (Exception)
                                {
                                    message = "family: " + item.NewFamilyName + " NOT loaded correctly, the previous version will remain";
                                    BackGroundLayer.Logger.Warn(message);
                                    continue;
                                }

                                if (loaded != null)
                                {
                                    message = "family: " + loaded.Name + " reloaded correctly, replaces the existing version";
                                    BackGroundLayer.Logger.Info(message);
                                    elementsLoaded++;
                                }

                                else
                                {
                                    message = "family: " + item.NewFamilyName + " NOT loaded correctly, the previous version will remain";
                                    BackGroundLayer.Logger.Warn(message);
                                }
                            }
                        }
                        else
                        {
                            //If the family does not exist, load it
                            var loaded = famDoc.LoadFamily(BackGroundLayer.CurrentDoc, loadOptions);
                            if (loaded!=null)
                            {
                                message = "new family: " + loaded.Name + " loaded correctly";
                                BackGroundLayer.Logger.Info(message);
                                elementsLoaded++;
                            }
                            else
                            {
                                string s = string.Format("New family: {0} NOT loaded correctly", item.NewFamilyName);
                                message = s;
                                BackGroundLayer.Logger.Warn(s);
                            }
                        }
                    }
                    else
                    {
                        message = string.Format("family: {0} NOT found in folder", item.NewFamilyName);
                        BackGroundLayer.Logger.Warn(message);
                    }
                }
                catch (Exception)
                {
                    message = string.Format("family: {0} NOT loaded correctly", item.GetName());
                    BackGroundLayer.Logger.Warn(message);
                }

                Debug.WriteLine(message);

            }

            BackGroundLayer.Logger.Info(string.Format("Acomplished loading {0} families out of {1}", elementsLoaded, elementsToLoad.Count()));
        }
        private void SwapElementsInFile(IEnumerable<SwappingRowData> elementsToSwap)
        {
            using (Transaction t = new Transaction(BackGroundLayer.CurrentDoc, "Swapping names"))
            {
                t.Start();

                var grouped = elementsToSwap.GroupBy(x => x.PreviousFamilyName);

                foreach (var item in grouped)
                {
                    Family fam = RevitGeometryHelpers.GetFamilyByName(item.Key);

                    if (fam != null)
                    {
                        try
                        {
                            fam.Name = item.First().NewFamilyName;

                            var familySymbolsOnThisFam = GetFamilyTypes(fam, BackGroundLayer.CurrentDoc);
                            foreach (var fs in familySymbolsOnThisFam)
                            {
                                foreach (var itemInGroup in item)
                                {
                                    if (itemInGroup.PreviousTypeName != null && itemInGroup.PreviousTypeName != "" && itemInGroup.PreviousTypeName == fs.Name)
                                    {
                                        try
                                        {
                                            fs.Name = itemInGroup.NewTypeName;
                                        }
                                        catch (Exception)
                                        {
                                            int b = 0;
                                        }
                                    }
                                }
                            }
                        }
                        catch (Exception e) {}
                    }
                }
                t.Commit();
            }
        }

        IList<FamilySymbol> GetFamilyTypes(Family family, Document doc)
        {
            return family
                .GetFamilySymbolIds()
                .Select(id => doc.GetElement(id))
                .OfType<FamilySymbol>()
                .ToList();
        }
    }
}
