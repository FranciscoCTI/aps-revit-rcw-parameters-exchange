using Autodesk.Revit.DB;
using GHD_RevitTemplateAutomation.RevitShared.Helpers;
using GHD_RevitTemplateAutomation.RevitShared.Interfaces;
using NPOI.SS.UserModel;
using NPOI.Util;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using Enums = GHD_RevitTemplateAutomation.Helpers.Enums;

namespace GHD_RevitTemplateAutomation.RevitShared.Models
{
    public class GridInstanceRowData:IRowData
    {
        private IRow Row;
        private string Name;
        public double StartX;
        public double EndX;
        public double StartY;
        public double EndY;
        public string WrongInput = "";

        public GridInstanceRowData(IRow theRow)
        {
            Row = theRow;
            SetProperties();
        }

        public GridInstanceRowData(Grid gr)
        {
            Name = gr.Name;

            var unit = BackGroundLayer.GetCorrectUnitTypeBasedOnFile(Enums.RevitSetting.Grids);

            StartX = Math.Round(UnitUtils.ConvertFromInternalUnits(gr.Curve.GetEndPoint(0).X, unit), 3);
            StartY = Math.Round(UnitUtils.ConvertFromInternalUnits(gr.Curve.GetEndPoint(0).Y, unit), 3);

            EndX = Math.Round(UnitUtils.ConvertFromInternalUnits(gr.Curve.GetEndPoint(1).X, unit), 3);
            EndY = Math.Round(UnitUtils.ConvertFromInternalUnits(gr.Curve.GetEndPoint(1).Y, unit),3);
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

            //StartX
            var cellStartX = Row.GetCell(2);
            string startXString = cellStartX?.ToString() ?? "";
            double val = 0;
            ExcelHelpers.TryParseLength(startXString, out val);
            if (val != 0)
            { StartX = Math.Round(val,3); }

            //StartY
            var cellStartY = Row.GetCell(3);
            string startYString = cellStartY?.ToString() ?? "";
            ExcelHelpers.TryParseLength(startYString, out val);
            if (val != 0)
            { StartY = Math.Round(val, 3); }

            //EndX
            var cellEndX = Row.GetCell(4);
            string endXString = cellEndX?.ToString() ?? "";
            ExcelHelpers.TryParseLength(endXString, out val);
            if (val != 0)
            { EndX = Math.Round(val, 3); }

            //EndY
            var cellEndY = Row.GetCell(5);
            string endYString = cellEndY?.ToString() ?? "";
            ExcelHelpers.TryParseLength(endYString, out val);
            if (val != 0)
            { EndY = Math.Round(val, 3); }

        }

        public static bool Equality(GridInstanceRowData a, GridInstanceRowData b)
        {
            bool name = a.GetName() == b.GetName();
            bool startX = Math.Round(a.StartX) == Math.Round(b.StartX);
            bool startY = Math.Round(a.StartY) == Math.Round(b.StartY);
            bool endX = Math.Round(a.EndX) == Math.Round(b.EndX);
            bool endY = Math.Round(a.EndY) == Math.Round(b.EndY);

            if (name && startX && startY && endX && endY)
            {
                return true;
            }

            if (name)
            {
                a.SetWrongData(name, startX, endX, startY, endY);
            }

            return false;
        }

        private void SetWrongData(bool name, bool startX, bool startY, bool endX, bool endY)
        {
            WrongInput = "";

            Dictionary<string, bool> keyValuePairs = new Dictionary<string, bool>
            {
                { "Name", name },
                { "Start X", startX },
                { "Start Y", startY },
                { "End X", endX},
                { "End Y", endY }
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
