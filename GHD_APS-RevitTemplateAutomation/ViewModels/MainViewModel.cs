using System.Text;
using System.Windows.Input;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using GHD_APS_RevitTemplateAutomation.Helpers;
using GHD_RevitTemplateAutomation;
using GHD_RevitTemplateAutomation.Models;

namespace GHD_APS_RevitTemplateAutomation.ViewModels;

public class MainViewModel : BaseViewModel
{
    private readonly UIApplication _uiApp;
    private readonly StringBuilder _logBuilder = new();
    private string _message = "Ready";
    private string _logOutput = string.Empty;

    public MainViewModel(UIApplication uiApp)
    {
        _uiApp = uiApp;
        RevitVersion = $"{_uiApp.Application.VersionName} ({_uiApp.Application.SubVersionNumber})";
        RunProgramCommand = new RelayCommand(_ => OnRunProgram());
        CloseCommand = new RelayCommand(_ => RequestClose?.Invoke());
    }

    public string Title => "GHD APS Revit Template Automation";

    public string RevitVersion { get; }

    public string Message
    {
        get => _message;
        set => SetProperty(ref _message, value);
    }

    public string LogOutput
    {
        get => _logOutput;
        set => SetProperty(ref _logOutput, value);
    }

    public ICommand RunProgramCommand { get; }
    public ICommand CloseCommand { get; }

    public event Action? RequestClose;

    private void AppendLog(string line)
    {
        _logBuilder.AppendLine($"[{DateTime.Now:HH:mm:ss}] {line}");
        LogOutput = _logBuilder.ToString();
    }

    private void AppendLoggerLine(string formattedLine)
    {
        _logBuilder.AppendLine(formattedLine);
        LogOutput = _logBuilder.ToString();
    }

    private void OnRunProgram()
    {
        _logBuilder.Clear();
        LogOutput = string.Empty;

        Document? doc = _uiApp.ActiveUIDocument?.Document;
        if (doc == null)
        {
            Message = "No open Revit document.";
            AppendLog("No open Revit document.");
            return;
        }

        BackGroundLayer.Logger ??= new FileLogger(filePath: null, appName: "GHD APS-Revit-Template-Automation");
        BackGroundLayer.Logger.LogWritten += AppendLoggerLine;

        try
        {
            /*
            Message = $"Running export on: {doc.Title}";
            AppendLog($"Starting export for document: {doc.Title}");
            APSHelpers.CreateExcel(_uiApp.Application, doc, includeFireRating: true, includeComments: false, log: AppendLog);
            Message = $"Exported: {doc.Title}";
            AppendLog("Completed successfully.");
            */
        }
        catch (Exception ex)
        {
            Message = $"Error: {ex.Message}";
            AppendLog($"ERROR: {ex}");
        }
        finally
        {
            BackGroundLayer.Logger.LogWritten -= AppendLoggerLine;
        }
    }
}
