using Autodesk.Revit.UI;
using System;
using System.Collections.Generic;
using System.Text;
using static GHD_RevitTemplateAutomation.Helpers.Enums;

namespace GHD_RevitTemplateAutomation.RevitShared.Helpers
{
    internal static class CommunicationHelpers
    {
        internal static void ShowMessage(string message, TypeOfMessage type)
        {
            switch (type)
            {
                case TypeOfMessage.Error:
                    BackGroundLayer.Logger.Error(message);
                    break;
                    case TypeOfMessage.Warning:
                    BackGroundLayer.Logger.Warn(message);
                    break;
                    case TypeOfMessage.Information:
                    BackGroundLayer.Logger.Info(message);
                    break;
                    case TypeOfMessage.Debug:
                    BackGroundLayer.Logger.Debug(message);
                    break;
            }
            TaskDialog.Show("GHD", message);
            return;
        }
    }
}
