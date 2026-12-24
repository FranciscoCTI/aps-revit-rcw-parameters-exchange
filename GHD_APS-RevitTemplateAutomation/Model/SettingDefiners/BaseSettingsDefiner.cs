using GHD_RevitTemplateAutomation.RevitShared.Interfaces;
using GHD_RevitTemplateAutomation.RevitShared.Models.Detective;
using static GHD_RevitTemplateAutomation.Helpers.Enums;

namespace GHD_RevitTemplateAutomation.RevitShared.Models
{
    public abstract class BaseSettingsDefiner : ISettingDefiner
    {
        public RevitSetting SettingType { get; set; }
        public IExcelReader Reader { get; set ; }

        public virtual void SetStuff(string v)
        {
            
        }

        public virtual void RemoveUnused()
        {

        }

    }
}