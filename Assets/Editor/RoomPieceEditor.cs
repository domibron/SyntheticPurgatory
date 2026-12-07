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

            switch (roomSegmentData.ForwardConType)
            {
                case RoomConnectionType.None:
                    if (Handles.Button(
                    roomCenter + (Vector3.forward + (Vector3.up * 0.2f)) * halfScale,
                    Quaternion.identity,
                    quarterScale,
                    quarterScale,
                    Handles.ConeHandleCap
                    ))
                    {

                        // serializedObject.Update();
                        Undo.RecordObject(roomInfo, "Add room segment.");


                        roomSegmentData.LeftConType = RoomConnectionType.Door;
                        roomSegmentData.RightConType = RoomConnectionType.Door;

                        roomInfo.RoomShape[i] = roomSegmentData;
                        roomInfo.AddNewRoomSegmentNextToSegment(roomSegmentData.Position, Vector3Int.forward);


                        EditorUtility.SetDirty(roomInfo);
                        PrefabUtility.RecordPrefabInstancePropertyModifications(roomInfo);
                        // serializedObject.ApplyModifiedProperties();

                        SceneView.RepaintAll();
                        Repaint();
                    }

                    Handles.color = Color.red;
                    Handles.color = Color.white;
                    if (Handles.Button(
                    roomCenter + (Vector3.forward + (Vector3.down * 0.2f)) * halfScale,
                    Quaternion.identity,
                    quarterScale,
                    quarterScale,
                    Handles.ConeHandleCap
                    ))
                    {
                        // roomInfo.AddNewRoomSegmentNextToSegment(roomSegment.Position, Vector3Int.forward);
                    }
                    break;

                case RoomConnectionType.Door:
                    if (Handles.Button(
                    roomCenter + Vector3.forward * halfScale,
                    Quaternion.identity,
                    quarterScale,
                    quarterScale,
                    Handles.CubeHandleCap
                    ))
                    {

                    }
                    break;

                case RoomConnectionType.Room:
                    if (Handles.Button(
                    roomCenter + Vector3.forward * halfScale,
                    Quaternion.identity,
                    quarterScale,
                    quarterScale,
                    Handles.RectangleHandleCap
                    ))
                    {
                        // serializedObject.Update();

                        Undo.RecordObject(roomInfo, "Remove room segment.");

                        roomInfo.RemoveRoomSegment(roomSegmentData.Position + Vector3Int.forward);

                        EditorUtility.SetDirty(roomInfo);
                        PrefabUtility.RecordPrefabInstancePropertyModifications(roomInfo);
                        // serializedObject.ApplyModifiedProperties();

                        SceneView.RepaintAll();
                        Repaint();
                    }
                    break;
            }
        }



        // if (Handles.Button(
        // roomInfo.transform.position,
        // Quaternion.identity,
        // 5f,
        // 5f,
        // Handles.ConeHandleCap
        // ))
        // {
        //     // use before to store prev state before modifying for undo support.
        //     // Undo.RecordObject(obj, "Change My Object");

        //     // after modification.
        //     //EditorUtility.SetDirty(obj);
        // }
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
