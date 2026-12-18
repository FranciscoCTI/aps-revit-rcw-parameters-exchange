#region Header
// Revit API .NET Labs
//
// Copyright (C) 2007-2019 by Autodesk, Inc.
//
// Permission to use, copy, modify, and distribute this software
// for any purpose and without fee is hereby granted, provided
// that the above copyright notice appears in all copies and
// that both that copyright notice and the limited warranty and
// restricted rights notice below appear in all supporting
// documentation.
//
// AUTODESK PROVIDES THIS PROGRAM "AS IS" AND WITH ALL FAULTS.
// AUTODESK SPECIFICALLY DISCLAIMS ANY IMPLIED WARRANTY OF
// MERCHANTABILITY OR FITNESS FOR A PARTICULAR USE.  AUTODESK, INC.
// DOES NOT WARRANT THAT THE OPERATION OF THE PROGRAM WILL BE
// UNINTERRUPTED OR ERROR FREE.
//
// Use, duplication, or disclosure by the U.S. Government is subject to
// restrictions set forth in FAR 52.227-19 (Commercial Computer
// Software - Restricted Rights) and DFAR 252.227-7013(c)(1)(ii)
// (Rights in Technical Data and Computer Software), as applicable.
#endregion // Header

#region Namespaces
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;

using Newtonsoft.Json;

using Autodesk.Revit.ApplicationServices;
using Autodesk.Revit.DB;

using DesignAutomationFramework;
using Autodesk.Revit.DB.Events;

using libxl;
using GHD_RevitTemplateAutomation;

#endregion // Namespaces

namespace ExportImportExcel
{
    [Autodesk.Revit.Attributes.Regeneration(Autodesk.Revit.Attributes.RegenerationOption.Manual)]
    [Autodesk.Revit.Attributes.Transaction(Autodesk.Revit.Attributes.TransactionMode.Manual)]
    public class HandleParamsGHDAutomation : IExternalDBApplication
    {
        public const string FireRating = "Fire Rating";
        public const string Comments = "Comments";

        public ExternalDBApplicationResult OnStartup(ControlledApplication app)
        {
            BackGroundLayer.Logger.Debug(message: "OnStartup method");

            DesignAutomationBridge.DesignAutomationReadyEvent += HandleDesignAutomationReadyEvent;
            return ExternalDBApplicationResult.Succeeded;
        }

        public ExternalDBApplicationResult OnShutdown(ControlledApplication app)
        {
            return ExternalDBApplicationResult.Succeeded;
        }

        public void HandleDesignAutomationReadyEvent(object sender, DesignAutomationReadyEventArgs e)
        {
            e.Succeeded = ProcessParameters(e.DesignAutomationData);
        }

        public bool ProcessParameters(DesignAutomationData data)
        {
            if (data == null)
            {
                BackGroundLayer.Logger.Debug(message: "The data in the designAutomationData is null");
                throw new ArgumentNullException(nameof(data));
            }

            Application rvtApp = data.RevitApp;
            if (rvtApp == null)
            {
                BackGroundLayer.Logger.Debug(message: "The Revit application is null");
                throw new InvalidDataException(nameof(rvtApp));
            }

            InputParams inputParams = InputParams.Parse("params.json");
            if (inputParams == null)
            {
                BackGroundLayer.Logger.Debug(message: "Cannot parse out input parameters correctly.");
                throw new InvalidDataException("Cannot parse out input parameters correctly.");
            }

            Console.WriteLine("Got the input json file sucessfully.");
            BackGroundLayer.Logger.Debug(message: "Got the input json file sucessfully.");

            string region = string.IsNullOrEmpty(inputParams.Region) ? ModelPathUtils.CloudRegionUS : inputParams.Region;
            Console.WriteLine($"Input params -> Region: {region}, ProjectGuid: {inputParams.ProjectGuid}, ModelGuid: {inputParams.ModelGuid}");
            var candidateRegions = new[] { region, "CAN", ModelPathUtils.CloudRegionUS, ModelPathUtils.CloudRegionEMEA, "AUS", "GBR", "DEU", "IND", "JPN" }.Distinct();
            ModelPath cloudModelPath = null;
            System.Exception lastRegionEx = null;
            foreach (var candidateRegion in candidateRegions)
            {
                try
                {
                    cloudModelPath = ModelPathUtils.ConvertCloudGUIDsToCloudPath(candidateRegion, inputParams.ProjectGuid, inputParams.ModelGuid);
                    Console.WriteLine($"Resolved cloud model path using region: {candidateRegion}");
                    break;
                }
                catch (System.Exception ex)
                {
                    lastRegionEx = ex;
                    BackGroundLayer.Logger.Debug(message: $"Region '{candidateRegion}' failed: {ex.Message}");
                    Console.WriteLine($"Region '{candidateRegion}' failed: {ex.Message}");
                }
            }
            if (cloudModelPath == null)
                throw lastRegionEx;
            rvtApp.FailuresProcessing += OnFailuresProcessing;

            BackGroundLayer.Logger.Debug(message: "Revit starts openning Revit Cloud Model");
            Document doc = rvtApp.OpenDocumentFile(cloudModelPath, new OpenOptions());
            if (doc == null)
                throw new InvalidOperationException("Could not open Revit Cloud Model.");

            Console.WriteLine("Revit Cloud Model is opened");
            BackGroundLayer.Logger.Debug(message: "Revit Cloud Model is opened");
            /*
            if (inputParams.Export)
            {
                return ExportToExcel(rvtApp, doc, inputParams.IncludeFireRating, inputParams.IncludeComments);
            }
            else
            {
                return ImportFromExcel(rvtApp, doc, inputParams.IncludeFireRating, inputParams.IncludeComments);
            }
            */

            return true;
        }

