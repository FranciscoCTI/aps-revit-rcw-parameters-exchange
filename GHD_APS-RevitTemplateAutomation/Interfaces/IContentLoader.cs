using GHD_RevitTemplateAutomation.RevitShared.Models;
using static GHD_RevitTemplateAutomation.Helpers.Enums;

namespace GHD_RevitTemplateAutomation.RevitShared.Interfaces
{
    internal interface IContentLoader
    {
         IExcelReader Reader { get; set; }
         TypeOfContent ContentType { get; }
         void LoadContent(string explanation);
       
    }
}
