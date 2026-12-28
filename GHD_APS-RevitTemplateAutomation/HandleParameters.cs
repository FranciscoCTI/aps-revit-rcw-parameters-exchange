
#region Namespaces
using Autodesk.Revit.ApplicationServices;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Events;
using DesignAutomationFramework;
using GHD_RevitTemplateAutomation;
using GHD_APS_RevitTemplateAutomation.Helpers;
using System.Reflection;
using System.Runtime.InteropServices;

using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Collections.Concurrent;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Linq;
using ClosedXML.Excel;
using GHD_RevitTemplateAutomation.RevitShared.Helpers;
using Enums = GHD_RevitTemplateAutomation.Helpers.Enums;
using BL = GHD_RevitTemplateAutomation.BackGroundLayer;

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
            BL.Logger = new GHD_RevitTemplateAutomation.Models.FileLogger(filePath: null, appName: "GHD APS-Revit-Template-Automation");


           
            DesignAutomationBridge.DesignAutomationReadyEvent += HandleDesignAutomationReadyEvent;
            return ExternalDBApplicationResult.Succeeded;
        }

        public ExternalDBApplicationResult OnShutdown(ControlledApplication app)
        {
            return ExternalDBApplicationResult.Succeeded;
        }

        public void HandleDesignAutomationReadyEvent(object sender, DesignAutomationReadyEventArgs e)
        {
            BL.Logger?.Debug("Step-2:DesignAutomationReadyEvent triggered");
            try
            {
                e.Succeeded = GetFileAndExport(e.DesignAutomationData);
            }
            catch (System.Exception ex)
            {
                BL.Logger?.Error(ex, "Execution failed:");
                e.Succeeded = false;
            }
        }

        public bool GetFileAndExport(DesignAutomationData data)
        {
            BL.Logger?.Debug("Step-3: Getting the file");
            if (data == null)
                throw new ArgumentNullException(nameof(data));

            BL.Logger?.Debug("Step-4: Getting the RevitApplication");
            Application rvtApp = data.RevitApp;
            if (rvtApp == null)
                throw new InvalidDataException(nameof(rvtApp));

            BL.Logger?.Debug("Step-5: Getting Input parameters");
            InputParams inputParams = InputParams.Parse("params.json");
            if (inputParams == null)
                throw new InvalidDataException("Cannot parse out input parameters correctly.");
            using var _liveLog = LiveLogStreamer.Start(inputParams.LogUrl, inputParams.LogKey);

            string region = string.IsNullOrEmpty(inputParams.Region) ? ModelPathUtils.CloudRegionUS : inputParams.Region;
            BL.Logger?.Debug($"Input params -> Region: {region}, ProjectGuid: {inputParams.ProjectGuid}, ModelGuid: {inputParams.ModelGuid}");
            var candidateRegions = new[] { region, "CAN", ModelPathUtils.CloudRegionUS, ModelPathUtils.CloudRegionEMEA, "AUS", "GBR", "DEU", "IND", "JPN" }.Distinct().ToArray();
            rvtApp.FailuresProcessing += OnFailuresProcessing;

            var openOptions = new OpenOptions();
            openOptions.SetOpenWorksetsConfiguration(new WorksetConfiguration(WorksetConfigurationOption.CloseAllWorksets));

            if (inputParams.Models != null && inputParams.Models.Count > 0)
            {
                return ProcessProjectModels(rvtApp, inputParams, candidateRegions, openOptions);
            }
            ModelPath cloudModelPath = null;
            System.Exception lastRegionEx = null;
            foreach (var candidateRegion in candidateRegions)
            {
                try
                {
                    cloudModelPath = ModelPathUtils.ConvertCloudGUIDsToCloudPath(candidateRegion, inputParams.ProjectGuid, inputParams.ModelGuid);
                    BL.Logger?.Debug($"Step-6: Resolved cloud model path using region: {candidateRegion}");
                    break;
                }
                catch (System.Exception ex)
                {
                    lastRegionEx = ex;
                    BL.Logger?.Debug($"Region '{candidateRegion}' failed: {ex.Message}");
                }
            }
            if (cloudModelPath == null)
                throw lastRegionEx;
            rvtApp.FailuresProcessing += OnFailuresProcessing;

            BL.Logger?.Debug("Step-7: Revit starts openning Revit Cloud Model");
            // openOptions already initialized above

    


            BL.Logger?.Debug("Step-8: Opening Revit Cloud Model");
            Document doc = rvtApp.OpenDocumentFile(cloudModelPath, openOptions);
            if (doc == null)
                throw new InvalidOperationException("Could not open Revit Cloud Model.");

            BL.Logger?.Debug("Step-9: Revit Cloud Model is opened");
            if (inputParams.Export)
            {
                BL.Logger?.Debug("Step-10: Started exporting parameters to Excel...");
                return APSHelpers.CreateExcel(
                    rvtApp,
                    doc,
                    inputParams.IncludeFireRating,
                    inputParams.IncludeComments,
                    msg => BL.Logger?.Info(msg),
                    inputParams.ContentFiles?.Select(c => (c.FileName, c.Url)).ToList());
            }
            else
            {
                return true;
            }
        }

        /// <summary>
        /// Helper to get all Elements for a given category,
        /// identified either by a built-in category or by a category name.
        /// </summary>
        private static bool ProcessProjectModels(Application rvtApp, InputParams inputParams, string[] candidateRegions, OpenOptions openOptions)
        {
            using var book = new XLWorkbook();
            string? resolvedExportFileName = null;
            var contentFiles = inputParams.ContentFiles?.Select(c => (c.FileName, c.Url)).ToList();

            foreach (var modelEntry in inputParams.Models)
            {
                BL.Logger?.Info($"Processing model: {modelEntry.FileName} (ProjectGuid: {modelEntry.ProjectGuid}, ModelGuid: {modelEntry.ModelGuid})");
                ModelPath? cloudPath = ResolveCloudModelPath(candidateRegions, modelEntry.ProjectGuid, modelEntry.ModelGuid);
                if (cloudPath == null)
                {
                    BL.Logger?.Warn($"Skipping '{modelEntry.FileName}': could not resolve cloud model path in any region.");
                    continue;
                }

                Document? doc = null;
                try
                {
                    doc = rvtApp.OpenDocumentFile(cloudPath, openOptions);
                    if (doc == null)
                    {
                        BL.Logger?.Warn($"Skipping '{modelEntry.FileName}': OpenDocumentFile returned null.");
                        continue;
                    }

                    string? disciplineText = TryGetGlobalParameterText(doc, "GHD_Discipline");
                    if (string.IsNullOrWhiteSpace(disciplineText))
                    {
                        BL.Logger?.Info($"Skipping '{modelEntry.FileName}': global parameter 'GHD_Discipline' not found or empty.");
                        continue;
                    }

                    string trimmedDisc = disciplineText.Trim();
                    Enums.GHDDiscipline resolvedDisc = ResolveDisciplineEnum(trimmedDisc);
                    BL.Logger?.Info($"Found GHD_Discipline='{trimmedDisc}' (mapped enum: {resolvedDisc}) in '{modelEntry.FileName}'.");

                    APSHelpers.AppendModelToWorkbook(book, doc, trimmedDisc, resolvedDisc, contentFiles, out string modelExportFileName);
                    resolvedExportFileName ??= modelExportFileName;
                }
                catch (System.Exception ex)
                {
                    BL.Logger?.Error(ex, $"Failed processing model '{modelEntry.FileName}':");
                }
                finally
                {
                    if (doc != null)
                    {
                        try { doc.Close(false); } catch { }
                    }
                }
            }

            if (string.IsNullOrWhiteSpace(resolvedExportFileName))
            {
                string rawProj = string.IsNullOrWhiteSpace(inputParams.ProjectNumber) ? inputParams.ProjectName : inputParams.ProjectNumber;
                string safeProj = (rawProj ?? "Project").Replace("%", "pct").Trim();
                if (string.IsNullOrWhiteSpace(safeProj)) safeProj = "Project";
                resolvedExportFileName = "GHD_PBI_DataFor_" + safeProj + ".xlsx";
            }

            if (book.Worksheets.Count == 0)
            {
                BL.Logger?.Warn("No models had a valid 'GHD_Discipline' global parameter. Writing NoData placeholder sheet.");
                var ws = book.Worksheets.Add("NoData");
                ws.Cell(1, 1).Value = "No Revit models with GHD_Discipline global parameter were found.";
            }

            BL.Logger?.Debug("Exporting file name is: " + resolvedExportFileName);
            book.SaveAs(resolvedExportFileName);
            if (!string.Equals(resolvedExportFileName, "result.xls", StringComparison.OrdinalIgnoreCase))
            {
                File.Copy(resolvedExportFileName, "result.xls", overwrite: true);
            }
            BL.Logger?.Debug("Step-22: Project Excel file saved.");
            return true;
        }

        private static ModelPath? ResolveCloudModelPath(string[] candidateRegions, Guid projectGuid, Guid modelGuid)
        {
            foreach (var candidateRegion in candidateRegions)
            {
                try
                {
                    var path = ModelPathUtils.ConvertCloudGUIDsToCloudPath(candidateRegion, projectGuid, modelGuid);
                    BL.Logger?.Debug($"Step-6: Resolved cloud model path using region: {candidateRegion}");
                    return path;
                }
                catch (System.Exception ex)
                {
                    BL.Logger?.Debug($"Region '{candidateRegion}' failed: {ex.Message}");
                }
            }
            return null;
        }

        private static string? TryGetGlobalParameterText(Document doc, string paramName)
        {
            if (!GlobalParametersManager.AreGlobalParametersAllowed(doc))
                return null;
            ElementId gpId = GlobalParametersManager.FindByName(doc, paramName);
            if (gpId == ElementId.InvalidElementId)
                return null;
            if (doc.GetElement(gpId) is GlobalParameter gp && gp.GetValue() is StringParameterValue strVal)
                return strVal.Value;
            return null;
        }

        private static Enums.GHDDiscipline ResolveDisciplineEnum(string disciplineText)
        {
            if (Enum.TryParse<Enums.GHDDiscipline>(disciplineText, true, out var parsed) && parsed != Enums.GHDDiscipline.None)
                return parsed;
            var mapped = ExcelHelpers.GetAECDisciplineFromString(disciplineText);
            if (mapped != Enums.GHDDiscipline.None)
                return mapped;
            BL.Logger?.Warn($"Could not map GHD_Discipline '{disciplineText}' to a known GHDDiscipline enum; using AR for checks while keeping '{disciplineText}' as sheet name.");
            return Enums.GHDDiscipline.AR;
        }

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
        [JsonProperty(PropertyName = "logUrl", Required = Required.Default)]
        public string LogUrl { get; set; } = string.Empty;
        [JsonProperty(PropertyName = "logKey", Required = Required.Default)]
        public string LogKey { get; set; } = string.Empty;
        [JsonProperty(PropertyName = "contentFiles", Required = Required.Default)]
        public List<ContentFileEntry> ContentFiles { get; set; } = new();
        [JsonProperty(PropertyName = "projectName", Required = Required.Default)]
        public string ProjectName { get; set; } = string.Empty;
        [JsonProperty(PropertyName = "projectNumber", Required = Required.Default)]
        public string ProjectNumber { get; set; } = string.Empty;
        [JsonProperty(PropertyName = "models", Required = Required.Default)]
        public List<ModelEntry> Models { get; set; } = new();

        static public InputParams Parse(string jsonPath)
        {
            try
            {
                if (!File.Exists(jsonPath))
                    return new InputParams { Export = false, IncludeFireRating = true, IncludeComments = true, Region = ModelPathUtils.CloudRegionUS, ProjectGuid = new Guid(""), ModelGuid = new Guid("") };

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

    internal sealed class ModelEntry
    {
        [JsonProperty(PropertyName = "fileName")]
        public string FileName { get; set; } = string.Empty;

        [JsonProperty(PropertyName = "projectGuid")]
        public Guid ProjectGuid { get; set; }

        [JsonProperty(PropertyName = "modelGuid")]
        public Guid ModelGuid { get; set; }
    }

    internal sealed class ContentFileEntry
    {
        [JsonProperty(PropertyName = "fileName")]
        public string FileName { get; set; } = string.Empty;

        [JsonProperty(PropertyName = "url")]
        public string Url { get; set; } = string.Empty;
    }

    internal sealed class LiveLogStreamer : IDisposable
    {
        private readonly BlockingCollection<string> _queue = new();
        private readonly HttpClient _http;
        private readonly string _logUrl;
        private readonly string _logKey;
        private readonly Task _worker;

        private LiveLogStreamer(string logUrl, string logKey)
        {
            _logUrl = logUrl;
            _logKey = logKey;
            _http = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };
            _http.DefaultRequestHeaders.Add("ngrok-skip-browser-warning", "true");
            _worker = Task.Run(ProcessQueueAsync);
            if (BL.Logger != null)
            {
                BL.Logger.LogWritten += OnLogWritten;
            }
        }

        public static IDisposable? Start(string logUrl, string logKey)
        {
            if (string.IsNullOrWhiteSpace(logUrl)) return null;
            return new LiveLogStreamer(logUrl, logKey ?? string.Empty);
        }

        private void OnLogWritten(string line)
        {
            if (!_queue.IsAddingCompleted && !string.IsNullOrWhiteSpace(line))
            {
                _queue.TryAdd(line);
            }
        }

        private async Task ProcessQueueAsync()
        {
            foreach (var line in _queue.GetConsumingEnumerable())
            {
                try
                {
                    var payload = JsonConvert.SerializeObject(new { logKey = _logKey, line });
                    using var content = new StringContent(payload, Encoding.UTF8, "application/json");
                    await _http.PostAsync(_logUrl, content).ConfigureAwait(false);
                }
                catch { }
            }
        }

        public void Dispose()
        {
            if (BL.Logger != null)
            {
                BL.Logger.LogWritten -= OnLogWritten;
            }
            _queue.CompleteAdding();
            try { _worker.Wait(TimeSpan.FromSeconds(2)); } catch { }
            _http.Dispose();
            _queue.Dispose();
        }
    }
}