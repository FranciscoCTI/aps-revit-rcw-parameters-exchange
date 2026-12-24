using System;
using System.Collections.Generic;
using System.Text;

namespace GHD_RevitTemplateAutomation.RevitShared.Models.Detective
{
    public class BrowserOrganizationData
    {
        public string Name { get; set; }

        public string SortingParameter { get; set; }
        public string SortingOrder { get; set; }

        public string TypeName { get; set; }

        public BrowserOrganizationData() 
        {
        
        }

        internal bool IsEqual(BrowserOrganizationRowData sheetsBo)
        {
            bool nameEq = sheetsBo.GetName() == Name;
            bool sortingParameterEq = sheetsBo.SortingParameter == SortingParameter;
            bool sortingOrderEq = sheetsBo.SortingOrder == SortingOrder;
            bool typeEq = sheetsBo.TypeName == TypeName;

            return nameEq && 
                sortingOrderEq &&
                sortingParameterEq && 
                typeEq;
        }
    }
}
