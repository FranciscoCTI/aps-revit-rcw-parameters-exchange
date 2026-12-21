
#region Namespaces
using Autodesk.Revit.ApplicationServices;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Events;
using DesignAutomationFramework;
using GHD_RevitTemplateAutomation;
using GHD_APS_RevitTemplateAutomation.Helpers;
using System.Reflection;
using System.Runtime.InteropServices;
using libxl;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

#endregion 

namespace GHD_APS_RevitTemplateAutomation
{
    [Autodesk.Revit.Attributes.Regeneration(Autodesk.Revit.Attributes.RegenerationOption.Manual)]
    [Autodesk.Revit.Attributes.Transaction(Autodesk.Revit.Attributes.TransactionMode.Manual)]
    public class HandleParamsGHDAutomation : IExternalDBApplication
    {
        public const string FireRating = "Fire Rating";
        public const string Comments = "Comments";

        public ExternalDBApplicationResult OnStartup(ControlledApplication app)
        {
            RegisterLibXlResolver();
            // Headless logger (writes to Console / Design Automation report and UI LogWritten event)

            BackGroundLayer.Logger = new GHD_RevitTemplateAutomation.Models.FileLogger(filePath: null, appName: "GHD APS-Revit-Template-Automation");

            DesignAutomationBridge.DesignAutomationReadyEvent += HandleDesignAutomationReadyEvent;
            return ExternalDBApplicationResult.Succeeded;
        }

        public ExternalDBApplicationResult OnShutdown(ControlledApplication app)
        {
            return ExternalDBApplicationResult.Succeeded;
        }

        private static void RegisterLibXlResolver()
        {
            string addinDir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) ?? string.Empty;
            NativeLibrary.SetDllImportResolver(typeof(libxl.Book).Assembly, (libraryName, assembly, searchPath) =>
            {
                if (libraryName.Equals("libxl", StringComparison.OrdinalIgnoreCase) ||
                    libraryName.Equals("libxl.dll", StringComparison.OrdinalIgnoreCase))
                {
                    string nativePath = Path.Combine(addinDir, "libxl.dll");
                    if (File.Exists(nativePath))
                    {
                        return NativeLibrary.Load(nativePath);
                    }
                }
                return IntPtr.Zero;
            });
        }

        public void HandleDesignAutomationReadyEvent(object sender, DesignAutomationReadyEventArgs e)
        {
            e.Succeeded = ProcessParameters(e.DesignAutomationData);
        }

        public bool ProcessParameters(DesignAutomationData data)
        {
            BackGroundLayer.Logger?.Debug("Pechele");
            if (data == null)
                throw new ArgumentNullException(nameof(data));

            Application rvtApp = data.RevitApp;
            if (rvtApp == null)
                throw new InvalidDataException(nameof(rvtApp));

            InputParams inputParams = InputParams.Parse("params.json");
            if (inputParams == null)
                throw new InvalidDataException("Cannot parse out input parameters correctly.");

            BackGroundLayer.Logger?.Debug("Input parameters parsed successfully.");

            string region = string.IsNullOrEmpty(inputParams.Region) ? ModelPathUtils.CloudRegionUS : inputParams.Region;
            BackGroundLayer.Logger?.Debug($"Input params -> Region: {region}, ProjectGuid: {inputParams.ProjectGuid}, ModelGuid: {inputParams.ModelGuid}");
            var candidateRegions = new[] { region, "CAN", ModelPathUtils.CloudRegionUS, ModelPathUtils.CloudRegionEMEA, "AUS", "GBR", "DEU", "IND", "JPN" }.Distinct();
            ModelPath cloudModelPath = null;
            System.Exception lastRegionEx = null;
            foreach (var candidateRegion in candidateRegions)
            {
                try
                {
                    cloudModelPath = ModelPathUtils.ConvertCloudGUIDsToCloudPath(candidateRegion, inputParams.ProjectGuid, inputParams.ModelGuid);
                    BackGroundLayer.Logger?.Debug($"Resolved cloud model path using region: {candidateRegion}");
                    break;
                }
                catch (System.Exception ex)
                {
                    lastRegionEx = ex;
                    BackGroundLayer.Logger?.Debug($"Region '{candidateRegion}' failed: {ex.Message}");
                }
            }
            if (cloudModelPath == null)
                throw lastRegionEx;
            rvtApp.FailuresProcessing += OnFailuresProcessing;

            BackGroundLayer.Logger?.Debug("Revit starts openning Revit Cloud Model");
            Document doc = rvtApp.OpenDocumentFile(cloudModelPath, new OpenOptions());
            if (doc == null)
                throw new InvalidOperationException("Could not open Revit Cloud Model.");

            BackGroundLayer.Logger?.Debug("Revit Cloud Model is opened");
            if (inputParams.Export)
            {
                BackGroundLayer.Logger?.Debug("Started exporting parameters to Excel...");
                return APSHelpers.ExportToExcel(rvtApp, doc, inputParams.IncludeFireRating, inputParams.IncludeComments, msg => BackGroundLayer.Logger?.Info(msg), saveToDesktop: false);
            }
            else
            {
                //return ImportFromExcel(rvtApp, doc, inputParams.IncludeFireRating, inputParams.IncludeComments);
                return true;
            }
        }

