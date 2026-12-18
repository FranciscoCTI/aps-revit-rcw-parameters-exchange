using Autodesk.Revit.DB;
using System;
using System.Linq;
using static GHD_RevitTemplateAutomation.Helpers.Enums;

namespace GHD_RevitTemplateAutomation.RevitShared.Models.Detective
{
    public class CheckResults
    {
        PowerBIData Data;

        public bool RevitLinksCheck { get; set; }
        public bool AreThereElementsBeingMonitored { get; set; }
        public bool ThereAreNoMissingWorksets { get; set; }
        public bool AllSheetViewsAreOnSheets { get; set; }
        public bool ThereAreNoWorkViewsOnSheets { get; set; }
        public bool AreWorksetsCompliantWithStandard { get; set; }
        public bool BPBCoordinatesAreSet { get; set; }
        public bool SurveyCoordinatesAreSet { get; set; }
        public bool HasNoErrorsOrWarnings { get; set; }
        public bool HasNoInPlaceFamilies { get; set; }
        public bool LevelsComplyWithStandard { get; set; }
        public bool PointCloudsAreInTheCorrectWS { get; set; }
        public bool ProjectNameIsConsistent { get; set; }
        public bool ProjectNumberIsConsistent { get; set; }

        //Architecture specific
        public bool AreTextNotesTypesCompliant { get; set; }
        public bool AreDimensionsTypesCompliant { get; set; }

        public bool IsTheAnnotationContentLoaded { get; set; }

        public bool AreLinePatternsCompliant { get; set; }

        public bool AreLineStylesCompliant { get; set; }

        public bool AreFillRegionTypesCompliant { get; set; }

        public bool AreFillPatternsTypesCompliant { get; set; }

        public bool ImagesCheckResult { get; set; }
        public bool SkpCheckResult { get; set; }

        public bool IsViewBrowserOrganizationCompliant { get; set; }
        public bool IsSheetBrowserOrganizationCompliant { get; set; }
        public bool IsScheduleBrowserOrganizationCompliant { get; set; }

        public bool HasNoMirroredElements { get; set; }

        public bool HasNoDuplicatedElements { get; set; }

        public bool AllGenericModelsAreCompliant { get; set; }

        public bool DWGPass { get; set; }
        public bool AreModelGroupsCompliant { get; set; }
        public bool AreDetailGroupsCompliant { get; set; }
        public bool FamiliesNotTooComplex { get; internal set; }
        public bool ObjectStlyesCheckResult { get; internal set; }
        public double PercentajeOfViewsUsingTemplate { get; internal set; }
        public bool GridsComplyWithStandard { get; internal set; }


        public CheckResults()
        { 
        
        }
    }
}