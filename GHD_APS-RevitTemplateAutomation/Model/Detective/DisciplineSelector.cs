using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using static GHD_RevitTemplateAutomation.Helpers.Enums;

namespace GHD_RevitTemplateAutomation.RevitShared.Models.Detective
{
    public class DisciplineSelector
    {
        private List<DisciplineCluster> DisciplineClusters { get; set; }

        private List<ProjectDisciplineSettings> ProjectsSettings { get; set; } = new List<ProjectDisciplineSettings>();
        public DisciplineSelector()
        {
            CreateClusters();
            CreateProjectDisciplineSettings();

        }

        private void CreateProjectDisciplineSettings()
        {
            #region Alex Renew
            List<Tuple<string, AECDiscipline>> arList = new List<Tuple<string, AECDiscipline>>();
            arList.Add(new Tuple<string, AECDiscipline>("A25 - Building A", AECDiscipline.Architectural));
            arList.Add(new Tuple<string, AECDiscipline>("E25 - Building A", AECDiscipline.Electrical));
            arList.Add(new Tuple<string, AECDiscipline>("F25 - Building A", AECDiscipline.FireProtection));
            arList.Add(new Tuple<string, AECDiscipline>("M25 - Building A", AECDiscipline.Mechanical));
            arList.Add(new Tuple<string, AECDiscipline>("D25 - Building A", AECDiscipline.Process));
            arList.Add(new Tuple<string, AECDiscipline>("S25 - Building A", AECDiscipline.Structural));
            ProjectDisciplineSettings alexRenewProjDicSet = new ProjectDisciplineSettings("PRELIMINARY_PRIMARY SYSTEM UPGRADES", arList);
            ProjectsSettings.Add(alexRenewProjDicSet);
            #endregion

            #region LPWRP
            List<Tuple<string, AECDiscipline>> lpwrpList = new List<Tuple<string, AECDiscipline>>();
            lpwrpList.Add(new Tuple<string, AECDiscipline>("12642930-GHD-XX-XX-MDL-AR-001", AECDiscipline.Architectural));
            lpwrpList.Add(new Tuple<string, AECDiscipline>("12642930-GHD-XX-XX-MDL-EL-001", AECDiscipline.Electrical));
            lpwrpList.Add(new Tuple<string, AECDiscipline>("12642930-GHD-XX-XX-MDL-FS-001", AECDiscipline.FireProtection));
            lpwrpList.Add(new Tuple<string, AECDiscipline>("12642930-GHD-XX-XX-MDL-MB-001", AECDiscipline.Mechanical));
            lpwrpList.Add(new Tuple<string, AECDiscipline>("12642930-GHD-XX-XX-MDL-MP-001", AECDiscipline.Process));
            lpwrpList.Add(new Tuple<string, AECDiscipline>("12642930-GHD-XX-XX-MDL-ST-001", AECDiscipline.Structural));
            ProjectDisciplineSettings LPWRPProjDicSet = new ProjectDisciplineSettings("LPWRP FLOW EQ UPGRADE", lpwrpList);
            ProjectsSettings.Add(LPWRPProjDicSet);
            #endregion

            #region PUNXSUTAWNEY
            List<Tuple<string, AECDiscipline>> punxList = new List<Tuple<string, AECDiscipline>>();
            punxList.Add(new Tuple<string, AECDiscipline>("12606233-GHD-CHM-00-MDL-A001", AECDiscipline.Architectural));
            punxList.Add(new Tuple<string, AECDiscipline>("12606233-GHD-CHM-MDL-A1", AECDiscipline.Architectural));
            punxList.Add(new Tuple<string, AECDiscipline>("12606233-GHD-CHM-00-MDL-E001", AECDiscipline.Electrical));
            punxList.Add(new Tuple<string, AECDiscipline>("12606233-GHD-CHM-MDL-E1", AECDiscipline.Electrical));
            punxList.Add(new Tuple<string, AECDiscipline>("12606233-GHD-CHM-00-MDL-F001", AECDiscipline.FireProtection));
            punxList.Add(new Tuple<string, AECDiscipline>("12606233-GHD-CHM-MDL-F1", AECDiscipline.FireProtection));
            punxList.Add(new Tuple<string, AECDiscipline>("12606233-GHD-CHM-00-MDL-N001", AECDiscipline.IC));
            punxList.Add(new Tuple<string, AECDiscipline>("12606233-GHD-CHM-MDL-N1", AECDiscipline.IC));
            punxList.Add(new Tuple<string, AECDiscipline>("12606233-GHD-CHM-00-MDL-M1", AECDiscipline.Process));
            punxList.Add(new Tuple<string, AECDiscipline>("12606233-GHD-CHM-MDL-M1", AECDiscipline.Process));
            punxList.Add(new Tuple<string, AECDiscipline>("12606233-GHD-CHM-00-MDL-H001", AECDiscipline.Mechanical));
            punxList.Add(new Tuple<string, AECDiscipline>("12606233-GHD-CHM-MDL-H1", AECDiscipline.Mechanical));
            punxList.Add(new Tuple<string, AECDiscipline>("12606233-GHD-CHM-00-MDL-S001", AECDiscipline.Structural));
            punxList.Add(new Tuple<string, AECDiscipline>("12606233-GHD-CHM-MDL-S1", AECDiscipline.Structural));
            ProjectDisciplineSettings PUNXProjDicSet = new ProjectDisciplineSettings("PUNXSUTAWNEY BIG RUN WTP", punxList);
            ProjectsSettings.Add(PUNXProjDicSet);
            #endregion

            #region COT DUFFERING
            List<Tuple<string, AECDiscipline>> duffList = new List<Tuple<string, AECDiscipline>>();
            duffList.Add(new Tuple<string, AECDiscipline>("12660946-GHD-00-00-MDL-AR-0001", AECDiscipline.Architectural));
            duffList.Add(new Tuple<string, AECDiscipline>("12660946-GHD-00-00-MDL-EL-0001", AECDiscipline.Electrical));
            duffList.Add(new Tuple<string, AECDiscipline>("12660946-GHD-00-00-MDL-MB-0001", AECDiscipline.Mechanical));
            duffList.Add(new Tuple<string, AECDiscipline>("12660946-GHD-XX-MDL-MET-MP-00001", AECDiscipline.Process));
            duffList.Add(new Tuple<string, AECDiscipline>("12660946-GHD-00-00-MDL-ST-0001", AECDiscipline.Structural));
            ProjectDisciplineSettings duffProjDicSet = new ProjectDisciplineSettings("DUFFERIN ORGANICS PROCESSING FACILITY IMPROVEMENT WORKS", duffList);
            ProjectsSettings.Add(duffProjDicSet);
            #endregion

            #region GWA
            List<Tuple<string, AECDiscipline>> GWAList = new List<Tuple<string, AECDiscipline>>();
            GWAList.Add(new Tuple<string, AECDiscipline>("12652691-GHD-XX-XX-MDL-AR-00001", AECDiscipline.Architectural));
            GWAList.Add(new Tuple<string, AECDiscipline>("12652691-GHD-XX-XX-MDL-EL-00001", AECDiscipline.Electrical));
            GWAList.Add(new Tuple<string, AECDiscipline>("12652691-GHD-XX-XX-MDL-MP-00001", AECDiscipline.Process));
            GWAList.Add(new Tuple<string, AECDiscipline>("12652691-GHD-XX-XX-MDL-ST-00001", AECDiscipline.Structural));
            ProjectDisciplineSettings gwaProjDicSet = new ProjectDisciplineSettings("GWA PFAS TREATMENT", GWAList);
            ProjectsSettings.Add(gwaProjDicSet);
            #endregion

            #region Aurora
            List<Tuple<string, AECDiscipline>> AUList = new List<Tuple<string, AECDiscipline>>();
            AUList.Add(new Tuple<string, AECDiscipline>("12687470-GHD-00-00-MDL-AR-001", AECDiscipline.Architectural));
            AUList.Add(new Tuple<string, AECDiscipline>("12687470-GHD-00-00-MDL-FS-001", AECDiscipline.FireProtection));
            AUList.Add(new Tuple<string, AECDiscipline>("12687470-GHD-00-00-MDL-MB-001", AECDiscipline.Mechanical));
            AUList.Add(new Tuple<string, AECDiscipline>("12687470-GHD-00-00-MDL-ST-001", AECDiscipline.Structural));
            ProjectDisciplineSettings AUProjDicSet = new ProjectDisciplineSettings("ALPINE GMP CONVERSION", AUList);
            ProjectsSettings.Add(AUProjDicSet);
            #endregion

            #region Electrical Compliance
            List<Tuple<string, AECDiscipline>> ECList = new List<Tuple<string, AECDiscipline>>();
            ECList.Add(new Tuple<string, AECDiscipline>("12676453-GHD-0-0-MDL-BM-D000", AECDiscipline.Architectural));
            ECList.Add(new Tuple<string, AECDiscipline>("12676453-GHD-0-0-MDL-BM-D002", AECDiscipline.Electrical));
            ECList.Add(new Tuple<string, AECDiscipline>("12676453-GHD-XX-MET-MDL-FS-00001", AECDiscipline.FireProtection));
            ECList.Add(new Tuple<string, AECDiscipline>("12676453-GHD-0-0-MDL-BM-D004", AECDiscipline.Mechanical));
            ECList.Add(new Tuple<string, AECDiscipline>("12676453-GHD-XX-MET-MDL-MP-00001", AECDiscipline.Process));
            ECList.Add(new Tuple<string, AECDiscipline>("12676453-GHD-0-0-MDL-BM-D001", AECDiscipline.Structural));
            ProjectDisciplineSettings ECProjDicSet = new ProjectDisciplineSettings("ELECTRICAL COMPLIANCE", ECList);
            ProjectsSettings.Add(ECProjDicSet);
            #endregion

            #region DCC Bagotville
            List<Tuple<string, AECDiscipline>> DCCList = new List<Tuple<string, AECDiscipline>>();
            DCCList.Add(new Tuple<string, AECDiscipline>("12689886-GHD-IDF-00-MDL-AR-0001", AECDiscipline.Architectural));
            DCCList.Add(new Tuple<string, AECDiscipline>("12689886-GHD-IDF-00-MDL-EL-0001", AECDiscipline.Electrical));
            DCCList.Add(new Tuple<string, AECDiscipline>("12689886-GHD-IDF-00-MDL-FS-00001", AECDiscipline.FireProtection));
            DCCList.Add(new Tuple<string, AECDiscipline>("12689886-GHD-IDF-00-MDL-MB-0001", AECDiscipline.Mechanical));
            DCCList.Add(new Tuple<string, AECDiscipline>("12689886-GHD-IDF-00-MDL-ST-0001", AECDiscipline.Structural));
            ProjectDisciplineSettings DCCProjDicSet = new ProjectDisciplineSettings("DCC Bagotville", DCCList);
            ProjectsSettings.Add(DCCProjDicSet);
            #endregion

            #region DCC Valcartier Res
            List<Tuple<string, AECDiscipline>> DCCValList = new List<Tuple<string, AECDiscipline>>();
            DCCValList.Add(new Tuple<string, AECDiscipline>("12694827-GHD-00-00-MDL-AR-0001", AECDiscipline.Architectural));
            DCCValList.Add(new Tuple<string, AECDiscipline>("12694827-GHD-00-00-MDL-EL-0001", AECDiscipline.Electrical));
            DCCValList.Add(new Tuple<string, AECDiscipline>("12689886-GHD-IDF-00-MDL-FS-00001", AECDiscipline.FireProtection));
            DCCValList.Add(new Tuple<string, AECDiscipline>("12694827-GHD-00-00-MDL-MB-0001", AECDiscipline.Mechanical));
            DCCValList.Add(new Tuple<string, AECDiscipline>("12694827-GHD-00-00-MDL-ST-0001", AECDiscipline.Structural));
            ProjectDisciplineSettings DCCValProjDicSet = new ProjectDisciplineSettings("DCC Valcartier Res", DCCValList);
            ProjectsSettings.Add(DCCValProjDicSet);
            #endregion

            #region DCC Esquimalt Boiler
            List<Tuple<string, AECDiscipline>> DCCEsqList = new List<Tuple<string, AECDiscipline>>();
            DCCEsqList.Add(new Tuple<string, AECDiscipline>("12692875-GHD-00-00-MDL-A-001", AECDiscipline.Architectural));
            DCCEsqList.Add(new Tuple<string, AECDiscipline>("12692875-GHD-00-00-MDL-E-001", AECDiscipline.Electrical));
            DCCEsqList.Add(new Tuple<string, AECDiscipline>("12692875-GHD-00-00-MDL-M-001", AECDiscipline.Mechanical));
            DCCEsqList.Add(new Tuple<string, AECDiscipline>("12692875-GHD-00-00-MDL-S-001", AECDiscipline.Structural));
            ProjectDisciplineSettings DCCEsqProjDicSet = new ProjectDisciplineSettings("DCC Esquimalt Boiler", DCCEsqList);
            ProjectsSettings.Add(DCCEsqProjDicSet);
            #endregion

        }

