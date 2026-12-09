using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public struct RoomSegmentData
{
    public Vector3Int Position;

    public RoomConnectionType ForwardConType;
    public RoomConnectionType BackConType;
    public RoomConnectionType LeftConType;
    public RoomConnectionType RightConType;
    public RoomConnectionType UpConType;
    public RoomConnectionType DownConType;

    public RoomSegmentData(Vector3Int targetPosition,
        RoomConnectionType forwardsConnection = RoomConnectionType.None, RoomConnectionType backwardsConnection = RoomConnectionType.None,
        RoomConnectionType leftConnection = RoomConnectionType.None, RoomConnectionType rightConnection = RoomConnectionType.None,
        RoomConnectionType upConnection = RoomConnectionType.None, RoomConnectionType downConnection = RoomConnectionType.None)
    {

        Position = targetPosition;

        ForwardConType = forwardsConnection;
        BackConType = backwardsConnection;
        LeftConType = leftConnection;
        RightConType = rightConnection;
        UpConType = upConnection;
        DownConType = downConnection;
    }

    public RoomConnectionType GetConnectionTypeFromDirection(Vector3Int v)
    {
        if (v.z > 0)
        {
            return ForwardConType;
        }
        else if (v.z < 0)
        {
            return BackConType;
        }

        else if (v.x > 0)
        {
            return RightConType;
        }
        else if (v.x < 0)
        {
            return LeftConType;
        }

        else if (v.y > 0)
        {
            return UpConType;
        }
        else if (v.y < 0)
        {
            return DownConType;
        }

        throw new NullReferenceException($"Cannot find connection with direction of {v}!");
    }

}

[Serializable]
public enum RoomConnectionType : byte
{
    None,
    Door,
    Room,
}


public class RoomInformation : MonoBehaviour
{
    public const float k_UnitToMeters = 16f;

    public Vector3Int bounds = Vector3Int.one;

    public List<RoomSegmentData> RoomData = new List<RoomSegmentData>()
    {
        {new(Vector3Int.zero)},
    };

    void OnValidate()
    {
        if (RoomData.Count <= 0)
        {
            Debug.LogWarning("Make sure there is at least one room left!");
            RoomData = new List<RoomSegmentData>()
            {
                new RoomSegmentData(Vector3Int.zero)
            };
        }

        RecalculateBounds();
    }

    public void RecalculateBounds()
    {
        Vector3Int lowerBound = RoomData[0].Position;
        Vector3Int upperBound = RoomData[0].Position;

        foreach (var roomSegment in RoomData)
        {
            if (roomSegment.Position.z < lowerBound.z)
            {
                lowerBound.z = roomSegment.Position.z;
            }
            else if (roomSegment.Position.z > upperBound.z)
            {
                upperBound.z = roomSegment.Position.z;
            }

            if (roomSegment.Position.x < lowerBound.x)
            {
                lowerBound.x = roomSegment.Position.x;
            }
            else if (roomSegment.Position.x > upperBound.x)
            {
                upperBound.x = roomSegment.Position.x;
            }

            if (roomSegment.Position.y < lowerBound.y)
            {
                lowerBound.y = roomSegment.Position.y;
            }
            else if (roomSegment.Position.y > upperBound.y)
            {
                upperBound.y = roomSegment.Position.y;
            }
        }

        bounds = new Vector3Int(Mathf.Abs(lowerBound.x - upperBound.x), Mathf.Abs(lowerBound.y - upperBound.y), Mathf.Abs(lowerBound.z - upperBound.z)) + Vector3Int.one;
    }
}


public static class RoomInformationModificationUtil
{
    public static DoorwayData[] GetAllDoorwayData(List<RoomSegmentData> roomData)
    {
        List<DoorwayData> doorways = new List<DoorwayData>();

        foreach (var segment in roomData)
        {
            if (segment.ForwardConType == RoomConnectionType.Door)
            {
                doorways.Add(new DoorwayData(new Vector2Int(segment.Position.x, segment.Position.z), CompassDirection.North));
            }

            if (segment.BackConType == RoomConnectionType.Door)
            {
                doorways.Add(new DoorwayData(new Vector2Int(segment.Position.x, segment.Position.z), CompassDirection.South));
            }

            if (segment.RightConType == RoomConnectionType.Door)
            {
                doorways.Add(new DoorwayData(new Vector2Int(segment.Position.x, segment.Position.z), CompassDirection.East));
            }

            if (segment.LeftConType == RoomConnectionType.Door)
            {
                doorways.Add(new DoorwayData(new Vector2Int(segment.Position.x, segment.Position.z), CompassDirection.West));
            }
        }

        return doorways.ToArray();
    }


