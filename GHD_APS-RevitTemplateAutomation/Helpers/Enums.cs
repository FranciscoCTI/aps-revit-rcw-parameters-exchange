
using System;

namespace GHD_RevitTemplateAutomation.Helpers
{
    public class Enums
    {
        public enum TypeOfContent
        {
            Sheets = 0,
            Cover = 1,
            Symbols = 2,
            Families = 3
        }

        public enum RevitSetting
        {
            Dimensions,
            LineStyles,
            LineWeights,
            TextStyles,
            Scales,
            ArrowHeads,
            Viewports,
            PublishSettings,
            PrintSettings,
            Grids,
            Levels,
            FillPatterns,
            BrowserOrganization,
            GenericModels,
            ObjectStyles,
            Views,
            LinePatterns,
            Default
        }


        public enum GHDDimensionType
        {
            Linear,
            Angular,
            Radial,
            Diameter,
            SpotElevation,
            SpotCoordinate,
            SpotSlope
        }

        public enum ArrowHeadType
        {
            Dot,
            Tickmark,
            Arrow
        }

        public enum AECDiscipline
        {
            Architectural,
            Structural,
            Plumbing,
            HVAC,
            FireProtection,
            Civil,
            Electrical,
            Communications,
            Mechanical,
            Process,
            Coordination,
            Undefined,
            Lighting,
            Signaling,
            IC
        }


        public enum GHDDiscipline
        {
            None,
            AR,
            AD,
            AF,
            AG,
            AI,
            AS,
            BB,
            CI,
            CD,
            CS,
            CG,
            CT,
            CP,
            CU,
            CL,
            DM,
            DD,
            DQ,
            DS,
            EE,
            ED,
            EL,
            EP,
            ES,
            EQ,
            FI,
            FA,
            FD,
            FQ,
            FX,
            GG,
            GD,
            GI,
            GC,
            GR,
            HC,
            HD,
            ID,
            IF,
            IN,
            JD,
            LL,
            LD,
            LG,
            LI,
            LP,
            LS,
            MH,
            MD,
            MP,
            MQ,
            MS,
            NN,
            NC,
            ND,
            NP,
            PP,
            PD,
            PQ,
            PS,
            RZ,
            ST,
            SB,
            SD,
            SF,
            SS,
            TA,
            TC,
            TD,
            TN,
            TQ,
            TT,
            TY,
            UU,
            VA,
            VB,
            VI,
            VP,
            VS,
            VU,
            WW,
            WD,
            WC,
            WP,
            WT,
            WY,
            XX,
            XD,
            YD,
            YH,
            ZZ
        }

        public enum GHDProjectType
        {
            none,
            ADD,
            AFL,
            AGE,
            AGR,
            APL,
            APP,
            APR,
            AUD,
            AUT,
            BOD,
            BOM,
            BOQ,
            GIS,
            GUD,
            HIS,
            HPN,
            HSE,
            HZE,
            ICD,
            INC,
            INF,
            INV,
            IRC,
            ITP,
            ITR,
            LST,
            MDA,
            MDF,
            MDL,
            MRD,
            MEM,
            MIN,
            MNL,
            MOU,
            ORG,
            PCN,
            BRF,
            CAL,
            CER,
            CHT,
            CKL,
            CMS,
            CON,
            COR,
            CPL,
            CRD,
            CTC,
            DBD,
            PIV,
            PFD,
            PLN,
            PMT,
            POL,
            PPR,
            PRC,
            PRE,
            PRO,
            PUR,
            QRD,
            QUA,
            QUT,
            RDS,
            REF,
            REG,
            RFA,
            RFI,
            RFQ,
            ROA,
            RPT,
            SBC,
            SCH,
            SDG,
            DBE,
            DEF,
            DIA,
            DPK,
            DRF,
            DRG,
            DSH,
            EOI,
            EST,
            EVA,
            FIG,
            FRM,
            SFA,
            SKT,
            SOR,
            SOW,
            SPC,
            STD,
            STT,
            TAN,
            TED,
            TEX,
            TMP,
            TRX,
            TVR,
            VAR,
            VEN,
            VIS,
            VRS,
            VWB,
            WFL,
            WMS,
            WTY,
            XRF
        }
        public enum TypeOfMessage
        {
            Information,
            Warning,
            Error,
            Debug
        }

        public enum FillPatternDraftingOrModel
        {
            Drafting,
            Model,
            BuiltIn
        }

        public enum FillPatternType
        {
            Basic,
            Custom,
            BuiltIn
        }

        public enum  FillPatternLinesConfiguration
        {
            ParallelLines,
            CrossHatch,
            BuiltIn
        }


        public enum ImageCompressionType
        {
            Uncompressed,
            Jpeg,
            Png,
            TiffLzw
        }

        public enum RoomComputationSettings
                    {
            AreasOnly,
            AreasAndVolumes,
        }

        public enum UnitSystem
        {
            None,
            MET,
            IMP
        }

        public enum ObjectStyleType
        {
            ModelObjects,
            AnnotationObjects,
            AnalyticalModelObjects
        }

        public enum RevitYear
        { 
            R2019,
            R2020,
            R2021,
            R2022,
            R2023,
            R2024,
            R2025,
            R2026,
            R2027,
            R2028,
            R2029,
            R2030
        }

        public enum ElementUpdateStatus
        {
            Compliant,
            Replace,
            SwapUnits
        }

        public enum ContentType
        {
            None,
            ExternalFamily,
            WallType,
            CeilingType,
            RoofType,
            FloorType,
            RailingType,
            WallFoundationType,
            DuctSystemType,
            PipingSystemType,
            DuctType,
            PipeType,

        }

        public enum PageType
        {
            AuditView,
            Home,
            Style_TextStyles,
            Style_DimensionStyles,
            Style_LinePatterns,
            Style_LineStyles,
            Style_FillRegions,
            Style_FillPatterns,
            Style_ObjectStyles,
            LinkedElements,
            Worksets,
            Views,
            Families_HealthCheck,
            Datum,
            Rooms,
            Warnings,
            None
        }
    }
}
