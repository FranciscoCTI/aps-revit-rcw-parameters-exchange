using System;
using System.Collections.Generic;
using System.Text;
using static GHD_RevitTemplateAutomation.Helpers.Enums;

namespace GHD_RevitTemplateAutomation.RevitShared.Models.Detective
{
    public class ProjectDisciplineSettings
    {
        public string ProjectName { get; set; }

        public List<Tuple<string, AECDiscipline>> DisciplineFileNames { get; set; }

        public ProjectDisciplineSettings(string projectName, List<Tuple<string, AECDiscipline>> disciplineFileNames)
        {
            ProjectName = projectName;
            DisciplineFileNames = disciplineFileNames;
            
        }
    }
}
