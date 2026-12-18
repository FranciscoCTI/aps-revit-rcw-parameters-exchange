using Autodesk.Revit.DB;
using GHD_RevitTemplateAutomation.Helpers;
using GHD_RevitTemplateAutomation.RevitShared.Interfaces;
using NPOI.SS.UserModel;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using static GHD_RevitTemplateAutomation.Helpers.Enums;
using UnitSystem = GHD_RevitTemplateAutomation.Helpers.Enums.UnitSystem;

namespace GHD_RevitTemplateAutomation.RevitShared.Models
{
    public class LinePatternRowData : IRowData
    {
        private Family Family;
        private string Name;
        private IRow Row;
        public string WrongInput = "";
        public ElementUpdateStatus PatternStatus { get; set; }
        public string NewName { get; set; }



        public LinePatternRowData(IRow theRow)
        {
            Row = theRow;
            SetProperties();
        }

        public LinePatternRowData(LinePatternElement ls)
        {
            SetPropertiesBasedOnLinePatternElement(ls);
        }

        public List<string> RowDataList { get; set; } = new List<string>();

        public string GetName()
        {
            return Name;
        }

        internal void SetName(string newName)
        {
            Name = newName;
        }

        public void SetProperties()
        {

            //Names 
            var cellFamilyName = Row.GetCell(1);
            string nameFamilyName = cellFamilyName?.ToString() ?? "";
            Name = nameFamilyName;

            RowDataList = IterateRowUntilEmpty(Row);

            //Status
            var cellStatus = Row.GetCell(19);
            string statusString = cellStatus?.ToString() ?? "";

            if (statusString != null && statusString != "")
            {
                Enum.TryParse<ElementUpdateStatus>(statusString, out ElementUpdateStatus res);
                PatternStatus = res;
            }

            //NewName
            var cellNewName = Row.GetCell(20);
            string newNameString = cellNewName?.ToString() ?? string.Empty;
            NewName = newNameString;
        }

        private void SetPropertiesBasedOnLinePatternElement(LinePatternElement ls)
        {
            Name = ls.Name;

            RowDataList = GetRowDataStrings(ls);
        }

        private List<string> GetRowDataStrings(LinePatternElement ls)
        {
            List<string> result = new List<string>();

            var linePat = ls.GetLinePattern();
            var segs = linePat.GetSegments();

            foreach (var seg in segs)
            {
                var type = seg.Type;
                string name = type.ToString();

                result.Add(name);

                var measure = UnitUtils.ConvertFromInternalUnits(seg.Length, BackGroundLayer.GetCorrectUnitTypeBasedOnFile());
                double rounded = Math.Round(measure, 2);
                string measureString = rounded.ToString();

                result.Add(measureString);

            }

            return result;
        }

        public List<string> IterateRowUntilEmpty(IRow row)
        {
            List<string> result = new List<string>();
            int col = 2;

            while (true)
            {
                ICell cell = row.GetCell(col);

                if (cell == null || cell.CellType == NPOI.SS.UserModel.CellType.Blank)
                    break;

                // Use the cell value
                string value = cell.ToString();
                result.Add(value);


                col++;
            }

            return result;
        }

        public static bool Equality(LinePatternRowData a, LinePatternRowData b)
        {
            bool name = a.Name.Trim() == b.Name.Trim();

            if (a.Name.Trim() == "Dash (2.5mm)" && b.Name.Trim() == "Dash (2.5mm)")
            {
                int x = 0;
            }

            if (a.RowDataList == null || b.RowDataList == null)
            {
                return false;
            }

            var aArray = a.RowDataList;
            var bArray = b.RowDataList;

            bool count = aArray.Count == bArray.Count;

            if (!count)
            {
                a.WrongInput = "Chain of segments";
                return false;
            }

            int index = 0;
            bool compared = false;

            while (index < aArray.Count)
            {
                var elem1 = aArray.ElementAt(index);
                var elem2 = bArray.ElementAt(index);

                compared = aArray.ElementAt(index).ToUpper() == bArray.ElementAt(index).ToUpper();

                double res1 = 0;
                double res2 = 0;

                if (double.TryParse(elem1, out res1) && double.TryParse(elem2, out res2))
                {
                    compared = Math.Abs(res1 - res2) < 0.03;
                }

                if (!compared)
                {
                    break;
                }

                index++;
            }

            if (name && compared)
            {
                return true;
            }

            if (name)
            {
                a.WrongInput = "Chain of segments";
            }

            return false;
        }

    }
}