    public static void SetConnectionOfDirection(Vector3Int connectionDirection, RoomConnectionType rct, ref RoomSegmentData roomSegment)
    {
        if (connectionDirection.z > 0)
        {
            roomSegment.ForwardConType = rct;
        }
        else if (connectionDirection.z < 0)
        {
            roomSegment.BackConType = rct;
        }

        else if (connectionDirection.x > 0)
        {
            roomSegment.RightConType = rct;
        }
        else if (connectionDirection.x < 0)
        {
            roomSegment.LeftConType = rct;
        }

        else if (connectionDirection.y > 0)
        {
            roomSegment.UpConType = rct;
        }
        else if (connectionDirection.y < 0)
        {
            roomSegment.DownConType = rct;
        }
    }

    public static void AddNewRoomSegmentNextToSegment(Vector3Int targetRoomSegment, Vector3Int connectionDirection, ref List<RoomSegmentData> roomData)
    {
        if (DoesRoomExistsWithPosition(targetRoomSegment + connectionDirection, ref roomData))
        {
            Debug.LogError($"There's a segment already there!");
            return;
        }

        if (!DoesRoomExistsWithPosition(targetRoomSegment, ref roomData))
        {
            Debug.LogError($"No room with position of {targetRoomSegment}!");
            return;
        }

        int index = GetIndexOfRoomSegmentData(targetRoomSegment, ref roomData);

        RoomSegmentData roomSegment = roomData[index];

        SetConnectionOfDirection(connectionDirection, RoomConnectionType.Room, ref roomSegment);

        roomData[index] = roomSegment;

        roomSegment = new(targetRoomSegment + connectionDirection);
        // roomData.SetConnectionOfDirection(-connectionDirection, RoomConnectionType.Room);

        roomData.Add(roomSegment);

        ConnectToSurroundingRooms(targetRoomSegment + connectionDirection, ref roomData);

        UpdateSurroundingRooms(targetRoomSegment + connectionDirection, RoomConnectionType.Room, ref roomData);



        Debug.Log("Successfully added another room segment!");
    }



    public static void ConnectToSurroundingRooms(Vector3Int target, ref List<RoomSegmentData> roomData)
    {
        int targetIndex = GetIndexOfRoomSegmentData(target, ref roomData);
        RoomSegmentData targetRoomData = roomData[targetIndex];

        if (DoesRoomExistsWithPosition(target + Vector3Int.forward, ref roomData))
        {
            targetRoomData.ForwardConType = RoomConnectionType.Room;
        }

        if (DoesRoomExistsWithPosition(target + Vector3Int.back, ref roomData))
        {
            targetRoomData.BackConType = RoomConnectionType.Room;
        }

        if (DoesRoomExistsWithPosition(target + Vector3Int.left, ref roomData))
        {
            targetRoomData.LeftConType = RoomConnectionType.Room;
        }

        if (DoesRoomExistsWithPosition(target + Vector3Int.right, ref roomData))
        {
            targetRoomData.RightConType = RoomConnectionType.Room;
        }

        if (DoesRoomExistsWithPosition(target + Vector3Int.up, ref roomData))
        {
            targetRoomData.UpConType = RoomConnectionType.Room;
        }

        if (DoesRoomExistsWithPosition(target + Vector3Int.down, ref roomData))
        {
            targetRoomData.DownConType = RoomConnectionType.Room;
        }

        roomData[targetIndex] = targetRoomData;
    }


    public static void UpdateSurroundingRooms(Vector3Int target, RoomConnectionType conType, ref List<RoomSegmentData> roomData)
    {
        int index;
        RoomSegmentData roomSegment;

        if (DoesRoomExistsWithPosition(target + Vector3Int.forward, ref roomData))
        {
            index = GetIndexOfRoomSegmentData(target + Vector3Int.forward, ref roomData);

            roomSegment = roomData[index];
            SetConnectionOfDirection(Vector3Int.back, conType, ref roomSegment);
            roomData[index] = roomSegment;
        }

        if (DoesRoomExistsWithPosition(target + Vector3Int.back, ref roomData))
        {
            index = GetIndexOfRoomSegmentData(target + Vector3Int.back, ref roomData);

            roomSegment = roomData[index];
            SetConnectionOfDirection(Vector3Int.forward, conType, ref roomSegment);
            roomData[index] = roomSegment;
        }

        if (DoesRoomExistsWithPosition(target + Vector3Int.left, ref roomData))
        {
            index = GetIndexOfRoomSegmentData(target + Vector3Int.left, ref roomData);

            roomSegment = roomData[index];
            SetConnectionOfDirection(Vector3Int.right, conType, ref roomSegment);
            roomData[index] = roomSegment;
        }

        if (DoesRoomExistsWithPosition(target + Vector3Int.right, ref roomData))
        {
            index = GetIndexOfRoomSegmentData(target + Vector3Int.right, ref roomData);

            roomSegment = roomData[index];
            SetConnectionOfDirection(Vector3Int.left, conType, ref roomSegment);
            roomData[index] = roomSegment;
        }
    }


