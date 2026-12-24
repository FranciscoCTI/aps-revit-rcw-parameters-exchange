using Autodesk.Revit.DB;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.RegularExpressions;

namespace GHD_RevitTemplateAutomation.RevitShared.Helpers
{
    public static class FamilyTypeReplacer
    {

        public static string RunFamilyTypeReplacer(Document doc)
        {
            //Before running this, remap the types with post-fix to the correctly named family types
            RemapPostFixSystemTypeSymbolReferences();
            
            // 1) Collect all loadable Door families (exclude system / in-place)
            var allFamilies = new FilteredElementCollector(doc)
                .OfClass(typeof(Family))
                .Cast<Family>()
                .Where(f => f.FamilyCategory != null
                            && !f.IsInPlace)
                .ToList();

            if (!allFamilies.Any())
                return "No loadable families found.";

            // 2) Group by base name (strip trailing numbers and spaces)
            var groups = allFamilies
                .GroupBy(f => BaseName(f.Name))
                .ToDictionary(g => g.Key, g => g.ToList()).Where(x=>x.Value.Count>1);

            int totalGroups = groups.ToList().Count();
            int totalFamilies = allFamilies.Count;

            var log = new List<string>();
            log.Add($"Found {totalFamilies} loadable families in {totalGroups} base-name groups.");
            log.Add("");

            using (var tg = new TransactionGroup(doc, "Replace Duplicate Families"))
            {
                tg.Start();

                foreach (var kvp in groups)
                {
                    string baseName = kvp.Key;
                    List<Family> groupFamilies = kvp.Value;

                    if (groupFamilies.Count <= 1)
                        continue; // nothing to deduplicate

                    // 3) Choose keeper: first prefer exact baseName match, else family with most instances
                    Family keeper = ChooseKeeper(doc, baseName, groupFamilies);

                    var keeperSymbols = GetSymbols(doc, keeper).ToList();
                    if (keeperSymbols.Count == 0)
                    {
                        log.Add($"[WARN] Keeper family '{keeper.Name}' has no types. Skipping group '{baseName}'.");
                        continue;
                    }

                    var keeperPlacement = SafePlacement(keeper);

                    log.Add($"Group '{baseName}': keeping '{keeper.Name}' (placement={keeperPlacement}).");

                    // 4) For each duplicate, swap instances and delete family if possible
                    foreach (var dup in groupFamilies.Where(f => f.Id != keeper.Id))
                    {
                        var dupPlacement = SafePlacement(dup);

                        // Placement compatibility check
                        if (!IsPlacementCompatible(keeperPlacement, dupPlacement))
                        {
                            log.Add($"  - [SKIP] '{dup.Name}' (placement={dupPlacement}) not compatible with keeper '{keeper.Name}' (placement={keeperPlacement}).");
                            continue;
                        }

                        // Collect duplicate family instances
                        var dupInstances = new FilteredElementCollector(doc)
                            .OfClass(typeof(FamilyInstance))
                            .Cast<FamilyInstance>()
                            .Where(fi => fi.Symbol != null && fi.Symbol.Family.Id == dup.Id)
                            .ToList();

                        if (dupInstances.Count == 0)
                        {
                            // No instances: we can try to delete the family outright
                            TryDeleteFamily(doc, dup, log, "  -");
                            continue;
                        }

                        // Activate all keeper symbols to be safe
                        using (var t = new Transaction(doc, $"Activate keeper symbols '{keeper.Name}'"))
                        {
                            t.Start();
                            foreach (var sym in keeperSymbols)
                            {
                                if (!sym.IsActive)
                                {
                                    sym.Activate();
                                }
                            }
                            doc.Regenerate();
                            t.Commit();
                        }

                        // Build a quick lookup of keeper symbols by name for better matching
                        var keeperByName = keeperSymbols.ToDictionary(s => s.Name, s => s);

                        int swapped = 0;
                        int failed = 0;

                        using (var t = new Transaction(doc, $"Swap instances from '{dup.Name}' to '{keeper.Name}'"))
                        {
                            t.Start();

                            // Pre-select a default symbol in case same-name type does not exist
                            FamilySymbol defaultKeeper = keeperSymbols.FirstOrDefault();

                            foreach (var inst in dupInstances)
                            {
                                try
                                {
                                    // Prefer same type name in keeper if exists; else fallback
                                    FamilySymbol targetSym;
                                    if (!keeperByName.TryGetValue(inst.Symbol.Name, out targetSym))
                                    {
                                        targetSym = defaultKeeper;
                                    }

                                    // As a last resort safety
                                    if (targetSym == null)
                                        throw new InvalidOperationException("No valid target symbol found in keeper family.");

                                    // Ensure compatibility by category (should be Doors already)
                                    if (targetSym.Family.FamilyCategoryId != inst.Symbol.Family.FamilyCategoryId)
                                        throw new InvalidOperationException("Category mismatch between symbols.");

                                    // Try the swap
                                    inst.Symbol = targetSym;
                                    swapped++;
                                }
                                catch
                                {
                                    failed++;
                                }
                            }

                            t.Commit();
                        }

                        log.Add($"  - Replaced instances of '{dup.Name}': success={swapped}, failed={failed}");

                        // If all instances swapped successfully, try to delete the duplicate family
                        if (swapped > 0 && dupInstances.Count == swapped)
                        {
                            TryDeleteFamily(doc, dup, log, "  -");
                        }
                        else
                        {
                            log.Add($"  - [INFO] '{dup.Name}' not deleted (some instances remain or swaps failed).");
                        }
                    }

                    log.Add("");
                }

                tg.Assimilate();
            }

            log.Add("Done. Review warnings above for any families that could not be swapped due to hosting/placement incompatibility or other constraints.");
            return string.Join(Environment.NewLine, log);
          
        }

