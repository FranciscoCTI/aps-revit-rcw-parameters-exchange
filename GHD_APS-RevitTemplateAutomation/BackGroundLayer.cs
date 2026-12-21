using Autodesk.Revit.DB;
// Removed Autodesk.Revit.UI for Design Automation compatibility
using GHD_RevitTemplateAutomation.EventHandlers;
using GHD_RevitTemplateAutomation.Helpers;
using GHD_RevitTemplateAutomation.Models;
using GHD_RevitTemplateAutomation.RevitShared.Models;
using GHD_RevitTemplateAutomation.RevitShared.Models.Detective;
using System;
using System.Collections.Generic;
using static GHD_RevitTemplateAutomation.Helpers.Enums;
using UnitSystem = GHD_RevitTemplateAutomation.Helpers.Enums.UnitSystem;

namespace GHD_RevitTemplateAutomation
{
    public static class BackGroundLayer
    {
        #region Propiedades
        //public static RevitHandler EH_HandleStuff { get; set; }
        public static Document CurrentDoc { get; set; }

        // UIDoc moved to DesktopUIContext.UIDoc to keep BackGroundLayer headless-safe for APS Design Automation
        public static View CurrentView { get; set; }

        public static PowerBIData CurrentPBIData { get; set; }
        public static CheckResults CurrentCheckResults { get; set; }
        public static CheckAnalizer CheckAnalizer { get; internal set; }
        public static string ContentFolder { get; set; }

        public static string OutputFolder { get; set; }

        public static bool ToggleContent { get; set; } = true;
        public static bool ToggleArrowHeads { get; set; } = true;
        public static bool ToggleTexts { get; set; } = true;
        public static bool ToggleLinePatterns { get; set; } = true;
        public static bool ToggleLineStyles { get; set; } = true;
        public static bool ToggleDimensions { get; set; } = true;
        public static bool ToggleViewports { get; set; } = true;
        public static bool TogglePublishSets { get; set; } = true;
        public static bool TogglePrintSettings { get; set; } = true;
        public static bool ToggleGrids { get; set; } = true;
        public static bool ToggleLevels { get; set; } = true;
        public static bool ToggleViews { get; set; } = true;

        public static bool ToggleWorksets { get; set; } = true;

        public static bool ToggleFillPatterns { get; set; } = true;
        public static bool ToggleFillRegions { get; set; } = true;

        public static bool ToggleDetectiveMode { get; set; } = false;

        public static FileLogger? Logger { get; set; }

        public static List<string> AnnotationCategories = new List<string>()
        {
            "Grid Heads",
            "Level Heads",
            "Spot Elevation Symbols",
            "Generic Annotations",
            "Area Tags",
            "Keynote Tags",
            "Material Tags",
            "Room Tags",
            "Property Line Segment Tags",
            "Revision Cloud Tags",
            "Room Tags",
            "Stair Landing Tags",
            "Stair Run Tags",
            "Stair Support Tags",
            "Stair Tags",
            "Structural Beam System Tags",
            "Structural Framing Tags",
            "View Reference",
            "Section Marks",
            "Callout Heads",
            "Elevation Marks",
            "View Titles"
        };

        public static UnitSystem UnitSystemOfThisFile { get; set; }

        //checks
        public static bool ContentRunned = false;
        public static bool ArrowHeadsRunned = false;
        public static bool TextsRunned = false;
        public static bool LinePatternsRunned = false;
        public static bool LineStylesRunned = false;
        public static bool DimensionsRunned = false;
        public static bool ViewportsRunned = false;
        public static bool PublishSetsRunned = false;
        public static bool GridsRunned = false;
        public static bool LevelsRunned = false;
        public static bool ViewsRunned = false;
        public static bool WorksetsRunned = false;
        public static bool FillPatternsRunned = false;
        public static bool FillRegionsRunned = false;

        public static List<GHDDiscipline> DisciplinesToUse { get; set; }
        public static int NumberOfLevelsToUse { get; set; }

        public static List<ElementType> ValidTickMarks { get; set; }

        public const int ACCEPTED_COMPLEXITY_IN_FAMILIES = 25;

        #region For ACC
        public static string AccClientId { get; internal set; }
        public static string AccClientSecret { get; internal set; }
        public static string AccHubId { get; internal set; }
        public static DisciplineSelector DisciplineSelector { get; internal set; }
        #endregion

        public static string RevitVersion { get; internal set; }

        public static string TemplateCorrectExcelFile { get; internal set; }

        public static string CurrentProjectExcelFile { get; internal set; }
        public static string ProjectName { get; internal set; }

        public static bool PrintSettingsRunned { get; internal set; }

        internal static PowerBIDataRecord PowerBIDataRecord = new PowerBIDataRecord();

        internal static void ResetMarkers()
        {
            ContentRunned = false;
            ArrowHeadsRunned = false;
            LinePatternsRunned = false;
            LineStylesRunned = false;
            TextsRunned = false;
            DimensionsRunned = false;
            ViewportsRunned = false;
            PublishSetsRunned = false;
            GridsRunned = false;
            LevelsRunned = false;
            ViewsRunned = false;
            WorksetsRunned = false;
            FillPatternsRunned = false;
            FillRegionsRunned = false;
        }

        internal static bool GetUnitSystem()
        {
            Units un = CurrentDoc.GetUnits();
            FormatOptions lengthFormat = un.GetFormatOptions(SpecTypeId.Length);
            ForgeTypeId unitTypeId = lengthFormat.GetUnitTypeId();

            bool isMetric =
            unitTypeId == UnitTypeId.Millimeters ||
            unitTypeId == UnitTypeId.Centimeters ||
            unitTypeId == UnitTypeId.Meters;

            bool isImperial =
                unitTypeId == UnitTypeId.Feet ||
                unitTypeId == UnitTypeId.FeetFractionalInches ||
                unitTypeId == UnitTypeId.Inches;

            UnitSystemOfThisFile = isMetric ? UnitSystem.MET : UnitSystem.IMP;

            ProjectInfo projectInfo = CurrentDoc.ProjectInformation;
            Parameter param = projectInfo.LookupParameter("GHD Project Units");

            if (param != null && param.AsString() != null)
            {
                string value = param.AsString();
                UnitSystem enumValue = UnitSystem.None;

                if (value != null && value != "" && value.ToUpper().Contains("MET"))
                {
                    enumValue = UnitSystem.MET;
                }
                else if (value != null && value != "" && value.ToUpper().Contains("IMP"))
                {
                    enumValue = UnitSystem.IMP;
                }

                if (enumValue == UnitSystem.None || enumValue != UnitSystemOfThisFile)
                {
                    return false; // Mismatch between the unit system in the project and the "GHD Project Units" parameter
                }
            }

            return true;
        }

        public static ForgeTypeId GetCorrectUnitTypeBasedOnFile(RevitSetting setting = Enums.RevitSetting.Default)
        {
            var resultingUnit = UnitSystemOfThisFile == UnitSystem.MET ? UnitTypeId.Millimeters : UnitTypeId.Inches;

            if (setting == RevitSetting.Levels)
            {
                resultingUnit = UnitSystemOfThisFile == UnitSystem.MET ? UnitTypeId.Meters : UnitTypeId.Feet;
            }

            if (setting == RevitSetting.Grids)
            {
                resultingUnit = UnitSystemOfThisFile == UnitSystem.MET ? UnitTypeId.Millimeters : UnitTypeId.Feet;
            }

            return resultingUnit;
        }

        #endregion
    }
}