        public static bool ExportToExcel( Application rvtApp, Document doc, bool includeFireRating, bool includeComments )
        {
            Console.WriteLine("start create Excel.");
            Book book = new BinBook(); // use XmlBook() for xlsx
            if (null == book)
            {
                throw new InvalidOperationException("Could not create BinBook.");
            }

            if (includeFireRating)
            {
                Sheet sheet = book.addSheet("Door Type FireRating");
                sheet.writeStr(1, 1, "Element ID");
                sheet.writeStr(1, 2, "Unique ID");
                sheet.writeStr(1, 3, "Family Name");
                sheet.writeStr(1, 4, "Family Type");
                sheet.writeStr(1, 5, FireRating);

                List<Element> elems = GetTargetElements(doc, BuiltInCategory.OST_Doors, false);
                // Loop through all elements and export each to an Excel row

                int row = 2;
                foreach (Element e in elems)
                {
                    sheet.writeNum(row, 1, e.Id.Value);
                    sheet.writeStr(row, 2, e.UniqueId);

                    FamilySymbol symbol = e as FamilySymbol;
                    if( null != symbol)
                    {
                        sheet.writeStr(row, 3, symbol.FamilyName);
                        sheet.writeStr(row, 4, symbol.Name);

                        // FireRating:
                        Parameter fireRatingParam = symbol.get_Parameter(BuiltInParameter.DOOR_FIRE_RATING);
                        if (fireRatingParam != null)
                        {
                            sheet.writeStr(row, 5, fireRatingParam.AsString());
                            Console.WriteLine("write row " + row.ToString() + ":" + e.Id.Value.ToString() + "," + e.UniqueId + "," + symbol.FamilyName + "," + symbol.Name + "," + fireRatingParam.AsString());
                        }
                    }
                    ++row;
                }
            }

            if ( includeComments)
            {
                Sheet sheet = book.addSheet("Door Instance Comments");
                sheet.writeStr(1, 1, "Element ID");
                sheet.writeStr(1, 2, "Unique ID");
                sheet.writeStr(1, 3, "Instance Name");
                sheet.writeStr(1, 4, Comments);

                Console.WriteLine("write comments");

                List<Element> elems = GetTargetElements(doc, BuiltInCategory.OST_Doors, true);
                // Loop through all elements and export each to an Excel row
                int row = 2;
                foreach (Element e in elems)
                {
                    sheet.writeNum(row, 1, e.Id.Value);
                    sheet.writeStr(row, 2, e.UniqueId);
                    sheet.writeStr(row, 3, e.Name);

                    // Comments:
                    Parameter commentsParam = e.get_Parameter(
                      BuiltInParameter.ALL_MODEL_INSTANCE_COMMENTS);
                    if (null != commentsParam)
                    {
                        sheet.writeStr(row, 4, commentsParam.AsString());
                        Console.WriteLine("write row " + row.ToString() + ":" + e.Id.Value.ToString() + "," + e.UniqueId + ","+e.Name + "," + commentsParam.AsString());
                    }
                    ++row;
                }
            }
            book.save("result.xls");
            Console.WriteLine("Excel App is created");
            return true;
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
