using Autodesk.Revit.DB;
using GHD_RevitTemplateAutomation.RevitShared.Helpers;
using GHD_RevitTemplateAutomation.RevitShared.Interfaces;
using System;
using System.Collections.Generic;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Runtime.ExceptionServices;
using static GHD_RevitTemplateAutomation.Helpers.Enums;

namespace GHD_RevitTemplateAutomation.RevitShared.Models
{
    public class TextStylesSettingsDefiner : BaseSettingsDefiner
    {
        public List<ElementType> TickMarks = new List<ElementType>();

        public TextStylesSettingsDefiner()
        {
            Reader = new TextStylesExcelReader(BackGroundLayer.ContentFolder);
            Reader.GetExcelInformation(1);
            SettingType = RevitSetting.TextStyles;
            TickMarks = BackGroundLayer.ValidTickMarks;  
        }

        public override void SetStuff(string v)
        {
            //Define the text styles based on the excel data

            TextNoteType standardType = null;

            int first = 0;

            var rows = Reader.GetRowDataList();

            foreach (var item in rows)
            {
                TextStyleRowData tsrd = item as TextStyleRowData;

                if (tsrd != null) 
                {
                    TextNoteType newType = CreateTextNoteType(tsrd);

                    if (first == 0)
                    {
                        standardType = newType;
                    }
                    
                    first++;
                }
            }

            List<TextNote> allExistingTextNotes = GetAllTextNotes(BackGroundLayer.CurrentDoc).ToList();

            foreach (TextNote note in allExistingTextNotes)
            {
                using (Transaction t = new Transaction(BackGroundLayer.CurrentDoc, "Change TextNote Types"))
                {
                    t.Start();

                    if (note.GetTypeId() != standardType.Id)
                    {
                        note.ChangeTypeId(standardType.Id);
                    }
              
                    t.Commit();
                }
            }

            var correctTypes = Reader.GetRowDataList()
                .Select(x => StringHelpers.GetCompressedName((x as TextStyleRowData).GetName()))
                .ToList();

            List<TextNoteType> allTextNoteTypes = RevitGeometryHelpers.GetAllTextNoteTypes();
            List<TextNoteType> textNoteTypesToRemove = allTextNoteTypes.Where(x => !correctTypes.Contains(StringHelpers.GetCompressedName(x.Name))).ToList();

            foreach (TextNoteType note in textNoteTypesToRemove)
            {
                using (Transaction t = new Transaction(BackGroundLayer.CurrentDoc, "Removing unused TextNote Types"))
                {
                    t.Start();
                    BackGroundLayer.CurrentDoc.Delete(note.Id);
                    t.Commit();
                }
            }

        }

        private TextNoteType CreateTextNoteType(TextStyleRowData tsrd)
        {
            Document doc = BackGroundLayer.CurrentDoc;

            TextNoteType baseType = GetAnyTextNoteType(BackGroundLayer.CurrentDoc);

            TextNoteType newType = null;

            using (Transaction t = new Transaction(doc, "Create or edit Text Style"))
            {
                t.Start();

                ElementId newId;

                List<TextNoteType> existingTypes = RevitGeometryHelpers.GetAllTextNoteTypes();

                if (existingTypes.Any(x => StringHelpers.GetCompressedName(x.Name) == StringHelpers.GetCompressedName(tsrd.GetName())))
                {
                    newId = existingTypes
                        .First(x => StringHelpers.GetCompressedName(x.Name) == StringHelpers.GetCompressedName(tsrd.GetName()))
                        .Id;
                }
                else
                {
                    newId = baseType.Duplicate(tsrd.GetName()).Id;
                }

                newType = doc.GetElement(newId) as TextNoteType;

                // Font
                newType.get_Parameter(BuiltInParameter.TEXT_FONT)
                    .Set(tsrd.FontName);

                // Size (Revit internal units are feet)
                double sizeInternal = UnitUtils.ConvertToInternalUnits(
                    tsrd.Size,
                UnitTypeId.Millimeters);

                newType.get_Parameter(BuiltInParameter.TEXT_SIZE)
                    .Set(sizeInternal);

                //Width factor
                newType.get_Parameter(BuiltInParameter.TEXT_WIDTH_SCALE).Set(tsrd.WidthFactor);

                //Color
                int colorValue = RevitGeometryHelpers.GetRevitIntColor(tsrd.Color); 
                var colorParam = newType.LookupParameter("Color");//get_Parameter(BuiltInParameter.TEXT_COLOR);
                if (colorParam != null)
                {
                    colorParam.Set(colorValue);
                }
                  
                //Text background
                newType.get_Parameter(BuiltInParameter.TEXT_BACKGROUND).Set(0);

                //Border 
                newType.get_Parameter(BuiltInParameter.LEADER_OFFSET_SHEET).Set(UnitUtils.ConvertToInternalUnits(
                    tsrd.Border, UnitTypeId.Millimeters));

                //Style
                int underlineValue = tsrd.StyleName.ToUpper().Contains("UNDERLINE")? 1:0;
                int boldValue = tsrd.StyleName.ToUpper().Contains("BOLD") ? 1 : 0; ;
                int italicValue = tsrd.StyleName.ToUpper().Contains("ITALIC") ? 1 : 0; ;

                newType.get_Parameter(BuiltInParameter.TEXT_STYLE_UNDERLINE).Set(underlineValue);
                newType.get_Parameter(BuiltInParameter.TEXT_STYLE_ITALIC).Set(italicValue);
                newType.get_Parameter(BuiltInParameter.TEXT_STYLE_BOLD).Set(boldValue);

                //Arrowhead type
                var arrowHeadParam = newType.LookupParameter("Leader Arrowhead");
                if (arrowHeadParam != null)
                {
                    var arrow = GetTickMarkIdByName(doc, tsrd.ArrowHeadType);

                    if (arrow != null)
                    {
                        arrowHeadParam.Set(arrow);
                    }
                }


                t.Commit();
            }
            return newType;
        }

        TextNoteType GetAnyTextNoteType(Document doc)
        {
            return new FilteredElementCollector(doc)
                .OfClass(typeof(TextNoteType))
                .Cast<TextNoteType>()
                .First();
        }

        IList<TextNote> GetAllTextNotes(Document doc)
        {
            return new FilteredElementCollector(doc)
                .OfClass(typeof(TextNote))
                .Cast<TextNote>()
                .ToList();
        }

        public void RemoveUnused()
        {

        }

        private ElementId GetTickMarkIdByName(Document doc, string name)
        {
            var selected = TickMarks.Where(x => x.Name.Equals(name, StringComparison.OrdinalIgnoreCase)).ToList();

            if (selected.Any())
            {
                return selected.First().Id;
            }
            return null;
        }

        internal List<TextStyleRowData> GetCurrentTextTypesAsRD()
        {
            List<TextNoteType> allTextNoteTypes = RevitGeometryHelpers.GetAllTextNoteTypes();

            List<TextStyleRowData> result = new List<TextStyleRowData>();
            foreach (TextNoteType tnt in allTextNoteTypes)
            {
                result.Add(new TextStyleRowData(tnt));
            }

            return result;
        }
    }
}