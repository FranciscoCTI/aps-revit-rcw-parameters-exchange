using Autodesk.Revit.DB;
using EnumsNET;
using GHD_RevitTemplateAutomation.RevitShared.Helpers;
using GHD_RevitTemplateAutomation.RevitShared.Interfaces;
using NPOI.POIFS.Properties;
using NPOI.SS.UserModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Media.Media3D;
using System.Xml.Linq;
using static GHD_RevitTemplateAutomation.Helpers.Enums;
using UnitSystem = GHD_RevitTemplateAutomation.Helpers.Enums.UnitSystem;

namespace GHD_RevitTemplateAutomation.RevitShared.Models
{
    public class ObjectStyleRowData : IRowData
    {
        private IRow Row;
        public string Subcategory;
        public string Parent;
        public UnitSystem UnitSystem;
        public ObjectStyleType ObjectStyleType;
        public RevitYear RevitYear;
        public int LineWeightProjection;
        public int LineWeightCut;
        public Color Color;
        public LinePatternElement LinePattern;
        public List<GHDDiscipline> Disciplines = new List<GHDDiscipline>();

        public string WrongInput { get; private set; } = "";

        public ObjectStyleRowData(IRow theRow)
        {
            Row = theRow;
            SetProperties();
        }

        public ObjectStyleRowData(Category objCat)
        {
            SetPropertiesBasedOnObjectStyleCat(objCat);
        }

        public string GetName()
        {
            if (Subcategory == "")
            {
                return Parent;
            }
            else 
            { 
                return Subcategory; 
            }
        }

        public void SetProperties()
        {
            //Unit system
            var cellUnitSystem = Row.GetCell(1);
            string textUnitSystem = cellUnitSystem?.ToString() ?? "";
            UnitSystem = textUnitSystem.ToLower() == "imp" ? UnitSystem.IMP : UnitSystem.MET;

            //Disciplines
            int column = 2;
            GHDDiscipline[] discArray = {
                GHDDiscipline.AR,
                GHDDiscipline.ST,
                GHDDiscipline.FI,
                GHDDiscipline.MH,
                GHDDiscipline.DM,
                GHDDiscipline.EE,
                GHDDiscipline.TT
            };

            while (column < 9)
            {
                var cell = Row.GetCell(column);
                if (cell == null || string.IsNullOrWhiteSpace(cell.ToString()))
                    break;
                string disciplineText = cell.ToString().Trim();

                GHDDiscipline discipline = discArray[column - 2];

                if (disciplineText.ToLower() == "1")
                {
                    Disciplines.Add(discipline);
                }

                column++;
            }

            //Year
            var cellYear = Row.GetCell(9);
            string stringYear = cellYear?.ToString() ?? "";

            if (stringYear != "")
            {
                var allYears = Enum.GetValues(typeof(RevitYear));
                foreach (var year in allYears)
                {
                    if (year.ToString().ToLower().Contains(stringYear))
                    {
                        RevitYear = (RevitYear)year;
                    }
                }
            }

            //Object Style Group
            var cellObjectStyleGroup = Row.GetCell(10);
            string textObjectStyleGroup = cellObjectStyleGroup?.ToString() ?? "";
            textObjectStyleGroup = textObjectStyleGroup.Replace(" ", "");

            if (textObjectStyleGroup != "")
            {
                var enumValue = Enum.Parse(typeof(ObjectStyleType), textObjectStyleGroup);
                ObjectStyleType = (ObjectStyleType)enumValue;
            }

            //Categories names
            var parentCategoryCell = Row.GetCell(11);
            Parent = parentCategoryCell?.ToString() ?? "";

            var subCategoryCell = Row.GetCell(12);
            Subcategory = subCategoryCell?.ToString() ?? "";

            //Line weights
            var cellLineWeightProjection = Row.GetCell(13);
            LineWeightProjection = cellLineWeightProjection != null && int.TryParse(cellLineWeightProjection.ToString(), out int lwProj) ? lwProj : 0;

            var cellLineWeightCut = Row.GetCell(14);
            LineWeightCut = cellLineWeightCut != null && int.TryParse(cellLineWeightCut.ToString(), out int lwCut) ? lwCut : 0;

            //Color
            var cellColor = Row.GetCell(15);
            var theColor = ExcelHelpers.GetColorFromExcel(cellColor);
            if (theColor != null)
            {
                Color = theColor;
            }
            else
            {
                Color = new Color(0, 0, 0);
            }

            //Pattern
            var cellPattern = Row.GetCell(16);
            string patternName = cellPattern?.ToString() ?? "";

            var allPatterns = RevitGeometryHelpers.GetAllLinePatterns(BackGroundLayer.CurrentDoc);

            if (allPatterns != null && allPatterns.Any(x => x.Name == patternName))
            {
                LinePattern = allPatterns.FirstOrDefault(x => x.Name == patternName);
            }
            else
            {
                LinePattern = BackGroundLayer.CurrentDoc.GetElement(LinePatternElement.GetSolidPatternId()) as LinePatternElement;
            }

        }

