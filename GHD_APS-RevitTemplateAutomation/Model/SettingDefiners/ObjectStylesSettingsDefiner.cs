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
    public class ObjectStylesSettingsDefiner : BaseSettingsDefiner
    {
        public List<ElementType> ValidTickMarks = new List<ElementType>(); 

        public ObjectStylesSettingsDefiner()
        {
            Reader = new ObjectStylesExcelReader(BackGroundLayer.ContentFolder);
            Reader.GetExcelInformation(19);
            SettingType = RevitSetting.ObjectStyles;
        }

        public override void SetStuff(string v)
        {
            
        }

        internal List<ObjectStyleRowData> GetExistingObjectStylesAsRD(List <Category> currentObjectStyles)
        {
           
            List<ObjectStyleRowData> result = new List<ObjectStyleRowData>();
            foreach (Category os in currentObjectStyles)
            {
                if (os.LineColor.IsValid)
                {
                    result.Add(new ObjectStyleRowData(os));
                }
            }

            return result;
        }

    }
}