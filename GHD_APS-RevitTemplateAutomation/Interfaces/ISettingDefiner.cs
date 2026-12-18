using GHD_RevitTemplateAutomation.RevitShared.Models;
using static GHD_RevitTemplateAutomation.Helpers.Enums;

namespace GHD_RevitTemplateAutomation.RevitShared.Interfaces
{
    internal interface ISettingDefiner
    {
         RevitSetting SettingType { get; set; }
        IExcelReader Reader { get; set; }
        void RemoveUnused();
       
        void SetStuff(string v);
       
    }
}