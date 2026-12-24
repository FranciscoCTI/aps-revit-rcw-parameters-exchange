using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Mechanical;
using GHD_RevitTemplateAutomation.RevitShared.Helpers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace GHD_RevitTemplateAutomation.RevitShared.Models.Detective
{
    public class CheckAnalizer
    {
        internal bool DwgCheckResult(List<CadFileInfo> linkedCADFiles)
        {
            bool numberOfCADFilesPass = linkedCADFiles.Count < 6;
            bool dwgAreAlllinked = linkedCADFiles.All(cad => cad.IsLink);

            Workset dwgWorkset = DetectiveHelpers.GetWorksets().FirstOrDefault(x => x.Name.Contains("CAD"));

            if(linkedCADFiles.Count == 0)
            {
                return true;
            }

            if (dwgWorkset == null)
            {
                return false;
            }

            bool dwgAreAllOnCorrectWS = linkedCADFiles.All(cad => cad.WorkSetId == dwgWorkset.Id);

            bool dwgAreAllPinned = linkedCADFiles.All(cad => cad.IsPinned);

            return numberOfCADFilesPass &&
                dwgAreAlllinked &&
                dwgAreAllOnCorrectWS &&
                dwgAreAllPinned;
        }

        internal bool ImagesCheckResult(List<ImageInformation> images)
        {
            bool numberOfImagesPass = images.Count < 10;

            bool totalSizePass = GetTotalImageSize(images);

            bool individualImageTooLargePass = images.All(img => img.Weight < 15);

            return numberOfImagesPass && totalSizePass && individualImageTooLargePass;

        }
        internal bool RevitLinksCheckResults(List<RevitModelData> linkedModels)
        {
            if (linkedModels.Count == 0)
            {
                return true;
            }

            bool modelsAreAllOverlay = linkedModels.All(m => m.IsOverlay);

            Workset revitLinksWorkset = DetectiveHelpers.GetWorksets().FirstOrDefault(x => x.Name.Contains("Links - Revit"));

            if (revitLinksWorkset == null && BackGroundLayer.CurrentDoc.IsWorkshared)
            {
                return false;
            }

            var linkedModelsNoPointCloud = linkedModels.Where(x => !x.Name.Contains("oint") && !x.Name.Contains("loud"));

            bool modelsAreAllOnCorrectWS = false;

            if (linkedModelsNoPointCloud!= null && revitLinksWorkset != null)
            {
                modelsAreAllOnCorrectWS = linkedModelsNoPointCloud.All(m => m.Workset.IntegerValue == revitLinksWorkset.Id.IntegerValue);
            }

            bool modelsAreAllPinned = linkedModels.All(m => m.IsPinned);

            return modelsAreAllOverlay && modelsAreAllOnCorrectWS && modelsAreAllPinned;
        }

        private bool GetTotalImageSize(List<ImageInformation> images)
        {
            double sizeInMB = 0;

            foreach (var image in images)
            {
                sizeInMB += image.Weight;
            }

            return sizeInMB < 100;
        }

        public bool SkpCheckResult(List<SkpInformation> list)
        {
            if (list.Count == 0)
            {
                return true;
            }

            Workset SKPWs = DetectiveHelpers.GetWorksets().FirstOrDefault(x => x.Name.Contains("Links - SKP"));

            if (SKPWs == null)
            {
                return false;
            }

            bool elementInCorrectWS = list.All(x => x.WorksetId == SKPWs.Id);

            bool elementsPinned = list.All(x => x.IsPinned);


            return elementInCorrectWS && elementsPinned;
        }

        public bool FamsNotTooComplexCheckResult(List<ExternalFamilyData> list)
        {
            bool famsTooComplex = list.Any(x => x.Complexity > BackGroundLayer.ACCEPTED_COMPLEXITY_IN_FAMILIES);
            return !famsTooComplex;

        }
    }
}