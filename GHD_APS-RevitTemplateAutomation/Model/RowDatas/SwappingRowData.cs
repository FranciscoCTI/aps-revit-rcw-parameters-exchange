using Autodesk.Revit.DB;
using GHD_RevitTemplateAutomation.Helpers;
using GHD_RevitTemplateAutomation.RevitShared.Helpers;
using GHD_RevitTemplateAutomation.RevitShared.Interfaces;
using NPOI.SS.Formula.Functions;
using NPOI.SS.UserModel;
using System;
using System.Collections.Generic;
using static GHD_RevitTemplateAutomation.Helpers.Enums;

namespace GHD_RevitTemplateAutomation.RevitShared.Models
{
    public class SwappingRowData : IRowData
    {
        public SwappingRowData(IRow arow) 
        {
            row = arow;
            SetProperties();
        }

        private Family family;
        public string PreviousFamilyName { get; set; }
        public string PreviousTypeName { get; set; }
        public int ID { get; set; }
        public string NewFamilyName { get; set; }
        public string NewTypeName { get; set; }
        public Enums.ContentType ContentType { get; set; }
        public string CADBlock { get; set; }

        public List<Enums.GHDDiscipline> DisciplinesWhereApplies {  get; set; }

        private IRow row;

        public string GetName()
        {
            return NewFamilyName;
        }

        public void SetProperties()
        {
            //Description
            var contentTypeCell = row.GetCell(1);
            string contentCellString = contentTypeCell?.ToString().Replace(" ", "");
            Enum.TryParse<Enums.ContentType>(contentCellString, out ContentType res);
            if (res != Enums.ContentType.None)
            {
                ContentType = res;
            }

            //Names previous
            var celPreviousName = row.GetCell(2);
            string nameDataPrevious = celPreviousName?.ToString() ?? null;

            if (nameDataPrevious.Contains(".rfa"))
            {
                nameDataPrevious = RemoveRfaExtension(nameDataPrevious);
            }

            if (nameDataPrevious.Contains(":"))
            {
                //Separate the family with the type

                var splitNames = nameDataPrevious.Split(':');
                string namePrevious = splitNames[0].Trim();
                string typePrevious = splitNames[1].Trim();

                PreviousFamilyName = namePrevious;
                PreviousTypeName = typePrevious;
            }
            else
            {
                PreviousFamilyName = nameDataPrevious == "" ? null: nameDataPrevious.Trim();
                PreviousTypeName = null;
            }

            if (nameDataPrevious.ToUpper().Contains("N/A"))
            {
                PreviousTypeName = null;
                PreviousFamilyName = null;
            }


            //ID
            var cellId = row.GetCell(3);
            double val = 0;
            ExcelHelpers.TryGetDouble(cellId, out val);
            if (val != 0)
            { ID = (int)val; }


            //Names New
            var cellNewName = row.GetCell(4);
            string nameDataNew = cellNewName?.ToString() ?? null;

            if (nameDataNew.Contains(".rfa"))
            {
                nameDataNew = RemoveRfaExtension(nameDataNew);
            }

            if (nameDataNew.Contains(":"))
            {
                var splitNames = nameDataNew.Split(':');
                string nameNew = splitNames[0].Trim();
                string typeNew= splitNames[1].Trim();

                NewFamilyName = nameNew;
                NewTypeName = typeNew;
            }
            else
            {
                NewFamilyName = nameDataNew == "" ? null :nameDataNew.Trim();
                NewTypeName = null;
            }

            //CoT CAD block
            var cellCADBLock = row.GetCell(5);
            string nameCadBlock = cellCADBLock?.ToString() ?? null;
            CADBlock = nameCadBlock == "" ? null : nameCadBlock;

            //Disciplines
            GetDisciplinesInformation();


        }

