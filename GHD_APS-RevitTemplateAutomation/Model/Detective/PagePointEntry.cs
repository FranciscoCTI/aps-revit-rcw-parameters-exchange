using GHD_RevitTemplateAutomation.Helpers;
using System;
using System.Collections.Generic;
using System.Text;
using GHD_RevitTemplateAutomation.RevitShared;

namespace GHD_RevitTemplateAutomation.RevitShared.Models.Detective
{
    public class PagePointEntry
    {
        public PagePointEntry(Enums.GHDDiscipline dic, Enums.PageType pt) {
            Discipline = dic;
            PageType = pt;
        }

        public int NonCompliant { get; set; } = 0;
        public int Compliant { get; set; } = 0;

        public Enums.GHDDiscipline Discipline { get; set; } = Enums.GHDDiscipline.None;
        public Enums.PageType PageType { get; set; } = Enums.PageType.None;


    }
}
