using Autodesk.Revit.DB;
using GHD_RevitTemplateAutomation.RevitShared.Helpers;
using GHD_RevitTemplateAutomation.RevitShared.Interfaces;
using NPOI.SS.UserModel;

namespace GHD_RevitTemplateAutomation.RevitShared.Models
{
    public class PrintPropertiesRowData: IRowData
    {
        private IRow Row;
        private string Name;
        public string SheetSize;
        public PageOrientationType PageOrientation;
        public PaperPlacementType PaperPlacement;
        public ZoomType ZoomType;
        public int Zoom;
        public ColorDepthType ColorDepth;
        public bool HideUnreferencedViewTags;
        public bool HideCropBundaries;
        public bool HideScopeBoxes;
        public RasterQualityType RasterQuality;
        public HiddenLineViewsType HiddenLineViews;
        public bool HideRefForWorkPlanes;
        public bool ViewLinksInBlue;


        public PrintPropertiesRowData(IRow theRow)
        {
            Row = theRow;
            SetProperties();
        }

        public string GetName()
        {
            return Name;
        }

        public void SetProperties()
        {
            //Set name
            var cellSetName = Row.GetCell(1);
            string setNameString = cellSetName?.ToString() ?? "";
            Name = setNameString;

            //Sheet size
            var cellSheetSize = Row.GetCell(2);
            string sheetSizeName = cellSheetSize?.ToString() ?? "";
            SheetSize = sheetSizeName;

            //Page orientation
            var cellPageOrientation = Row.GetCell(3);
            string arrowSPageOrientation = cellPageOrientation?.ToString() ?? "";
            PageOrientation = RevitGeometryHelpers.GetPageOrientation(arrowSPageOrientation);

            //PaperPlacement
            var cellPaperPlacement = Row.GetCell(4);
            string paperPlacementString = cellPaperPlacement?.ToString() ?? "";
            PaperPlacement = RevitGeometryHelpers.GetPaperPlacement(paperPlacementString);

            //Zoom type   
            var cellZoomType = Row.GetCell(5);
            string zoomTypeValue = cellZoomType?.ToString() ?? "";
            ZoomType = RevitGeometryHelpers.GetZoomType(zoomTypeValue);

            //zoom
            var cellZoom = Row.GetCell(6);
            string zoomValue = cellZoom?.ToString() ?? "";
            if (double.TryParse(zoomValue, out double val))
            {
                Zoom = (int)val;
            }
          
            //ColorDepth
            var cellColorDepht = Row.GetCell(7);
            string colorDepthString = cellColorDepht?.ToString() ?? "";
            ColorDepth = RevitGeometryHelpers.GetColorDepthType(colorDepthString);

            //hideUnreferencedViewTags
            var cellHideUnreferencedViewTags = Row.GetCell(8);
            string hideUnreferencedViewTagsString = cellHideUnreferencedViewTags?.ToString() ?? "";
            if (double.TryParse(hideUnreferencedViewTagsString, out val))
            {
                HideUnreferencedViewTags = (int)val == 0 ? false : true;
            }

            //hideCropBoundaries
            var cellHideCropBoundaries = Row.GetCell(9);
            string hideCropBoundariesString = cellHideCropBoundaries?.ToString() ?? "";
            if (double.TryParse(hideCropBoundariesString, out val))
            {
                HideCropBundaries = (int)val == 0 ? false : true;
            }

            //hideScopeBoxes
            var cellHideScopeBoxes = Row.GetCell(10);
            string hideScopeBoxesString = cellHideScopeBoxes?.ToString() ?? "";
            if (double.TryParse(hideScopeBoxesString, out val))
            {
                HideScopeBoxes = (int)val == 0 ? false : true;
            }

            //RasterQuality
            var cellRasterQuality = Row.GetCell(11);
            string rasterQualityString = cellRasterQuality?.ToString() ?? "";
            RasterQuality = RevitGeometryHelpers.GetRasterQualityType(rasterQualityString);

            //HiddenLineViews
            var cellHiddenLineViews = Row.GetCell(12);
            string hiddenLineViewsString = cellHiddenLineViews?.ToString() ?? "";
            HiddenLineViews = RevitGeometryHelpers.GetHiddenLineViewsType(hiddenLineViewsString);

            //HiderefForWorkPlanes
            var cellHiderefWorkPlanes = Row.GetCell(13);
            string hiderefWorkPlanesString = cellHiderefWorkPlanes?.ToString() ?? "";
            if (double.TryParse(hiderefWorkPlanesString, out val))
            {
                HideRefForWorkPlanes = (int)val == 0 ? false : true;
            }

            //ViewLinksInBlue
            var cellViewLinksInBlue = Row.GetCell(13);
            string viewLinksInBlueString = cellViewLinksInBlue?.ToString() ?? "";
            if (double.TryParse(viewLinksInBlueString, out val))
            {
                ViewLinksInBlue = (int)val == 0 ? false : true;
            }
        }
    }
}