        private void SetPropertiesBasedOnObjectStyleCat(Category objStyle)
        {
            if (objStyle.Parent == null)
            { 
                Parent = objStyle.Name; 
                Subcategory = "";
            }
            else
            {
                Subcategory = objStyle.Name;
                Parent = objStyle.Parent.Name;
            }

            UnitSystem = BackGroundLayer.CurrentDoc.DisplayUnitSystem == DisplayUnit.METRIC ? UnitSystem.MET : UnitSystem.IMP;
            ObjectStyleType = DetectiveHelpers.GetObjectStyleType(objStyle);
            RevitYear = DetectiveHelpers.GetRevitVersion(BackGroundLayer.UIDoc.Application.Application.VersionNumber);

            var lineWeightProjection = objStyle.GetLineWeight(GraphicsStyleType.Projection);

            LineWeightProjection = lineWeightProjection != null ? int.Parse(lineWeightProjection.ToString()) : 0;

            var lineWeightCut = objStyle.GetLineWeight(GraphicsStyleType.Cut);
            LineWeightCut = lineWeightCut != null ? int.Parse(lineWeightCut.ToString()) : 0;

            Color = objStyle.LineColor;
            LinePattern = objStyle.GetLinePatternId(GraphicsStyleType.Projection) != null ? BackGroundLayer.CurrentDoc.GetElement(objStyle.GetLinePatternId(GraphicsStyleType.Projection)) as LinePatternElement : null;

            Disciplines = new List<GHDDiscipline>();
        }
        public static bool Equality(ObjectStyleRowData a, ObjectStyleRowData b)
        {
            try
            {

           
            bool name = a.Parent == b.Parent && a.Subcategory == b.Subcategory;

            if (name)
            {
                int x = 0;

                if (a.Parent == "Casework" && a.Subcategory == "Swing_In Elevation")
                {
                    int y = 0;
                }
            }

            //Swing_In Elevation

            bool parent = a.Parent == b.Parent;
            bool unitSystem = a.UnitSystem == b.UnitSystem;
            bool ObjectStyleType = a.ObjectStyleType == b.ObjectStyleType;
            bool revitYear = a.RevitYear == b.RevitYear;
            bool projectionWeight = a.LineWeightProjection == b.LineWeightProjection; 
            bool cutWeight = a.LineWeightCut == b.LineWeightCut;

            bool color = false;
            if (a.Color == null || !a.Color.IsValid)
                { 
                    color = false; 
                }
                else
                {
                    color = ColorHelpers.AreColorsEqual(a.Color, b.Color);
                }

            bool linepattern = a.LinePattern == b.LinePattern;

            if (a.LinePattern != null && b.LinePattern!= null)
            {
                linepattern = a.LinePattern.Name == b.LinePattern.Name;
            }
       
            if (name && parent && 
                unitSystem && ObjectStyleType && 
                revitYear && projectionWeight && 
                cutWeight && color 
                && linepattern)
            {
                return true;
            }

            if (name)
            {
                a.SetWrongData(name, parent, unitSystem, ObjectStyleType, revitYear, projectionWeight, cutWeight, color, linepattern);
            }

            }
            catch (Exception e)
            {
                int z = 0;
                throw;
            }

            return false;
        }

        private void SetWrongData(bool name, bool parent, bool unitSystem, bool ObjectStyleType, bool revitYear, bool projectionWeight, bool cutWeight, bool color, bool linepattern)
        {
            WrongInput = "";

            Dictionary<string, bool> keyValuePairs = new Dictionary<string, bool>
            {
                { "Name", name },
                { "Parent Category", parent },
                { "Unit System", unitSystem },
                { "Object Style Type", ObjectStyleType },
                { "Revit Year", revitYear },
                { "Projection Line Weight", projectionWeight },
                { "Cut Line Weight", cutWeight },
                { "Color", color },
                { "Line Pattern", linepattern }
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
