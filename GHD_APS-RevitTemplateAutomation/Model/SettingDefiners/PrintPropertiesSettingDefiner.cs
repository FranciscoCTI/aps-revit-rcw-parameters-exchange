using Autodesk.Revit.DB;
using GHD_RevitTemplateAutomation.Helpers;
using GHD_RevitTemplateAutomation.RevitShared.Helpers;
using GHD_RevitTemplateAutomation.RevitShared.Interfaces;
using GHD_RevitTemplateAutomation.RevitShared.Models.Detective;
using System;
using System.Drawing.Printing;
using System.Linq;
using System.Printing;
using PrintRange = Autodesk.Revit.DB.PrintRange;


namespace GHD_RevitTemplateAutomation.RevitShared.Models.SettingDefiners
{
    internal class PrintPropertiesSettingDefiner : ISettingDefiner
    {
        public IExcelReader Reader { get; set; }
        public Enums.RevitSetting SettingType { get ; set; }
        public PrintManager PrintManager { get; set; }

        public PrintPropertiesSettingDefiner()
        {
            Reader = new PrintPropertiesExcelReader(BackGroundLayer.ContentFolder);
            Reader.GetExcelInformation(8);
            SettingType = Enums.RevitSetting.PrintSettings;
            PrintManager = BackGroundLayer.CurrentDoc.PrintManager;
            SetPrintManagerValues();
        }

        public void RemoveUnused()
        {
            
        }

        internal void SetPrintManagerValues()
        {
            PrintManager.PrintSetup.CurrentPrintSetting =
                PrintManager.PrintSetup.InSession;

            // Get installed/available print drivers
            /*
            var printers = System.Drawing.Printing.PrinterSettings.InstalledPrinters
                .Cast<string>()
                .ToList();
            */

            var printers = new LocalPrintServer()
                .GetPrintQueues()
                .Select(q => q.Name)
                .OrderBy(n => n)
                .ToList();

            if (printers.Count == 0 || printers == null)
                throw new InvalidOperationException("No printer drivers are available.");

            // Prefer a PDF printer
            string printerName = printers
                .FirstOrDefault(p =>
                    p.IndexOf("PDF", StringComparison.OrdinalIgnoreCase) >= 0);

            // Otherwise use the first available printer
            if (printerName == null)
                printerName = printers[0];

            PrintManager.SelectNewPrintDriver(printerName);

            PrintManager.PrintRange = PrintRange.Visible;
        }
        public void SetStuff(string v)
        {
            using (Transaction t = new Transaction(BackGroundLayer.CurrentDoc, "Set print properties"))
            {
                t.Start();

                foreach (PrintPropertiesRowData item in Reader.GetRowDataList())
                {
                    SetPrintProperties(item);
                    SaveOrUpdatePrintSetting(item);
                }

                PrintManager.PrintSetup.CurrentPrintSetting = RevitGeometryHelpers.GetPrintSetting(Reader.GetRowDataList().First().GetName());

                t.Commit();
            }
        }

        internal void SetPrintProperties(PrintPropertiesRowData rd)
        {
            PrintParameters pp = PrintManager.PrintSetup.CurrentPrintSetting.PrintParameters;
            PaperSizeSet availablePaperSizes = PrintManager.PaperSizes;

            //Here we set the needed properties, modify as needed
            foreach (var item in availablePaperSizes)
            {
                var itemPaper = item as Autodesk.Revit.DB.PaperSize;

                if (itemPaper.Name.Contains(rd.SheetSize))
                {
                    try
                    {
                        pp.PaperSize = itemPaper;
                        PrintManager.Apply();
                    }
                    catch (Exception)
                    {
                        Console.WriteLine("This papersize is not allowed: " + itemPaper);
                        Autodesk.Revit.UI.TaskDialog.Show("Warning", string.Format("This papersize is not allowed: ", itemPaper));
                    }

                    break;
                }
            }

            pp.PageOrientation = rd.PageOrientation;
            pp.PaperPlacement = rd.PaperPlacement;
            pp.ZoomType = rd.ZoomType;
            if (pp.ZoomType == ZoomType.Zoom)
            {
                pp.Zoom = rd.Zoom;
            }
            pp.ColorDepth = rd.ColorDepth;
            pp.HideUnreferencedViewTags = rd.HideUnreferencedViewTags;
            pp.HideCropBoundaries = rd.HideCropBundaries;
            pp.HideScopeBoxes = rd.HideScopeBoxes;
            pp.RasterQuality = rd.RasterQuality;
            pp.HiddenLineViews = rd.HiddenLineViews;
            pp.HideReforWorkPlanes = rd.HideRefForWorkPlanes;
            pp.ViewLinksinBlue = rd.ViewLinksInBlue;
        }

        internal void Save(string setName)
        {
            PrintManager.Apply();
            PrintManager.PrintSetup.SaveAs(setName);
            PrintManager.Apply();
            PrintManager.PrintSetup.CurrentPrintSetting = PrintManager.PrintSetup.InSession;
        }

        internal void SaveOrUpdatePrintSetting(
            PrintPropertiesRowData rd)
        {
            string settingName= rd.GetName();

            PrintSetup printSetup = PrintManager.PrintSetup;

            // Find existing print setting
            PrintSetting existingSetting = new FilteredElementCollector(BackGroundLayer.CurrentDoc)
                .OfClass(typeof(PrintSetting))
                .Cast<PrintSetting>()
                .FirstOrDefault(x => x.Name == settingName);

            if (existingSetting != null)
            {
                // Select existing setting
                printSetup.CurrentPrintSetting = existingSetting;
            }
            else
            {
                // Start with in-session print settings
                printSetup.CurrentPrintSetting = printSetup.InSession;
            }

            // Apply your existing properties
            SetPrintProperties(rd);

            PrintManager.Apply();

            if (existingSetting != null)
            {
                // Overwrite existing print setting
                try
                {
                    printSetup.Save();
                }
                catch (Exception)
                {  }
            }
            else
            {
                // Create new print setting
                printSetup.SaveAs(settingName);
            }

            PrintManager.Apply();
        }

        public void RunDetective(PowerBIData detData)
        {
            throw new NotImplementedException();
        }
    }
}
