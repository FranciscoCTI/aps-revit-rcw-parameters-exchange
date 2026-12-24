using Autodesk.Revit.DB;
using GHD_RevitTemplateAutomation.RevitShared.Helpers;
using GHD_RevitTemplateAutomation.RevitShared.Interfaces;
using NPOI.SS.UserModel;
using System;
using System.Collections.Generic;
using System.Linq;
using static GHD_RevitTemplateAutomation.Helpers.Enums;

namespace GHD_RevitTemplateAutomation.RevitShared.Models
{
    public class LineStyleRowData : IRowData
    {
        private string Name;
        private IRow Row;
        public int Weight { get; set; }
        public Color Color { get; set; }
        public LinePatternElement LinePattern { get; set; }

        public string WrongInput = "";
        public ElementUpdateStatus LineStyleStatus { get; set; }
        public string NewName { get; set; }
        public List<LinePatternRowData> MappedLinePatterns { get; set; }

        public LineStyleRowData(IRow theRow, List<LinePatternRowData> mappedLinePatterns)
        {
            Row = theRow;
            MappedLinePatterns = mappedLinePatterns;
            SetProperties();
        }

        public LineStyleRowData(Category ls)
        {
            SetPropertiesBasedOnLineStyleCat(ls);
        }

        public string GetName()
        {
            return Name;
        }

        public void SetProperties()
        {
            //Names 
            var cellFamilyName = Row.GetCell(1);
            string nameFamilyName = cellFamilyName?.ToString() ?? "";
            Name = nameFamilyName;

            //Weigth
            var cellThickness = Row.GetCell(2);
            double val = 0;
            ExcelHelpers.TryGetDouble(cellThickness, out val);
            if (val != 0)
            { Weight = (int)val; }

            //Color
            var cellColor = Row.GetCell(3);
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
            var cellPattern = Row.GetCell(4);
            string patternName = cellPattern?.ToString() ?? "";

            var allPatterns = RevitGeometryHelpers.GetAllLinePatterns(BackGroundLayer.CurrentDoc);

            if (allPatterns != null && allPatterns.Any(x => x.Name == patternName))
            {
                LinePattern = allPatterns.FirstOrDefault(x => x.Name == patternName);
            }
            else if (MappedLinePatterns.Any(x => x.GetName() == patternName))
            {
                LinePatternRowData selected = MappedLinePatterns.First(x => x.GetName() == patternName);
                LinePattern = allPatterns.FirstOrDefault(x => x.Name == selected.NewName);

            }
            else
            {
                LinePattern = BackGroundLayer.CurrentDoc.GetElement(LinePatternElement.GetSolidPatternId()) as LinePatternElement;
            }

            //Status
            var cellStatus = Row.GetCell(6);
            string statusString = cellStatus?.ToString() ?? "";

            if (statusString != null && statusString != "")
            {
                Enum.TryParse<ElementUpdateStatus>(statusString, out ElementUpdateStatus res);
                LineStyleStatus = res;
            }

            //NewName
            var cellNewName = Row.GetCell(7);
            string newNameString = cellNewName?.ToString() ?? string.Empty;
            NewName = newNameString;
        }

        private void SetPropertiesBasedOnLineStyleCat(Category ls)
        {
            Name = ls.Name;

            //Weight
            Weight = (int)ls.GetLineWeight(GraphicsStyleType.Projection);

            //Color
            Color = ls.LineColor;

            //LinePattern
            LinePattern = BackGroundLayer.CurrentDoc.GetElement(ls.GetLinePatternId(GraphicsStyleType.Projection)) as LinePatternElement;

        }

        public static bool Equality(LineStyleRowData a, LineStyleRowData b)
        {

            bool name = a.Name == b.Name;
            bool weight = a.Weight == b.Weight;
            bool color = ColorHelpers.AreColorsEqual(a.Color, b.Color);

            bool linepattern = a.LinePattern?.Name == b.LinePattern?.Name;

            if (name && weight && color && linepattern)
            {
                return true;
            }

            if (name)
            {
                a.SetWrongData(name, weight, color, linepattern);
            }

            return false;
        }

        private void SetWrongData(bool name, bool weight, bool color, bool linepattern)
        {
            WrongInput = "";

            Dictionary<string, bool> keyValuePairs = new Dictionary<string, bool>
            {
                { "Name", name },
                { "weight", weight },
                { "color", color },
                { "linePattern", linepattern }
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

        internal void SetName(string newName)
        {
            Name = newName;
        }
    }
}
