using System;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Visual editor for <b><see cref="RoomInformation"/></b> to allow designers to mark the room segments quickly and effortlessly.
/// </summary>
[CustomEditor(typeof(RoomInformation))]
[CanEditMultipleObjects]
public class RoomPieceEditor : Editor
{


    public void OnSceneGUI()
    {
        RoomInformation roomInfo = (RoomInformation)target;

        Matrix4x4 mat = Handles.matrix;
        Handles.matrix = roomInfo.transform.localToWorldMatrix;

        // PrefabUtility.IsPartOfAnyPrefab(t.gameObject); 

        Vector3 rootPos = roomInfo.transform.position;

        float halfScale = RoomInformation.k_UnitToMeters / 2f;
        float quarterScale = halfScale / 2f;

        // Vector3 rootPosWithOffset = rootPos + (new Vector3(1, 1, 1) * halfScale);
        Vector3 rootPosWithOffset = new Vector3(1, 1, 1) * halfScale;


        for (int i = 0; i < roomInfo.RoomData.Count; i++)
        {
            if (i >= roomInfo.RoomData.Count)
            {
                break;
            }

            RoomSegmentData roomSegmentData = roomInfo.RoomData[i];

            Vector3 roomCenter = rootPosWithOffset + ((Vector3)roomSegmentData.Position * RoomInformation.k_UnitToMeters);


            Handles.DrawWireCube(rootPosWithOffset + ((Vector3)roomSegmentData.Position * RoomInformation.k_UnitToMeters), Vector3.one * RoomInformation.k_UnitToMeters);


            Handles.zTest = UnityEngine.Rendering.CompareFunction.LessEqual;
            if (Handles.Button(
                roomCenter,
                Quaternion.identity,
                quarterScale,
                quarterScale,
                Handles.CubeHandleCap
                ))
            {

                Modify(roomInfo, "Remove room segment.", () =>
                {
                    RoomInformationModificationUtil.RemoveRoomSegment(roomSegmentData.Position, ref roomInfo.RoomData);
                    roomInfo.RecalculateBounds();
                });
            }

            DrawButtons(roomSegmentData.ForwardConType, Vector3Int.forward, roomCenter, RoomInformation.k_UnitToMeters, roomInfo, i);
            DrawButtons(roomSegmentData.BackConType, Vector3Int.back, roomCenter, RoomInformation.k_UnitToMeters, roomInfo, i);


            DrawButtons(roomSegmentData.LeftConType, Vector3Int.left, roomCenter, RoomInformation.k_UnitToMeters, roomInfo, i);
            DrawButtons(roomSegmentData.RightConType, Vector3Int.right, roomCenter, RoomInformation.k_UnitToMeters, roomInfo, i);


        }

        Handles.matrix = mat;
    }

    private void DrawButtons(RoomConnectionType conType, Vector3Int direction, Vector3 roomCenter, float scale, RoomInformation roomInfo, int index)
    {
        if (index >= roomInfo.RoomData.Count) return;

        RoomSegmentData roomSegmentData = roomInfo.RoomData[index];


        switch (conType)
        {
            case RoomConnectionType.None:

                // DOOR
                if (Handles.Button(
                    roomCenter + (((Vector3)direction + (Vector3.down * 0.2f)) * (scale / 2f)),
                    Quaternion.FromToRotation(Vector3.forward, (Vector3)direction),
                    scale / 4f,
                    scale / 4f,
                    Handles.CubeHandleCap
                ))
                {
                    Modify(roomInfo, "Added room door to segment.", () =>
                    {
                        RoomInformationModificationUtil.SetConnectionOfDirection(direction, RoomConnectionType.Door, ref roomSegmentData);
                        roomInfo.RoomData[index] = roomSegmentData;
                    });
                }


                // ROOM
                if (Handles.Button(
                roomCenter + ((Vector3)direction + (Vector3.up * 0.4f)) * (scale / 2f),
                Quaternion.FromToRotation(Vector3.forward, (Vector3)direction),
                scale / 4f,
                scale / 4f,
                Handles.ConeHandleCap
                ))
                {
                    Modify(roomInfo, "Added room segment.", () =>
                    {
                        roomInfo.RoomData[index] = roomSegmentData;
                        RoomInformationModificationUtil.AddNewRoomSegmentNextToSegment(roomSegmentData.Position, direction, ref roomInfo.RoomData);
                        roomInfo.RecalculateBounds();
                    });
                }

                break;


            case RoomConnectionType.Door:
                if (Handles.Button(
                roomCenter + (Vector3)direction * (scale / 2f),
                Quaternion.FromToRotation(Vector3.forward, (Vector3)direction),
                scale / 4f,
                scale / 4f,
                Handles.RectangleHandleCap
                ))
                {
                    Modify(roomInfo, "Removed room door to segment.", () =>
                    {
                        RoomInformationModificationUtil.SetConnectionOfDirection(direction, RoomConnectionType.None, ref roomSegmentData);
                        roomInfo.RoomData[index] = roomSegmentData;
                    });
                }
                break;
        }
    }

    private void Modify(UnityEngine.Object target, string nameOfChange, Action action)
    {
        Undo.RecordObject(target, nameOfChange);

        action?.Invoke();

        EditorUtility.SetDirty(target);
        PrefabUtility.RecordPrefabInstancePropertyModifications(target);
    }

    public override void OnInspectorGUI()
    {
        RoomInformation t = (RoomInformation)target;

        if (GUILayout.Button("Clear list", new GUIStyle("button")
        {
            fontSize = 20,

        }, new GUILayoutOption[]
        {
            GUILayout.Height(40f),
        }))
        {
            RoomInformationModificationUtil.RemoveAllRooms(ref t.RoomData);
            t.RecalculateBounds();
        }

        DrawDefaultInspector();
    }
}
