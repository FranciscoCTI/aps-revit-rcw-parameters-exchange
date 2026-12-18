using Autodesk.Revit.Creation;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Architecture;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using static GHD_RevitTemplateAutomation.Helpers.Enums;
using Document = Autodesk.Revit.DB.Document;

namespace GHD_RevitTemplateAutomation.RevitShared.Models.Detective
{
    public class ArchitecturalData
    {
        public List<RoomData> Rooms { get; set; } = new List<RoomData>();

        public bool HasUnplacedRooms => !Rooms.Any()? false : Rooms.Any(r => !r.IsPlaced);

        public bool HasRoomsWithUnboundHeight => !Rooms.Any()? false : Rooms.Any(r => r.HasBoundedHeight);

        public bool HasUnenclosedRooms => !Rooms.Any() ? false : Rooms.Any(r => !r.IsEnclosed);

        public RoomComputationSettings RoomComputationSetting { get; set; } = RoomComputationSettings.AreasOnly;
        public ArchitecturalData() {
        
            AreaVolumeSettings set = AreaVolumeSettings.GetAreaVolumeSettings(BackGroundLayer.CurrentDoc);

            if (set.ComputeVolumes)
            {
                RoomComputationSetting = RoomComputationSettings.AreasAndVolumes;
            }
        }

        public void GetRoomData(Document doc, bool convertToMetric = true)
        {
            if (doc == null) throw new ArgumentNullException(nameof(doc));

            var rooms = new FilteredElementCollector(doc)
                .OfCategory(BuiltInCategory.OST_Rooms)
                .WhereElementIsNotElementType()
                .Cast<Room>();

            var options = new SpatialElementBoundaryOptions();

            var result = new List<RoomData>();

            foreach (var room in rooms)
            {
                string roomName = room.get_Parameter(BuiltInParameter.ROOM_NAME)?.AsString();
                if (string.IsNullOrWhiteSpace(roomName))
                    roomName = room.Name; 

                string roomNumber = room.Number ?? string.Empty;

                bool isPlaced = room.Location != null;

                bool isEnclosed = false;
                try
                {
                    var segs = room.GetBoundarySegments(options);
                    isEnclosed = segs != null && segs.Any(loop => loop != null && loop.Count > 0);
                }
                catch
                {
                    isEnclosed = false;
                }

                ElementId levelId = room.get_Parameter(BuiltInParameter.ROOM_LEVEL_ID)?.AsElementId()
                                    ?? room.LevelId;

                string levelName = string.Empty;
                if (levelId != null && levelId != ElementId.InvalidElementId)
                {
                    if (doc.GetElement(levelId) is Level level)
                        levelName = level.Name;
                }

                double areaInternal = room.Area;
                double volumeInternal = 0.0;
                try
                {
                    volumeInternal = room.Volume;
                }
                catch
                {
                    volumeInternal = 0.0;
                }

                double unboundedHeightInternal = 0.0;
                try
                {
                    unboundedHeightInternal = room.UnboundedHeight;
                }
                catch
                {
                    unboundedHeightInternal = 0.0;
                }

                var upperLevelParam = room.get_Parameter(BuiltInParameter.ROOM_UPPER_LEVEL);
                bool hasUnboundHeight = upperLevelParam == null
                                        || upperLevelParam.AsElementId() == ElementId.InvalidElementId
                                        || levelId == upperLevelParam.AsElementId();

                double area = areaInternal;
                double volume = volumeInternal;
                double unboundedHeight = unboundedHeightInternal;

                if (convertToMetric)
                {
                    area = UnitUtils.ConvertFromInternalUnits(areaInternal, UnitTypeId.SquareMeters);
                    volume = UnitUtils.ConvertFromInternalUnits(volumeInternal, UnitTypeId.CubicMeters);
                    unboundedHeight = UnitUtils.ConvertFromInternalUnits(unboundedHeightInternal, UnitTypeId.Meters);
                }

                result.Add(new RoomData
                {
                    Id = room.Id,
                    Name = roomName,
                    Number = roomNumber,

                    Area = Math.Round(area, 2),
                    Volume = Math.Round(volume, 2),
                    UnboundedHeight = Math.Round(unboundedHeight, 2),

                    Level = levelName,

                    IsPlaced = isPlaced,
                    IsEnclosed = isEnclosed,
                    HasBoundedHeight = !hasUnboundHeight
                });
            }

            Rooms =  result;
        }

    }
}