        private static void RemapPostFixSystemTypeSymbolReferences()
        {
            //Get all the annotation system families in the document
            var GetAnnotationSystemFamilies = GetTypesReferencingAnnotationSymbols(BackGroundLayer.CurrentDoc);

            foreach (TypeAnnoSymbolReference item in GetAnnotationSystemFamilies)
            {
                item.ReplaceReppeated();
            }
        }

        private static string BaseName(string name)
        {
            // Trim trailing spaces and digits: "Door 1" -> "Door", "Door1" -> "Door"
            string n = name.Trim();
            n = Regex.Replace(n, @"\s*\d+$", "", RegexOptions.CultureInvariant);
            return n;
        }

        private static Family ChooseKeeper(Document doc, string baseName, List<Family> families)
        {
            // 1) Prefer the family whose name equals the base name (exact)
            var exact = families.FirstOrDefault(f => string.Equals(f.Name, baseName, StringComparison.InvariantCultureIgnoreCase));
            if (exact != null) return exact;

            // 2) Else prefer the one with most instances in the model
            Family best = null;
            int bestCount = -1;
            foreach (var f in families)
            {
                int count = new FilteredElementCollector(doc)
                    .OfClass(typeof(FamilyInstance))
                    .OfCategory(BuiltInCategory.OST_Furniture)
                    .Cast<FamilyInstance>()
                    .Count(fi => fi.Symbol != null && fi.Symbol.Family.Id == f.Id);

                if (count > bestCount)
                {
                    best = f;
                    bestCount = count;
                }
            }
            return best ?? families.First();
        }

        private static IEnumerable<FamilySymbol> GetSymbols(Document doc, Family family)
        {
            var ids = family.GetFamilySymbolIds();
            foreach (var id in ids)
            {
                var fs = doc.GetElement(id) as FamilySymbol;
                if (fs != null) yield return fs;
            }
        }

        private static FamilyPlacementType SafePlacement(Family family)
        {
            try
            {
                return family.FamilyPlacementType;
            }
            catch
            {
                // Some families may throw if not applicable; default to Unknown
                return FamilyPlacementType.Invalid;
            }
        }

        private static bool IsPlacementCompatible(FamilyPlacementType keeper, FamilyPlacementType candidate)
        {
            // For Doors we typically want both to be WallBased (or both CurtainWallPanel, etc.)
            if (keeper == candidate) return true;

            // If in doubt, be conservative:
            // e.g., WallBased vs FaceBased are generally NOT compatible for swap.
            return false;
        }

