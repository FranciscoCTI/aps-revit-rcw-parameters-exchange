using Autodesk.Revit.DB;
using GHD_RevitTemplateAutomation.RevitShared.Helpers;
using GHD_RevitTemplateAutomation.RevitShared.Interfaces;
using NPOI.SS.UserModel;
using System;
using System.Collections.Generic;
using System.Linq;
using Parameter = Autodesk.Revit.DB.Parameter;
using Enums =  GHD_RevitTemplateAutomation.Helpers.Enums;

namespace GHD_RevitTemplateAutomation.RevitShared.Models
{
    public class LevelInstanceRowData:IRowData
    {
        private IRow Row;
        private string Name;
        public string Description;
        public double InternalElevation;
        public double SurveyElevation;
        public bool IsStructural;
        public bool IsBuildingStory;
        public string WrongInput = "";

        public LevelInstanceRowData(IRow theRow)
        {
            Row = theRow;
            SetProperties();
        }

        public LevelInstanceRowData(Level level)
        {
        
            // Title / Name
            string name = level.Name;

            // Is Structural
            bool isStructural = false;

            Parameter structuralParam =
                level.get_Parameter(BuiltInParameter.LEVEL_IS_STRUCTURAL);

            if (structuralParam != null &&
                structuralParam.StorageType == StorageType.Integer)
            {
                isStructural = structuralParam.AsInteger() != 0;
            }


            // Is Building Story
            bool isBuildingStory = false;

            Parameter buildingStoryParam =
                level.get_Parameter(BuiltInParameter.LEVEL_IS_BUILDING_STORY);

            if (buildingStoryParam != null &&
                buildingStoryParam.StorageType == StorageType.Integer)
            {
                isBuildingStory = buildingStoryParam.AsInteger() != 0;
            }


            // Elevation
            // IMPORTANT: Revit returns internal units (feet)
            double internalElevation = UnitUtils.ConvertFromInternalUnits(level.Elevation, BackGroundLayer.GetCorrectUnitTypeBasedOnFile(Enums.RevitSetting.Levels));

            //Survey Elevation
            ProjectLocation projectLocation = BackGroundLayer.CurrentDoc.ActiveProjectLocation;
            XYZ internalPoint = new XYZ(0, 0, level.Elevation);
            XYZ surveyPoint = projectLocation
                .GetTotalTransform()
                .OfPoint(internalPoint);
            double surveyElevation = UnitUtils.ConvertFromInternalUnits(surveyPoint.Z, BackGroundLayer.GetCorrectUnitTypeBasedOnFile(Enums.RevitSetting.Levels));

            // Description
            string description = "";

            Parameter descriptionParam = level.GetParameters("GHD Level Description").FirstOrDefault();

            if (descriptionParam != null &&
                descriptionParam.StorageType == StorageType.String)
            {
                description = descriptionParam.AsString() ?? "";
            }

            // Do whatever you need with the values
            Name = name;
            IsStructural = isStructural;
            IsBuildingStory = isBuildingStory;
            InternalElevation = Math.Round(internalElevation,3);
            SurveyElevation = Math.Round(surveyElevation,3);
            Description = description;
        
        }

        public string GetName()
        {
            return Name;
        }

        public void SetProperties()
        {
            //Title
            var cellLevelName = Row.GetCell(1);
            string nameString = cellLevelName?.ToString() ?? "";
            Name = nameString;

            //IsStructural
            var cellIsStructural = Row.GetCell(2);
            string stringIsStructural = cellIsStructural?.ToString() ?? "";
            if (int.TryParse(stringIsStructural, out int valueInt))
            {
                IsStructural = valueInt == 0 ? false : true;
            }

            //IsBuildingStory
            var cellIsBuildingStory = Row.GetCell(3);
            string stringIsBuildingStory = cellIsBuildingStory?.ToString() ?? "";
            if (int.TryParse(stringIsBuildingStory, out valueInt))
            {
                IsBuildingStory = valueInt == 0 ? false : true;
            }

            //Internal Elevation
            var cellInternalElevation = Row.GetCell(4);
            double val = 0;
            ExcelHelpers.TryGetDouble(cellInternalElevation, out val);
            if (val != 0)
            { InternalElevation = Math.Round(val, 3); }

            //Survey Elevation
            var cellSurveyElevation = Row.GetCell(5);
            ExcelHelpers.TryGetDouble(cellSurveyElevation, out val);
            if (val != 0)
            { SurveyElevation = Math.Round(val,3); }

            //Description
            var cellDescription = Row.GetCell(6);
            string descriptionString = cellDescription?.ToString() ?? "";
            Description = descriptionString;



        }

        public static bool Equality(LevelInstanceRowData a, LevelInstanceRowData b)
        {
            bool name = a.Name == b.Name;
            bool description = a.Description == b.Description;
            bool internalElevation = Math.Abs(a.InternalElevation-b.InternalElevation)<0.001;
            bool surveyElevation = Math.Abs(a.SurveyElevation-b.SurveyElevation)<0.01;
            bool isStructural = a.IsStructural == b.IsStructural;
            bool isBuildingStory = a.IsBuildingStory == b.IsBuildingStory;

            if (name && description && internalElevation && surveyElevation && isStructural && isBuildingStory)
            {
                return true;
            }

            if (name)
            {
                a.SetWrongData(name, description, internalElevation, surveyElevation, isStructural, isBuildingStory);
            }

            return false;
        }

        private void SetWrongData(bool name, bool description, bool internalElevation, bool surveyElevation, bool isStructural, bool isBuildingStory)
        {
            WrongInput = "";

            Dictionary<string, bool> keyValuePairs = new Dictionary<string, bool>
            {
                { "Name", name },
                { "GHD Level Description", description },
                { "Internal Elevation", internalElevation },
                { "Survey Elevation", surveyElevation },
                { "Is Structural", isStructural },
                { "IsBuildingStory", isBuildingStory }
            };

            foreach (KeyValuePair<string, bool> item in keyValuePairs)
            {
                if (!item.Value)
                {
                    WrongInput += item.Key;
                    WrongInput += ", ";
                }
            }
        }


    }
}
