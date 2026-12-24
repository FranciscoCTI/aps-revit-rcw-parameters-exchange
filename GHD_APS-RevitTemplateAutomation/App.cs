using System.Reflection;
using Autodesk.Revit.UI;

namespace GHD_APS_RevitTemplateAutomation;

public class App : IExternalApplication
{
    public Result OnStartup(UIControlledApplication application)
    {
        const string panelName = "GHD APS Template Automation";
        RibbonPanel panel = application.CreateRibbonPanel(panelName);

        string assemblyPath = Assembly.GetExecutingAssembly().Location;
        var buttonData = new PushButtonData(
            name: "HelloWorldButton",
            text: "Hello\nWorld",
            assemblyName: assemblyPath,
            className: "GHD_APS_RevitTemplateAutomation.Commands.HelloWorldCommand")
        {
            ToolTip = "Opens the GHD APS Revit Template Automation WPF MVVM test window."
        };

        panel.AddItem(buttonData);

        return Result.Succeeded;
    }

    public Result OnShutdown(UIControlledApplication application)
    {
        return Result.Succeeded;
    }
}
