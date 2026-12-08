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


    public void SetConnectionOfDirection(Vector3Int connectionDirection, RoomConnectionType rct)
    {
        if (connectionDirection.z > 0)
        {
            ForwardConType = rct;
        }
        else if (connectionDirection.z < 0)
        {
            BackConType = rct;
        }

        else if (connectionDirection.x > 0)
        {
            RightConType = rct;
        }
        else if (connectionDirection.x < 0)
        {
            LeftConType = rct;
        }

        else if (connectionDirection.y > 0)
        {
            UpConType = rct;
        }
        else if (connectionDirection.y < 0)
        {
            DownConType = rct;
        }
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
    public const float k_Scale = 16f;

    public List<RoomSegmentData> RoomShape = new List<RoomSegmentData>()
    {
        {new(Vector3Int.zero)},
    };



    public void AddNewRoomSegmentNextToSegment(Vector3Int targetRoomSegment, Vector3Int connectionDirection)
    {
        if (DoesRoomExistsWithPosition(targetRoomSegment + connectionDirection))
        {
            Debug.LogError($"There already is a segment there!");
            return;
        }

        if (!DoesRoomExistsWithPosition(targetRoomSegment))
        {
            Debug.LogError($"No room with position of {targetRoomSegment}!");
            return;
        }

        int index = GetIndexOfRoomSegmentData(targetRoomSegment);

        RoomSegmentData roomData = RoomShape[index];

        roomData.SetConnectionOfDirection(connectionDirection, RoomConnectionType.Room);

        RoomShape[index] = roomData;

        roomData = new(targetRoomSegment + connectionDirection);
        // roomData.SetConnectionOfDirection(-connectionDirection, RoomConnectionType.Room);

        RoomShape.Add(roomData);

        ConnectToSurroundingRooms(targetRoomSegment + connectionDirection);

        UpdateSurroundingRooms(targetRoomSegment + connectionDirection, RoomConnectionType.Room);



        Debug.Log("Successfully added another room segment!");



    }

    public void ConnectToSurroundingRooms(Vector3Int target)
    {
        int targetIndex = GetIndexOfRoomSegmentData(target);
        RoomSegmentData targetRoomData = RoomShape[targetIndex];

        if (DoesRoomExistsWithPosition(target + Vector3Int.forward))
        {
            targetRoomData.ForwardConType = RoomConnectionType.Room;
        }

        if (DoesRoomExistsWithPosition(target + Vector3Int.back))
        {
            targetRoomData.BackConType = RoomConnectionType.Room;
        }

        if (DoesRoomExistsWithPosition(target + Vector3Int.left))
        {
            targetRoomData.LeftConType = RoomConnectionType.Room;
        }

        if (DoesRoomExistsWithPosition(target + Vector3Int.right))
        {
            targetRoomData.RightConType = RoomConnectionType.Room;
        }

        if (DoesRoomExistsWithPosition(target + Vector3Int.up))
        {
            targetRoomData.UpConType = RoomConnectionType.Room;
        }

        if (DoesRoomExistsWithPosition(target + Vector3Int.down))
        {
            targetRoomData.DownConType = RoomConnectionType.Room;
        }

        RoomShape[targetIndex] = targetRoomData;
    }

    public void UpdateSurroundingRooms(Vector3Int target, RoomConnectionType conType)
    {
        int index;
        RoomSegmentData roomData;

        if (DoesRoomExistsWithPosition(target + Vector3Int.forward))
        {
            index = GetIndexOfRoomSegmentData(target + Vector3Int.forward);

            roomData = RoomShape[index];
            roomData.SetConnectionOfDirection(Vector3Int.back, conType);
            RoomShape[index] = roomData;
        }

        if (DoesRoomExistsWithPosition(target + Vector3Int.back))
        {
            index = GetIndexOfRoomSegmentData(target + Vector3Int.back);

            roomData = RoomShape[index];
            roomData.SetConnectionOfDirection(Vector3Int.forward, conType);
            RoomShape[index] = roomData;
        }

        if (DoesRoomExistsWithPosition(target + Vector3Int.left))
        {
            index = GetIndexOfRoomSegmentData(target + Vector3Int.left);

            roomData = RoomShape[index];
            roomData.SetConnectionOfDirection(Vector3Int.right, conType);
            RoomShape[index] = roomData;
        }

        if (DoesRoomExistsWithPosition(target + Vector3Int.right))
        {
            index = GetIndexOfRoomSegmentData(target + Vector3Int.right);

            roomData = RoomShape[index];
            roomData.SetConnectionOfDirection(Vector3Int.left, conType);
            RoomShape[index] = roomData;
        }
    }

    public void RemoveRoomSegment(Vector3Int targetPos)
    {
        if (RoomShape.Count <= 1)
        {
            Debug.LogError("There must be at least one room segment!");
            return;
        }

        RoomSegmentData roomData = new();
        int index;


        if (DoesRoomExistsWithPosition(targetPos + Vector3Int.forward))
        {
            index = GetIndexOfRoomSegmentData(targetPos + Vector3Int.forward);

            roomData = RoomShape[index];
            roomData.SetConnectionOfDirection(Vector3Int.back, RoomConnectionType.None);
            RoomShape[index] = roomData;
        }

        if (DoesRoomExistsWithPosition(targetPos + Vector3Int.back))
        {
            index = GetIndexOfRoomSegmentData(targetPos + Vector3Int.back);

            roomData = RoomShape[index];
            roomData.SetConnectionOfDirection(Vector3Int.forward, RoomConnectionType.None);
            RoomShape[index] = roomData;
        }

        if (DoesRoomExistsWithPosition(targetPos + Vector3Int.left))
        {
            index = GetIndexOfRoomSegmentData(targetPos + Vector3Int.left);

            roomData = RoomShape[index];
            roomData.SetConnectionOfDirection(Vector3Int.right, RoomConnectionType.None);
            RoomShape[index] = roomData;
        }

        if (DoesRoomExistsWithPosition(targetPos + Vector3Int.right))
        {
            index = GetIndexOfRoomSegmentData(targetPos + Vector3Int.right);

            roomData = RoomShape[index];
            roomData.SetConnectionOfDirection(Vector3Int.left, RoomConnectionType.None);
            RoomShape[index] = roomData;
        }

        if (GetRoomDataFromPosition(targetPos, ref roomData))
        {
            RoomShape.Remove(roomData);
            Debug.Log("Successfully removed room segment!");
        }
    }

    public void AddRoomSegment(RoomSegmentData room)
    {
        if (!DoesRoomExistsWithPosition(room.Position))
        {
            RoomShape.Add(room);
            return;
        }

        Debug.LogWarning("Room segment already exists!");
        throw new Exception("Room segment already exists!");
    }

    public int GetIndexOfRoomSegmentData(Vector3Int pos)
    {
        for (int i = 0; i < RoomShape.Count; i++)
        {
            if (RoomShape[i].Position == pos)
            {
                return i;
            }
        }

        return -1;
    }

    public bool GetRoomDataFromPosition(Vector3Int targetPos, ref RoomSegmentData rRoomData)
    {
        rRoomData = new();

        foreach (var roomData in RoomShape)
        {
            if (roomData.Position != targetPos) continue;

            rRoomData = roomData;
            return true;
        }

        return false;
    }

    public bool DoesRoomExistsWithPosition(Vector3Int targetPos)
    {
        foreach (var roomData in RoomShape)
        {
            if (roomData.Position != targetPos) continue;

            return true;
        }

        return false;
    }

    public void RemoveAllRooms()
    {
        RoomShape.Clear();

        RoomShape = new List<RoomSegmentData>()
        {
            new RoomSegmentData(Vector3Int.zero)
        };

        Debug.Log("Successfully cleared all room segments!");
    }

    void OnValidate()
    {
        if (RoomShape.Count <= 0)
        {
            Debug.LogWarning("Make sure there is at least one room left!");
            RoomShape = new List<RoomSegmentData>()
            {
                new RoomSegmentData(Vector3Int.zero)
            };
        }
    }

    public static Vector3Int ConvertWorldPosToLocalGrid(Vector3 v)
    {
        v /= k_Scale;
        return new(Mathf.FloorToInt(v.x), Mathf.FloorToInt(v.y), Mathf.FloorToInt(v.z));
    }

    public static Quaternion ConvertDirectionToRotation(Vector3Int v)
    {
        if (v.z > 0)
        {
            return Quaternion.Euler(0, 0, 0);
        }
        else if (v.z < 0)
        {
            return Quaternion.Euler(0, 180, 0);
        }
        else if (v.x > 0)
        {
            return Quaternion.Euler(0, 90, 0);
        }
        else if (v.x < 0)
        {
            return Quaternion.Euler(0, 270, 0);
        }
        else if (v.y > 0)
        {
            return Quaternion.Euler(90, 0, 0);
        }
        else if (v.y < 0)
        {
            return Quaternion.Euler(-90, 0, 0);
        }

        return Quaternion.identity;
    }
}
