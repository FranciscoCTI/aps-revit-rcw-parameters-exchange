using GHD_RevitTemplateAutomation.RevitShared.Helpers;
using GHD_RevitTemplateAutomation.RevitShared.Interfaces;
using NPOI.SS.UserModel;

namespace GHD_RevitTemplateAutomation.RevitShared.Models
{
    public class ArrowHeadRowData: IRowData
    {
        private IRow Row;
        private string Name;
        public string ArrowStyle;
        public bool FillTick;
        public bool ArrowClose;
        public bool ArrowWithAngle;
        public double TickSize;

        public ArrowHeadRowData(IRow theRow)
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
            //Name
            var cellArrowHeadName = Row.GetCell(1);
            string textStyleName = cellArrowHeadName?.ToString() ?? "";
            Name = textStyleName;

            //ArrowStyle  
            var cellArrowStyle = Row.GetCell(2);
            string arrowStyleName = cellArrowStyle?.ToString() ?? "";
            ArrowStyle = arrowStyleName;

            //Fill Tick
            var cellFillTick = Row.GetCell(3);
            bool fillTickValue = cellFillTick?.ToString() == "1" ? true : false;
            FillTick = fillTickValue;

            //Arrow Closed    
            var cellArrowClosed = Row.GetCell(4);
            bool arrowClosedValue = cellArrowClosed?.ToString() == "1" ? true : false;
            ArrowClose = arrowClosedValue;

            //Arrow Width Angle
            var cellArrowWithAngle = Row.GetCell(5);
            bool arrowWithAngleValue = cellArrowWithAngle?.ToString() == "1" ? true : false;
            ArrowWithAngle = arrowWithAngleValue;

            //Tick Size
            var cellSize = Row.GetCell(6);
            double val = 0;
            ExcelHelpers.TryGetDouble(cellSize, out val);
            if (val != 0)
            { 
                TickSize = val; 
            }
        }
    }
}
