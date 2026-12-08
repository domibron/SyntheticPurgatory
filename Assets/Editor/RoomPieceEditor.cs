using System;
using UnityEditor;
using UnityEngine;


[CustomEditor(typeof(RoomInformation))]
[CanEditMultipleObjects]
public class RoomPieceEditor : Editor
{
    private SerializedProperty roomSegments;

    void OnEnable()
    {
        roomSegments = serializedObject.FindProperty(nameof(RoomInformation.RoomShape));
    }

    public void OnSceneGUI()
    {

        RoomInformation roomInfo = (RoomInformation)target;

        // PrefabUtility.IsPartOfAnyPrefab(t.gameObject); 

        Vector3 rootPos = roomInfo.transform.position;

        float halfScale = RoomInformation.k_Scale / 2f;
        float quarterScale = halfScale / 2f;

        Vector3 rootPosWithOffset = rootPos + (new Vector3(1, 1, 1) * halfScale);


        for (int i = 0; i < roomInfo.RoomShape.Count; i++)
        {
            if (i >= roomInfo.RoomShape.Count)
            {
                break;
            }

            RoomSegmentData roomSegmentData = roomInfo.RoomShape[i];

            Vector3 roomCenter = rootPosWithOffset + ((Vector3)roomSegmentData.Position * RoomInformation.k_Scale);

            Handles.DrawWireCube(rootPosWithOffset + ((Vector3)roomSegmentData.Position * RoomInformation.k_Scale), Vector3.one * RoomInformation.k_Scale);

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
                    roomInfo.RemoveRoomSegment(roomSegmentData.Position);
                });
            }

            DrawButtons(roomSegmentData.ForwardConType, Vector3Int.forward, roomCenter, RoomInformation.k_Scale, roomInfo, i);
            DrawButtons(roomSegmentData.BackConType, Vector3Int.back, roomCenter, RoomInformation.k_Scale, roomInfo, i);


            DrawButtons(roomSegmentData.LeftConType, Vector3Int.left, roomCenter, RoomInformation.k_Scale, roomInfo, i);
            DrawButtons(roomSegmentData.RightConType, Vector3Int.right, roomCenter, RoomInformation.k_Scale, roomInfo, i);
        }
    }

    private void DrawButtons(RoomConnectionType conType, Vector3Int direction, Vector3 roomCenter, float scale, RoomInformation roomInfo, int index)
    {
        if (index >= roomInfo.RoomShape.Count) return;

        RoomSegmentData roomSegmentData = roomInfo.RoomShape[index];


        switch (conType)
        {
            case RoomConnectionType.None:

                // DOOR
                if (Handles.Button(
                    roomCenter + ((Vector3)direction + (Vector3.down * 0.2f)) * (scale / 2f),
                    Quaternion.identity,
                    scale / 4f,
                    scale / 4f,
                    Handles.CubeHandleCap
                ))
                {
                    // roomInfo.AddNewRoomSegmentNextToSegment(roomSegment.Position, Vector3Int.forward);
                }


                // ROOM
                if (Handles.Button(
                roomCenter + ((Vector3)direction + (Vector3.up * 0.4f)) * (scale / 2f),
                Quaternion.identity,
                scale / 4f,
                scale / 4f,
                Handles.ConeHandleCap
                ))
                {
                    Modify(roomInfo, "Add room segment.", () =>
                    {
                        roomInfo.RoomShape[index] = roomSegmentData;
                        roomInfo.AddNewRoomSegmentNextToSegment(roomSegmentData.Position, direction);
                    });
                }

                break;


            case RoomConnectionType.Door:
                if (Handles.Button(
                roomCenter + (Vector3)direction * (scale / 2f),
                Quaternion.identity,
                scale / 4f,
                scale / 4f,
                Handles.RectangleHandleCap
                ))
                {

                }
                break;

            case RoomConnectionType.Room:

                break;
        }
    }

    private void DrawLogic(UnityEngine.Rendering.CompareFunction compareFunction, Color color, Action drawAction)
    {
        var previousZTest = Handles.zTest;
        var previousColor = Handles.color;

        try
        {
            Handles.zTest = compareFunction;
            Handles.color = color;

            drawAction?.Invoke();
        }
        finally
        {
            Handles.color = previousColor;
            Handles.zTest = previousZTest;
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

        if (GUILayout.Button("Clear list"))
        {
            t.RemoveAllRooms();
        }

        DrawDefaultInspector();
    }
}
