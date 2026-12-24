using Autodesk.Revit.DB;
using GHD_RevitTemplateAutomation.RevitShared.Helpers;
using GHD_RevitTemplateAutomation.RevitShared.Interfaces;
using NPOI.SS.UserModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using static GHD_RevitTemplateAutomation.Helpers.Enums;
using UnitSystem = GHD_RevitTemplateAutomation.Helpers.Enums.UnitSystem;

namespace GHD_RevitTemplateAutomation.RevitShared.Models
{
    public class FillPatternRowData : IRowData
    {
        private string Name;
        private IRow Row;
        public FillPatternDraftingOrModel DraftingOrModel;
        public FillPatternType FillPatternType;
        public FillPatternLinesConfiguration LinesConfiguration;
        public double LinesAngle = 0;
        public double LinesSpacing1 = 0;
        public double LinesSpacing2 = 0;
        public string WrongInput = "";
        public FillPatternElement Element;
        public ElementUpdateStatus PatternStatus { get; set; }
        public string NewName { get; set; }

        public FillPatternRowData(IRow theRow)
        {
            Row = theRow;
            SetProperties();
        }

        public FillPatternRowData(FillPatternElement pat)
        {
            SetPropertiesBasedOnFillPatternElement(pat);
        }

        public string GetName()
        {
            return Name;
        }

        public void SetName(string n)
        {
            Name = n;
        }

        public void SetProperties()
        {
            //Title
            var cellFillPatternName = Row.GetCell(1);
            string nameString = cellFillPatternName?.ToString() ?? "";
            Name = nameString.Replace("\"", "in");

            //Drafting or Model
            var draftingOrModelCell = Row.GetCell(2);
            if (draftingOrModelCell != null)
            {
                string draftingOrModelString = draftingOrModelCell.ToString();
                if (draftingOrModelString == "Drafting")
                {
                    DraftingOrModel = FillPatternDraftingOrModel.Drafting;
                }
                else if (draftingOrModelString == "Model")
                {
                    DraftingOrModel = FillPatternDraftingOrModel.Model;
                }
                else if (draftingOrModelString == "BuiltIn")
                {
                    DraftingOrModel = FillPatternDraftingOrModel.BuiltIn;
                }
            }

            //PatternType
            var cellPatternType = Row.GetCell(3);
            if (cellPatternType != null)
            {
                string cellPatternTypeString = cellPatternType?.ToString() ?? "";

                if (cellPatternTypeString == "Basic")
                {
                    FillPatternType = FillPatternType.Basic;
                }
                else if (cellPatternTypeString == "Custom")
                {
                    FillPatternType = FillPatternType.Custom;
                }
                else
                { FillPatternType = FillPatternType.BuiltIn; }
            }

            //Lines configuration
            var cellLinesConfiguration = Row.GetCell(4);
            if (cellLinesConfiguration != null)
            {
                string cellLinesConfString = cellLinesConfiguration?.ToString() ?? "";
                if (cellLinesConfString == "ParallelLines")
                {
                    LinesConfiguration = FillPatternLinesConfiguration.ParallelLines;
                }
                else if (cellLinesConfString == "CrossHatch")
                {
                    LinesConfiguration = FillPatternLinesConfiguration.CrossHatch;
                }
                else
                { LinesConfiguration = FillPatternLinesConfiguration.BuiltIn; }
            }

            //LinesAngle
            var cellAngle = Row.GetCell(5);
            double val = 0;
            ExcelHelpers.TryGetDouble(cellAngle, out val);
            if (val != 0)
            { LinesAngle = val; }

            //Lines spacing 1
            var cellSpacing1 = Row.GetCell(6);
            val = 0;
            ExcelHelpers.TryGetDouble(cellSpacing1, out val);
            if (val != 0)
            { LinesSpacing1 = val; }

            //Lines spacing 2
            var cellSpacing2 = Row.GetCell(7);
            val = 0;
            ExcelHelpers.TryGetDouble(cellSpacing2, out val);
            if (val != 0)
            { LinesSpacing2 = val; }

            //Status
            var cellStatus = Row.GetCell(8);
            string statusString = cellStatus?.ToString() ?? "";

            if (statusString != null && statusString != "")
            {
                Enum.TryParse<ElementUpdateStatus>(statusString, out ElementUpdateStatus res);
                PatternStatus = res;
            }

            //NewName
            var cellNewName = Row.GetCell(9);
            string newNameString = cellNewName?.ToString() ?? string.Empty;
            NewName = newNameString;
        }