        private void GetDisciplinesInformation()
        {
            DisciplinesWhereApplies = new List<Enums.GHDDiscipline>();

            //All
            var cellAll = row.GetCell(7);
            if (cellAll.BooleanCellValue)
            {
                DisciplinesWhereApplies.Add(Enums.GHDDiscipline.AR);
                DisciplinesWhereApplies.Add(Enums.GHDDiscipline.ST);
                DisciplinesWhereApplies.Add(Enums.GHDDiscipline.MH);
                DisciplinesWhereApplies.Add(Enums.GHDDiscipline.FI);
                DisciplinesWhereApplies.Add(Enums.GHDDiscipline.DM);
                DisciplinesWhereApplies.Add(Enums.GHDDiscipline.EL);
                DisciplinesWhereApplies.Add(Enums.GHDDiscipline.TT);
                DisciplinesWhereApplies.Add(Enums.GHDDiscipline.CI);

                return;
            }

           
            var cellArch = row.GetCell(8);
            if (cellArch.BooleanCellValue)
            {
               DisciplinesWhereApplies.Add(Enums.GHDDiscipline.AR);
            }

            
            var cellStr = row.GetCell(9);
            if (cellStr.BooleanCellValue)
            {
                DisciplinesWhereApplies.Add(Enums.GHDDiscipline.ST);
            }

            var cellMech = row.GetCell(10);
            if (cellMech.BooleanCellValue)
            {
                DisciplinesWhereApplies.Add(Enums.GHDDiscipline.MH);
            }

            var cellFire = row.GetCell(11);
            if (cellFire.BooleanCellValue)
            {
                DisciplinesWhereApplies.Add(Enums.GHDDiscipline.FI);
            }

            var cellPro = row.GetCell(12);
            if (cellPro.BooleanCellValue)
            {
                DisciplinesWhereApplies.Add(Enums.GHDDiscipline.DM);
            }

            var cellEle = row.GetCell(13);
            if (cellEle.BooleanCellValue)
            {
               DisciplinesWhereApplies.Add(Enums.GHDDiscipline.EL);
            }

            var cellTelecom = row.GetCell(14);
            if (cellTelecom.BooleanCellValue)
            {
               DisciplinesWhereApplies.Add(Enums.GHDDiscipline.TT);
            }

            var cellCivil = row.GetCell(15);
            if (cellCivil.BooleanCellValue)
            {
               DisciplinesWhereApplies.Add(Enums.GHDDiscipline.CI);
            }

        }

        string RemoveRfaExtension(string input)
        {
            if (string.IsNullOrWhiteSpace(input))
                return input;


            return input.EndsWith(".rfa", StringComparison.OrdinalIgnoreCase)
                ? input.Substring(0, input.Length - 4)
                : input;

        }

        public bool MapToCategory(Category category)
        {
            bool result = false;

            switch (ContentType)
            {
                case ContentType.None:
                    result = false;
                    break;
                case ContentType.ExternalFamily:
                    if (category.Name == "External")
                    { result = true; }
                    break;
                case ContentType.WallType:
                    if (category.Name.ToUpper().Contains("WALL"))
                    {
                        result = true;
                    }
                    break;
                case ContentType.CeilingType:
                    if (category.Id.Value == -2000038)
                    {
                        result = true;
                    }
                    break;
                case ContentType.RoofType:
                    if (category.Id.Value == -2000035)
                    {
                        result = true;
                    }
                    break;
                case ContentType.FloorType:
                    if (category.Id.Value == new ElementId(BuiltInCategory.OST_Floors).Value)
                    {
                        result = true;
                    }
                    break;
                case ContentType.RailingType:
                    if (category.Id.Value == -2000126)
                    {
                        result = true;
                    }
                    break;
                case ContentType.WallFoundationType:
                    if (category.Id.Value == new ElementId(BuiltInCategory.OST_StructuralFoundation).Value)
                    {
                        result = true;
                    }
                    break;
                case ContentType.DuctSystemType:
                    if (category.Id.Value == new ElementId(BuiltInCategory.OST_DuctSystem).Value)
                    {
                        result = true;
                    }
                    break;
                case ContentType.PipingSystemType:
                    if (category.Id.Value == new ElementId(BuiltInCategory.OST_PipingSystem).Value)
                    {
                        result = true;
                    }
                    break;
                case ContentType.DuctType:
                    if (category.Id.Value == new ElementId(BuiltInCategory.OST_DuctCurves).Value)
                    {
                        result = true;
                    }
                    break;
                case ContentType.PipeType:
                    if (category.Id.Value == new ElementId(BuiltInCategory.OST_PipeCurves).Value)
                    {
                        result = true;
                    }
                    break;
                default:
                    break;
            }

            return result;
        }
    }
}
