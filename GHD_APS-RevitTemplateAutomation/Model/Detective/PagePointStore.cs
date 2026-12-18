using Autodesk.Revit.DB;
using GHD_RevitTemplateAutomation.Helpers;
using GHD_RevitTemplateAutomation.RevitShared.Helpers;
using System;
using System.Collections.Generic;
using System.Text;
using static GHD_RevitTemplateAutomation.Helpers.Enums;
using System.Linq;

namespace GHD_RevitTemplateAutomation.RevitShared.Models.Detective
{
    public class PagePointStore
    {
        private PowerBIData PBD;

        public PagePointStore(PowerBIData powerBIData)
        {
            PBD = powerBIData;
        }

        public List<PagePointEntry> PagePointEntries { get; set; } = new List<PagePointEntry>();

        public void CreateSet(Enums.GHDDiscipline dic)
        {
            PagePointEntries.Add(new PagePointEntry(dic, Enums.PageType.Home));
            PagePointEntries.Add(new PagePointEntry(dic, Enums.PageType.Style_TextStyles));
            PagePointEntries.Add(new PagePointEntry(dic, Enums.PageType.Style_DimensionStyles));
            PagePointEntries.Add(new PagePointEntry(dic, Enums.PageType.Style_LinePatterns));
            PagePointEntries.Add(new PagePointEntry(dic, Enums.PageType.Style_LineStyles));
            PagePointEntries.Add(new PagePointEntry(dic, Enums.PageType.Style_FillRegions));
            PagePointEntries.Add(new PagePointEntry(dic, Enums.PageType.Style_FillPatterns));
            PagePointEntries.Add(new PagePointEntry(dic, Enums.PageType.Style_ObjectStyles));
            PagePointEntries.Add(new PagePointEntry(dic, Enums.PageType.LinkedElements));
            PagePointEntries.Add(new PagePointEntry(dic, Enums.PageType.Worksets));
            PagePointEntries.Add(new PagePointEntry(dic, Enums.PageType.Views));
            PagePointEntries.Add(new PagePointEntry(dic, Enums.PageType.Families_HealthCheck));
            PagePointEntries.Add(new PagePointEntry(dic, Enums.PageType.Rooms));
            PagePointEntries.Add(new PagePointEntry(dic, Enums.PageType.Datum));
            PagePointEntries.Add(new PagePointEntry(dic, Enums.PageType.Warnings));

            FillPointStoreInfo();
        }

