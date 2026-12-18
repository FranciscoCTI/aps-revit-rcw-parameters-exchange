using GHD_RevitTemplateAutomation.Helpers;
using GHD_RevitTemplateAutomation.RevitShared.Interfaces;

namespace GHD_RevitTemplateAutomation.RevitShared.Models
{

    public abstract class BaseContentLoader: IContentLoader
    {
        public IExcelReader Reader { get; set; }

        public Enums.TypeOfContent ContentType { get; set; }

        public virtual void LoadContent(string explanation) { }
        
    }
}
