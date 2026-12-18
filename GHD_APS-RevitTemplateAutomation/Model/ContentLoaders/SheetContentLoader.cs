
using GHD_RevitTemplateAutomation.Helpers;

namespace GHD_RevitTemplateAutomation.RevitShared.Models
{
    public class SheetContentLoader : BaseContentLoader
    {
        public SheetContentLoader()
        {
            Reader = new ImportingExcelReader(BackGroundLayer.ContentFolder);
            Reader.GetExcelInformation(1);
            ContentType = Enums.TypeOfContent.Sheets;
        }
    }
}