    public static void AddRoomSegmentToCollection(RoomSegmentData roomSegment, ref List<RoomSegmentData> roomData)
    {
        if (!DoesRoomExistsWithPosition(roomSegment.Position, ref roomData))
        {
            roomData.Add(roomSegment);
            return;
        }

        Debug.LogWarning("Room segment already exists!");
        throw new Exception("Room segment already exists!");
    }

    public static int GetIndexOfRoomSegmentData(Vector3Int pos, ref List<RoomSegmentData> roomData)
    {
        for (int i = 0; i < roomData.Count; i++)
        {
            if (roomData[i].Position == pos)
            {
                return i;
            }
        }

        return -1;
    }

    public static bool GetRoomDataFromPosition(Vector3Int targetPos, out RoomSegmentData rRoomSegment, ref List<RoomSegmentData> roomData)
    {
        rRoomSegment = new();

        foreach (var roomSegment in roomData)
        {
            if (roomSegment.Position != targetPos) continue;

            rRoomSegment = roomSegment;
            return true;
        }

        return false;
    }

    public static bool DoesRoomExistsWithPosition(Vector3Int targetPos, ref List<RoomSegmentData> roomData)
    {
        foreach (var roomSegment in roomData)
        {
            if (roomSegment.Position != targetPos) continue;

            return true;
        }

        return false;
    }

    public static void RemoveRoomSegment(Vector3Int targetPos, ref List<RoomSegmentData> roomData)
    {
        if (roomData.Count <= 1)
        {
            Debug.LogError("There must be at least one room segment!");
            return;
        }

        RoomSegmentData segmentData = new();
        int index;


        if (DoesRoomExistsWithPosition(targetPos + Vector3Int.forward, ref roomData))
        {
            index = GetIndexOfRoomSegmentData(targetPos + Vector3Int.forward, ref roomData);

            segmentData = roomData[index];
            SetConnectionOfDirection(Vector3Int.back, RoomConnectionType.None, ref segmentData);
            roomData[index] = segmentData;
        }

        if (DoesRoomExistsWithPosition(targetPos + Vector3Int.back, ref roomData))
        {
            index = GetIndexOfRoomSegmentData(targetPos + Vector3Int.back, ref roomData);

            segmentData = roomData[index];
            SetConnectionOfDirection(Vector3Int.forward, RoomConnectionType.None, ref segmentData);
            roomData[index] = segmentData;
        }

        if (DoesRoomExistsWithPosition(targetPos + Vector3Int.left, ref roomData))
        {
            index = GetIndexOfRoomSegmentData(targetPos + Vector3Int.left, ref roomData);

            segmentData = roomData[index];
            SetConnectionOfDirection(Vector3Int.right, RoomConnectionType.None, ref segmentData);
            roomData[index] = segmentData;
        }

        if (DoesRoomExistsWithPosition(targetPos + Vector3Int.right, ref roomData))
        {
            index = GetIndexOfRoomSegmentData(targetPos + Vector3Int.right, ref roomData);

            segmentData = roomData[index];
            SetConnectionOfDirection(Vector3Int.left, RoomConnectionType.None, ref segmentData);
            roomData[index] = segmentData;
        }

        if (GetRoomDataFromPosition(targetPos, out segmentData, ref roomData))
        {
            roomData.Remove(segmentData);
            Debug.Log("Successfully removed room segment!");
        }
    }


    public static void RemoveAllRooms(ref List<RoomSegmentData> roomSegmentData)
    {
        roomSegmentData.Clear();

        roomSegmentData = new List<RoomSegmentData>()
        {
            new RoomSegmentData(Vector3Int.zero)
        };

        Debug.Log("Successfully cleared all room segments!");
    }

    public static Vector3Int ConvertWorldPosToLocalGrid(Vector3 v, float scale)
    {
        v /= scale;
        return new(Mathf.FloorToInt(v.x), Mathf.FloorToInt(v.y), Mathf.FloorToInt(v.z));
    }
}

