using Autodesk.Revit.DB;
using System;
using System.Collections.Generic;
using GHD_RevitTemplateAutomation.RevitShared.Helpers;
using System.Linq;

namespace GHD_RevitTemplateAutomation.RevitShared.Models.SettingDefiners
{
    internal class ViewportParameterSetter
    {

        private readonly List<FamilySymbol> ViewTitles = new List<FamilySymbol>();
        private FamilySymbol DefaultTitle;
        private List<ViewportRowData> RowData { get; set; }

        public ViewportParameterSetter(List<ViewportRowData> rd)
        {
            RowData = rd;

            ViewTitles = RevitViewsHelpers.GetAllViewTitles();
            if (ViewTitles.Any())
            {
                DefaultTitle = ViewTitles.First();
            }
        }

        public void SetPropertiesForAViewportType(ElementType item)
        {
            var data = RowData.Where(r => RevitViewsHelpers.GetCompressedViewPortName(r.GetName()) == 
            RevitViewsHelpers.GetCompressedViewPortName(item.Name)).FirstOrDefault();

            if (data != null)
            {
                SetParameters(item, data);
            }
        }

        private void SetParameters(ElementType item, ViewportRowData data)
        {
            using (Transaction t = new Transaction(BackGroundLayer.CurrentDoc, "Setting parameters"))
            {
                t.Start();

                var parameters = item.Parameters;

                foreach (Parameter p in parameters)
                {
                    if (p.Definition.Name == "Show Title")
                    {
                        p.Set(data.ShowTitle==true? 1: 0);
                    }
                    else if (p.Definition.Name == "Show Extension Line")
                    {
                        try { p.Set(data.ShowExtensionLine == true ? 1 : 0); } catch (Exception) { }
                        
                    }
                    else if (p.Definition.Name == "Preserve Title Position")
                    {
                        try { p.Set(data.PreserveTitlePosition == true ? 1 : 0); } catch (Exception) { }
                    }
                    else if (p.Definition.Name == "Line Weight")
                    {
                        p.Set(data.LineWeight);
                    }
                    else if (p.Definition.Name == "Color")
                    {
                        p.Set(RevitGeometryHelpers.GetRevitIntColor(data.Color));
                    }
                    else if (p.Definition.Name == "Line Pattern" && data.LinePattern != null)
                    {
                        p.Set(data.LinePattern.Id);
                    }
                    else if (p.Definition.Name == "Title")
                    {
                        if (data.ShowTitle)
                        {
                            string typeName = data.TitleComponent.Split(':').Last().Trim();

                            var titleOptions = ViewTitles.Where(vt => vt.Name.Contains(typeName)).ToList();

                            if (!titleOptions.Any())
                            {
                                Autodesk.Revit.UI.TaskDialog.Show("GHD", "Viewport: "+ item.Name + ": WARNING: There are no title families to choose from in the project");
                                continue;
                                
                            }

                            DefaultTitle = ViewTitles.Where(vt => vt.Name.Contains(typeName)).FirstOrDefault();
                            if (DefaultTitle != null)
                            {
                                p.Set(DefaultTitle.Id);
                            }
                            else
                            {
                                p.Set(ViewTitles.First().Id);
                            }
                        }
                    }
                }

                t.Commit();
            }
        }
    }
}
