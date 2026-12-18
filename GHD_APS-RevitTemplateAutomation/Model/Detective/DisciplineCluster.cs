using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using static GHD_RevitTemplateAutomation.Helpers.Enums;

namespace GHD_RevitTemplateAutomation.RevitShared.Models.Detective
{
    internal class DisciplineCluster
    {
        public AECDiscipline Discipline { get; set; }

        private List<string> RefWords { get; set; }

        public DisciplineCluster(AECDiscipline discipline, List<string> refWords)
        {
            Discipline = discipline;
            RefWords = refWords;
        }

        internal bool Pair(string fileName)
        {
            if (RefWords.Any(x=>fileName.ToUpper().Contains(x)))
            {
                return true;
            }
            return false;
        }

        internal string GetName()
        {
            return Discipline.ToString();
        }
    }
}
