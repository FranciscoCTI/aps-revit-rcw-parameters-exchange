using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using AECDiscipline = GHD_RevitTemplateAutomation.Helpers.Enums.AECDiscipline;
using BL = GHD_RevitTemplateAutomation.BackGroundLayer;

namespace GHD_RevitTemplateAutomation.RevitShared.Models.Detective
{
    public static class NodeCreator
    {
        internal static void SetNodeStructure(HierarchyNode parentNode)
        {
            switch (parentNode.Name)
            {
                case "Root":
                    BL.Logger?.Debug("Step-6: Setting up the hierarchy node structure for Root node");
                    HierarchyNode importedGroup = new HierarchyNode("Group_Imported");
                    SetNodeStructure(importedGroup);
                    parentNode.AddNode(importedGroup);

                    HierarchyNode nameAndNumberNode = new HierarchyNode("NameAndNumber");
                    SetNodeStructure(nameAndNumberNode);
                    parentNode.AddNode(nameAndNumberNode);
                    
                    HierarchyNode groupLocation = new HierarchyNode("Group_Location");
                    SetNodeStructure(groupLocation);
                    parentNode.AddNode(groupLocation);

                    HierarchyNode warningsNode = new HierarchyNode("Warnings");
                    SetNodeStructure(warningsNode);
                    parentNode.AddNode(warningsNode);

                    HierarchyNode groupSheets = new HierarchyNode("Group_Sheets");
                    SetNodeStructure(groupSheets);
                    parentNode.AddNode(groupSheets);

                    HierarchyNode inPlaceFamsNode = new HierarchyNode("InPlaceFamilies");
                    SetNodeStructure(inPlaceFamsNode);
                    parentNode.AddNode(inPlaceFamsNode);

                    HierarchyNode levelsNode = new HierarchyNode("Levels");
                    SetNodeStructure(levelsNode);
                    parentNode.AddNode(levelsNode);

                    HierarchyNode gridsNode = new HierarchyNode("Grids");
                    SetNodeStructure(gridsNode);
                    parentNode.AddNode(gridsNode);

                    HierarchyNode workSetsNode = new HierarchyNode("Worksets");
                    SetNodeStructure(workSetsNode);
                    parentNode.AddNode(workSetsNode);

                    HierarchyNode elementPerWSNode = new HierarchyNode("Arch_ElementsPerWS");
                    elementPerWSNode.HasGrade = false;
                    parentNode.AddNode(elementPerWSNode);

                    HierarchyNode copyMonitorNode = new HierarchyNode("CopyMonitor");
                    SetNodeStructure(copyMonitorNode);
                    parentNode.AddNode(copyMonitorNode);

                    HierarchyNode browserOrganizationNode = new HierarchyNode("BrowserOrganization");
                    SetNodeStructure(browserOrganizationNode);
                    parentNode.AddNode(browserOrganizationNode);

                    HierarchyNode FileSizeNode = new HierarchyNode("FileSize");
                    FileSizeNode.HasGrade = false;
                    parentNode.AddNode(FileSizeNode);

                    HierarchyNode FamiliesNode = new HierarchyNode("FamiliesOver5Mb");
                    parentNode.AddNode(FamiliesNode);

                    HierarchyNode ObjectStylesNode = new HierarchyNode("ObjectStyles");
                    ObjectStylesNode.HasGrade = false;
                    parentNode.AddNode(ObjectStylesNode);

                    HierarchyNode templateUtilizationNode = new HierarchyNode("ViewTemplateUtilization");
                    parentNode.AddNode(templateUtilizationNode);

                    HierarchyNode ElementCountNode = new HierarchyNode("ElementCount");
                    ElementCountNode.HasGrade = false;
                    parentNode.AddNode(ElementCountNode);

                    HierarchyNode textStylesNode = new HierarchyNode("TextStyles");
                    parentNode.AddNode(textStylesNode);

                    HierarchyNode dimensionsStylesNode = new HierarchyNode("DimensionStyles");
                    parentNode.AddNode(dimensionsStylesNode);

                    HierarchyNode contentNode = new HierarchyNode("Content");
                    parentNode.AddNode(contentNode);

                    #region Lines group
                    HierarchyNode linesGroupNode = new HierarchyNode("Line_Group");

                    HierarchyNode linePatternsNode = new HierarchyNode("LinePatterns");
                    linesGroupNode.AddNode(linePatternsNode);

                    HierarchyNode lineStylesNode = new HierarchyNode("LineStyles");
                    linesGroupNode.AddNode(lineStylesNode);

                    parentNode.AddNode(linesGroupNode);
                    #endregion

                    HierarchyNode filledRegionsNode = new HierarchyNode("FilledRegions");
                    parentNode.AddNode(filledRegionsNode);

                    HierarchyNode filledPatternsNode = new HierarchyNode("FilledPatterns");
                    parentNode.AddNode(filledPatternsNode);

                    HierarchyNode rasterImagesNode = new HierarchyNode("RasterImages");
                    parentNode.AddNode(rasterImagesNode);

                    HierarchyNode skpNode = new HierarchyNode("Skp");
                    parentNode.AddNode(skpNode);

                    HierarchyNode groupsNode = new HierarchyNode("Groups");
                    parentNode.AddNode(groupsNode);

                    HierarchyNode mirroredNode = new HierarchyNode("MirroredInstances");
                    parentNode.AddNode(mirroredNode);

                    HierarchyNode genericModelsNode = new HierarchyNode("GenericModels");
                    parentNode.AddNode(genericModelsNode);

                    //Specific disciplines nodes
                    //BL.Logger?.Debug("Step-6: Setting up the hierarchy node structure for disciplines nodes");
                    //SetArchitecturalNodes(parentNode);
                    //SetStructuralNodes(parentNode);

                    break;

                case "Group_Imported":
                    BL.Logger?.Debug("Step-6: Setting up the hierarchy node structure for Group imported");
                    HierarchyNode revitLinksNode = new HierarchyNode("RevitLinks");
                    SetNodeStructure(revitLinksNode);
                    parentNode.AddNode(revitLinksNode);

                    HierarchyNode dwgLinksNode = new HierarchyNode("DWGLinks");
                    SetNodeStructure(dwgLinksNode);
                    parentNode.AddNode(dwgLinksNode);

                    HierarchyNode pointCloudsNode = new HierarchyNode("PointClouds");
                    SetNodeStructure(pointCloudsNode);
                    parentNode.AddNode(pointCloudsNode);
                    break;

                case "Group_Sheets":
                    BL.Logger?.Debug("Step-6: Setting up the hierarchy node structure for Group sheets");
                    HierarchyNode workViewsOnSheets = new HierarchyNode("WorkViewsOnSheets");
                    SetNodeStructure(workViewsOnSheets);
                    parentNode.AddNode(workViewsOnSheets);

                    HierarchyNode sheetViewsNotOnSheets = new HierarchyNode("SheetViewsNotOnSheets");
                    SetNodeStructure(sheetViewsNotOnSheets);
                    parentNode.AddNode(sheetViewsNotOnSheets);
                    break;

                case "Group_Location":
                    BL.Logger?.Debug("Step-6: Setting up the hierarchy node structure for Group location");
                    HierarchyNode projectBasePointNode = new HierarchyNode("ProjectBasePoint");
                    SetNodeStructure(projectBasePointNode);
                    parentNode.AddNode(projectBasePointNode);

                    HierarchyNode surveyPointNode = new HierarchyNode("SurveyPoint");
                    SetNodeStructure(surveyPointNode);
                    parentNode.AddNode(surveyPointNode);
                    break;
                default:
                    break;
            }
        }

        private static void SetStructuralNodes(HierarchyNode parentNode)
        {
            if (!BackGroundLayer.DisciplinesToUse.Contains(GHD_RevitTemplateAutomation.Helpers.Enums.GHDDiscipline.ST))
            { return; }

            //Add the corresponding structural nodes 




        }

        private static void SetArchitecturalNodes(HierarchyNode parentNode)
        {
            if (!BackGroundLayer.DisciplinesToUse.Contains(GHD_RevitTemplateAutomation.Helpers.Enums.GHDDiscipline.AR))
            { return; }

            HierarchyNode ArchitecturalNode = new HierarchyNode("Group_Architectural");
            ArchitecturalNode.HasGrade = false;
            SetNodeStructure(ArchitecturalNode);

            //All the architectural nodes

            AECDiscipline a = AECDiscipline.Architectural;
            HierarchyNode roomsNode = new HierarchyNode("Arch_Rooms", a);
            roomsNode.HasGrade = true;
            ArchitecturalNode.AddNode(roomsNode);

            parentNode.AddNode(ArchitecturalNode);
        }
    }
}