        private void CreateClusters()
        {
            DisciplineClusters = new List<DisciplineCluster>();

            DisciplineCluster arch = new DisciplineCluster(AECDiscipline.Architectural, new List<string>() { "ARCH", "ARCHITECTURAL", "ARCHITECT", "-ART-", "-ARCH-" });

            DisciplineCluster str = new DisciplineCluster(AECDiscipline.Structural, new List<string>() { "STR", "STRUCTURAL", "STRUCT" });

            DisciplineCluster plumbing = new DisciplineCluster(AECDiscipline.Plumbing, new List<string>() { "PLUMB", "PLUMBING", "PLUMBING FIXTURE" });

            DisciplineCluster mech = new DisciplineCluster(AECDiscipline.Mechanical, new List<string>() { "MECH", "MECHANICAL", "HVAC", "-MEC-" });

            DisciplineCluster fire = new DisciplineCluster(AECDiscipline.FireProtection, new List<string>() { "FIRE", "FIRE PROTECTION", "FIRE PROT", "-FLS-" });

            DisciplineCluster electrical = new DisciplineCluster(AECDiscipline.Electrical, new List<string>() {"ELECTRICAL", "ELECT", "-ELE-" });

            DisciplineCluster coms = new DisciplineCluster(AECDiscipline.Communications, new List<string>() { "COMS", "COMMUNICATIONS", "COMM", "TELECOM" });

            DisciplineCluster process = new DisciplineCluster(AECDiscipline.Process, new List<string>() { "PROCESS", "PROCESS PIPING", "PIPING" });

            DisciplineCluster coord = new DisciplineCluster(AECDiscipline.Coordination, new List<string>() { "COORD", "COORDINATION", "COORDINATE" });

            DisciplineCluster civil = new DisciplineCluster(AECDiscipline.Civil, new List<string>() { "CIVIL", "CIVIL ENGINEERING" });

            DisciplineClusters.Add(arch);
            DisciplineClusters.Add(str);
            DisciplineClusters.Add(plumbing);
            DisciplineClusters.Add(mech);
            DisciplineClusters.Add(fire);
            DisciplineClusters.Add(civil);
            DisciplineClusters.Add(electrical);
            DisciplineClusters.Add(coms);
            DisciplineClusters.Add(process);
            DisciplineClusters.Add(coord);
        }

        internal string GetTabName(string fileName, string projectName)
        {
            if (ProjectsSettings.Any(x=>x.ProjectName == projectName))
            { 
                var ps = ProjectsSettings.Where(x => x.ProjectName == projectName).FirstOrDefault();

                var dic = ps.DisciplineFileNames.Where(x => fileName.Contains(x.Item1)).FirstOrDefault().Item2;

                return dic.ToString();
            }

            var cluster = DisciplineClusters.Where(x=>x.Pair(fileName) == true).FirstOrDefault();

            if (cluster == null)
                return "unnamed";

            return cluster.GetName();
        }
    }
}
