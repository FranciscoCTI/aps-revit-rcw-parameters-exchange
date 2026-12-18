using System;
using System.Collections.Generic;
using System.Text;

namespace GHD_RevitTemplateAutomation.RevitShared.Models.Detective
{
    public class FamilyMetrics
    {
        public string FamilyName { get; set; }

        // Project metrics
        public int InstanceCount { get; set; }
        public int TypeCount { get; set; }

        // Family document metrics
        public int ParameterCount { get; set; }
        public int NestedFamilyCount { get; set; }
        public int ImportedCadCount { get; set; }
        public int SymbolicLineCount { get; set; }
        public int DetailLineCount { get; set; }
        public int ModelLineCount { get; set; }

        public long GeometryObjectCount { get; set; }

        // Extents
        public double Width { get; set; }
        public double Depth { get; set; }
        public double Height { get; set; }

        // Optional score
        public int ComplexityScore { get; set; }
    }
    
}