        private static void TryDeleteFamily(Document doc, Family family, List<string> log, string indent = "")
        {
            try
            {
                using (var t = new Transaction(doc, $"Delete family '{family.Name}'"))
                {
                    t.Start();
                    string name = family.Name;

                    // Attempt delete; will fail if any instances remain
                    var res = doc.Delete(family.Id);

                    foreach (ElementId deletedId in res)
                    {
                        Element e = doc.GetElement(deletedId);
                    }

                    t.Commit();
                    log.Add($"{indent} Deleted family '{name}' (elements removed: {res?.Count ?? 0}).");
                }
            }
            catch
            {
                log.Add($"{indent} [INFO] Could not delete family '{family.Name}' (likely still in use).");
            }
        }

        public static List<FamilySymbol> GetAnnotationSystemFamilies() 
        {
            List<FamilySymbol> result = new List<FamilySymbol>();

            var col = GetTypesReferencingAnnotationSymbols(BackGroundLayer.CurrentDoc);



            return result;
        }

        public class TypeAnnoSymbolReference
        {
            public ElementType OwnerType { get; set; }
            public List<(Definition ParamDef, FamilySymbol Symbol)> Refs { get; set; } = new List<(Definition ParamDef, FamilySymbol Symbol)>();

            internal void ReplaceReppeated()
            {
                foreach (var parameterToReplace in Refs)
                {
                    //Get all the options for the annotation family
                    string symName = parameterToReplace.Symbol.Name;
                    string famName = parameterToReplace.Symbol.Family.Name;

                    string modifiedName = BaseName(famName);

                    if (famName != modifiedName)
                    {
                        //change for another type
                        var similarSymbols = new FilteredElementCollector(BackGroundLayer.CurrentDoc)
                            .OfClass(typeof(FamilySymbol))
                            .Cast<FamilySymbol>()
                            .Where(x => x.Family.FamilyCategory != null
                                        && x.Family.FamilyCategory.CategoryType == CategoryType.Annotation
                                        && x.Family.Name == modifiedName
                                        && x.Name == symName)
                            .ToList();

                        if (similarSymbols.Count > 0)
                        {
                            //Reassign parameter on that element
                            var correctSym = similarSymbols.First();
                            try
                            {
                                using (Transaction t = new Transaction(BackGroundLayer.CurrentDoc, "Reasigning symbol to annotation system type"))
                                {
                                    t.Start();
                                    OwnerType.LookupParameter(parameterToReplace.ParamDef.Name)?.Set(correctSym.Id);
                                    t.Commit();
                                }
                            }
                            catch (Exception)
                            {
                                Debug.WriteLine($"Could not reassign parameter {parameterToReplace.ParamDef.Name} on type {OwnerType.Name}");
                            }
                        }
                    }




                }
            }
        }

        public static IList<TypeAnnoSymbolReference> GetTypesReferencingAnnotationSymbols(Document doc)
        {
            var results = new List<TypeAnnoSymbolReference>();

            var allTypes = new FilteredElementCollector(doc)
                .OfClass(typeof(ElementType))
                .Cast<ElementType>();

            foreach (var t in allTypes)
            {
                var refsForType = new List<(Definition ParamDef, FamilySymbol Symbol)>();

                // Type parameters
                foreach (Parameter p in t.Parameters)
                {
                    if (p == null || p.StorageType != StorageType.ElementId) continue;

                    ElementId id = p.AsElementId();
                    if (id == ElementId.InvalidElementId) continue;

                    var e = doc.GetElement(id);
                    if (e is FamilySymbol fs)
                    {
                        var famCat = fs.Family?.FamilyCategory;
                        if (famCat != null && famCat.CategoryType == CategoryType.Annotation)
                        {
                            refsForType.Add((p.Definition, fs));
                        }
                    }
                }

                if (refsForType.Count > 0)
                {
                    results.Add(new TypeAnnoSymbolReference
                    {
                        OwnerType = t,
                        Refs = refsForType
                    });
                }
            }

            return results;
        }
    }
}