        private void FillPointStoreInfo()
        {
            foreach (var item in PagePointEntries)
            {
                switch (item.PageType)
                {
                    case PageType.AuditView:
                        break;
                    case PageType.Home:
                        break;
                    case PageType.Style_TextStyles:
                        item.NonCompliant += PBD.NotCompliantTextTypes.Count + PBD.MissingTextTypes.Count;
                        item.Compliant = PBD.CompliantTextTypes.Count;
                        break;
                    case PageType.Style_DimensionStyles:
                        item.NonCompliant += PBD.NotCompliantDimensionStyles.Count + PBD.MissingDimensionStyles.Count;
                        item.Compliant = PBD.CompliantDimensionTypes.Count;
                        break;
                    case PageType.Style_LinePatterns:
                        item.NonCompliant += PBD.NotCompliantLinePatterns.Count + PBD.MissingLinePatterns.Count;
                        item.Compliant = PBD.CompliantLinePatterns.Count;
                        break;
                    case PageType.Style_LineStyles:
                        item.NonCompliant += PBD.NotCompliantLineStyle.Count + PBD.MissingLineStyles.Count;
                        item.Compliant = PBD.CompliantLineStyles.Count;
                        break;
                    case PageType.Style_FillRegions:
                        item.NonCompliant = PBD.NonCompliantFilledRegionTypes.Count + PBD.MissingFilledRegionTypes.Count;
                        item.Compliant = PBD.CompliantFilledRegionTypes.Count;
                        break;
                    case PageType.Style_FillPatterns:
                        item.NonCompliant = PBD.NonCompliantFillPatternTypes.Count + PBD.MissingFillPatternTypes.Count;
                        item.Compliant = PBD.CompliantFillPatternTypes.Count;
                        break;
                    case PageType.Style_ObjectStyles:
                        item.NonCompliant = PBD.NonCompliantObjectStyles.Count + PBD.MissingObjectStyles.Count;
                        item.Compliant = PBD.CompliantObjectStyles.Count;
                        break;
                    case PageType.LinkedElements:
                        CheckLinkedElementValues(item);
                        break;
                    case PageType.Worksets:
                        item.NonCompliant += PBD.NonCompliantWorksets.Count + PBD.MissingWorksets.Count;
                        item.Compliant += PBD.CompliantWorksets.Count;
                        break;
                    case PageType.Views:
                        item.NonCompliant += PBD.SheetViewsNotOnSheets.Count + PBD.WorkViewsOnSheets.Count;
                        break;
                    case PageType.Families_HealthCheck:
                        item.NonCompliant += PBD.NotLoadedContent.Count +
                                             PBD.NotCompliantContent.Count + PBD.NotCompliantSystemTypes.Count;
                        item.Compliant += PBD.LoadedContent.Count +
                                            PBD.CompliantContent.Count +
                                            PBD.CompliantSystemTypes.Count;
                        break;
                    case PageType.Datum:
                        item.NonCompliant += PBD.NotCompliantLevelInstances.Count + PBD.MissingLevelInstances.Count;
                        item.NonCompliant += PBD.NotCompliantGridInstances.Count + PBD.MissingGridInstances.Count;

                        item.Compliant += PBD.CompliantLevelInstances.Count;
                        item.Compliant += PBD.CompliantGridInstances.Count;
                        break;
                    case PageType.Rooms:
                        break;
                    case PageType.Warnings:
                        item.NonCompliant += PBD.Warnings.Count;
                        break;
                    case PageType.None:
                        break;
                    default:
                        break;
                }
            }
        }

        private void CheckLinkedElementValues(PagePointEntry item)
        {
            var cr = BackGroundLayer.CurrentCheckResults;

            Workset linksWs = DetectiveHelpers.GetWorksets().FirstOrDefault(x => x.Name.Contains("Links - Revit"));

            //Revit links
            foreach (var link in PBD.LinkedModels)
            {
                if (linksWs != null &&
                    link.Path.Contains("urn") &&
                    link.Workset == linksWs.Id
                    && link.IsPinned)
                {
                    //Is cloud file and on the correct ws
                    item.Compliant += 1;
                }
                else
                {
                    item.NonCompliant += 1;
                }
            }

            //DWG links
            Workset dwgWorkset = DetectiveHelpers.GetWorksets().FirstOrDefault(x => x.Name.Contains("CAD"));

            foreach (var dwg in PBD.LinkedCADFiles)
            {
                if (dwgWorkset != null &&
                    dwg.Path != "" &&
                    dwg.WorkSetId == dwgWorkset.Id &&
                    dwg.IsPinned)
                {
                    item.Compliant += 1;
                }
                else
                {
                    item.NonCompliant += 1;
                }
            }

            Workset skpws = DetectiveHelpers.GetWorksets().FirstOrDefault(x => x.Name.Contains("Links - SKP"));
            foreach (var link in PBD.SkpElements)
            {
                if (skpws != null &&
                    link.WorksetId == skpws.Id &&
                    link.IsCloud &&
                    link.IsPinned
                    )
                {
                    item.Compliant += 1;
                }
                else
                {
                    item.NonCompliant += 1;
                }
            }

            //images
            foreach (var image in PBD.Images)
            {
                if (image.IsLink && image.IsLoaded && image.Weight < 15)
                {
                    item.Compliant += 1;
                }
                else
                {
                    item.NonCompliant += 1;
                }
            }

            var pointCloudWSID = DetectiveHelpers.GetWorksets().Where(x => x.Name.ToUpper().Contains("OINTCLOUD")).FirstOrDefault()?.Id;

            foreach (var pc in PBD.PointClouds)
            {
                if (pc.inst.WorksetId == pointCloudWSID)
                {
                    item.Compliant += 1;
                }
                else
                {
                    item.NonCompliant += 1;
                }
            }

        }
    }
}