        public void SetPropertiesBasedOnFillPatternElement(FillPatternElement fpe)
        {
            Element = fpe;

            Name = fpe.Name.Replace("\"", "in");

            //Drafting or model
            Autodesk.Revit.DB.FillPattern fp = fpe.GetFillPattern();
            var fillPatternTarget = fp.Target;
            if (fillPatternTarget == FillPatternTarget.Drafting)
            {
                DraftingOrModel = FillPatternDraftingOrModel.Drafting;
            }
            else if (fillPatternTarget == FillPatternTarget.Model)
            {
                DraftingOrModel = FillPatternDraftingOrModel.Model;
            }
            else
            { DraftingOrModel = FillPatternDraftingOrModel.BuiltIn; }

            //FillPattern type
            bool isEditable = false;
            using (Transaction t = new Transaction(BackGroundLayer.CurrentDoc, "test if fillpattern is modifiable"))
            {
                t.Start();
                try
                {
                    var fillPat = fpe.GetFillPattern();
                    fillPat.HostOrientation = FillPatternHostOrientation.ToHost;
                    fpe.SetFillPattern(fillPat);

                    isEditable = true;
                }
                catch (System.Exception)
                {
                    isEditable = false;
                }

                t.RollBack();
            }

            if (isEditable)
            {
                FillPatternType = FillPatternType.Basic;
            }
            else
            { FillPatternType = FillPatternType.BuiltIn; }

            //Lines configuration
            if (fp.GridCount == 1)
            {
                LinesConfiguration = FillPatternLinesConfiguration.ParallelLines;
            }
            else if (fp.GridCount == 2)
            {
                LinesConfiguration = FillPatternLinesConfiguration.CrossHatch;
            }
            else if (fp.GridCount > 2)
            { FillPatternType = FillPatternType.Custom; }

            //Angle and spacing
            if (FillPatternType == FillPatternType.Basic && fp.GridCount > 0)
            {
                var grid = fp.GetFillGrid(0);

                var angleInmm = Math.Round(UnitUtils.ConvertFromInternalUnits(grid.Angle, UnitTypeId.Degrees), 3);

                LinesAngle = angleInmm;

                var resultingUnit = BackGroundLayer.GetCorrectUnitTypeBasedOnFile();

                LinesSpacing1 = Math.Round(UnitUtils.ConvertFromInternalUnits(grid.Offset, resultingUnit), 3);

                if (fp.GridCount > 1)
                {
                    var grid2 = fp.GetFillGrid(1);

                    LinesSpacing2 = Math.Round(UnitUtils.ConvertFromInternalUnits(grid2.Offset, resultingUnit), 3);
                }
            }
        }

        public static bool Equality(FillPatternRowData a, FillPatternRowData b)
        {
            bool name = a.Name.Trim() == b.Name.Trim();
            bool draftingOrModel = a.DraftingOrModel == b.DraftingOrModel;
            bool patternType = a.FillPatternType == b.FillPatternType;

            if (name && patternType && (a.FillPatternType == FillPatternType.Custom || a.FillPatternType == FillPatternType.BuiltIn))
            {
                return true;
            }

            bool linesConf = a.LinesConfiguration == b.LinesConfiguration;
            bool linesAngle = Math.Abs(a.LinesAngle - b.LinesAngle) < 0.01;
            bool linesSpacing1 = Math.Abs(a.LinesSpacing1 - b.LinesSpacing1) < 0.01;
            bool linesSpacing2 = Math.Abs(a.LinesSpacing2 - b.LinesSpacing2) < 0.01;


            if (name && draftingOrModel && patternType && linesConf && linesAngle && linesSpacing1 && linesSpacing2)
            {
                return true;
            }

            if (name)
            {
                a.SetWrongData(name, draftingOrModel, patternType, linesConf, linesAngle, linesSpacing1, linesSpacing2);
            }

            return false;
        }

        private void SetWrongData(bool name, bool draftingOrModel, bool patternType, bool linesConf, bool linesAngle, bool linesSpacing1, bool linesSpacing2)
        {
            WrongInput = "";

            Dictionary<string, bool> keyValuePairs = new Dictionary<string, bool>
            {
                { "name", name },
                { "drafting or model", draftingOrModel },
                { "pattern type", patternType },
                { "lines configuration", linesConf },
                {"lines angle", linesAngle },
                {"line spacing 1" , linesSpacing1 },
                {"line spacing 2" , linesSpacing2 }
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