        /// <summary>
        /// Helper to get all Elements for a given category,
        /// identified either by a built-in category or by a category name.
        /// </summary>
        public static List<Element> GetTargetElements(
          Document doc,
          object targetCategory,
          bool isInstance)
        {
            List<Element> elements;

            bool isName = targetCategory.GetType().Equals(typeof(string));

            if (isName)
            {
                Category cat = doc.Settings.Categories.get_Item(targetCategory as string);
                FilteredElementCollector collector = new FilteredElementCollector(doc);
                collector.OfCategoryId(cat.Id);
                elements = new List<Element>(collector);
            }
            else
            {
                FilteredElementCollector collector = null;
                if (isInstance)
                {
                    collector = new FilteredElementCollector(doc).WhereElementIsNotElementType();
                }
                else
                {
                    collector = new FilteredElementCollector(doc).WhereElementIsElementType();
                }

                collector.OfCategory((BuiltInCategory)targetCategory);
                elements = collector.ToList<Element>();
            }
            return elements;
        }


        // Simple upgrade failure processor that ignores all warnings and resolve all resolvable errors
        private void OnFailuresProcessing(object sender, FailuresProcessingEventArgs e)
        {
            var fa = e?.GetFailuresAccessor();

            fa.DeleteAllWarnings(); // Ignore all upgrade warnings
            var failures = fa.GetFailureMessages();
            if (!failures.Any())
            {
                return;
            }

            failures = failures.Where(fail => fail.HasResolutions()).ToList();
            fa.ResolveFailures(failures);
        }
    }


    /// <summary>
    /// InputParams is used to parse the input Json parameters
    /// </summary>
    internal class InputParams
    {
        public bool Export { get; set; } = false;
        public bool IncludeFireRating { get; set; } = true;
        public bool IncludeComments { get; set; } = true;

        public string Region { get; set; } = ModelPathUtils.CloudRegionUS;
        [JsonProperty(PropertyName = "projectGuid", Required = Required.Default)]
        public Guid ProjectGuid { get; set; } 
        [JsonProperty(PropertyName = "modelGuid", Required = Required.Default)]
        public Guid ModelGuid { get; set; }

        static public InputParams Parse(string jsonPath)
        {
            try
            {
                if (!File.Exists(jsonPath))
                    return new InputParams { Export = false, IncludeFireRating = true, IncludeComments = true, Region = ModelPathUtils.CloudRegionUS, ProjectGuid = new Guid(""), ModelGuid= new Guid("") };

                string jsonContents = File.ReadAllText(jsonPath);
                return JsonConvert.DeserializeObject<InputParams>(jsonContents);
            }
            catch (System.Exception ex)
            {
                Console.WriteLine("Exception when parsing json file: " + ex);
                return null;
            }
        }
    }

}
