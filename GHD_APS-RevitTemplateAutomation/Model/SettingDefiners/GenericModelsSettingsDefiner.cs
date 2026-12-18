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
    public class GenericModelsSettingsDefiner : BaseSettingsDefiner
    {
        public List<ElementType> ValidTickMarks = new List<ElementType>(); 

        public GenericModelsSettingsDefiner()
        {
            Reader = new GenericModelsExcelReader(BackGroundLayer.ContentFolder);
            Reader.GetExcelInformation(18);
            SettingType = RevitSetting.GenericModels;
        }

        public override void SetStuff(string v)
        {
            
        }

    }
}