using System;
using MochiGrove.TitanMission.Integration;
using UnityEngine;

namespace MochiGrove.TitanMission.Editor
{
    public static partial class TitanMissionAuthoring
    {
        private static void SetPortraitCameras(ForestPilotProbe probe, ForestPilotTerrain source, ForestPilotTerrain pilot)
        {
            Fields(probe, fields =>
            {
                var poses = fields.FindProperty("portraitCameras");
                poses.arraySize = 7;
                var above = Elevated(new Vector2(2051,4804), 270);
                Pose(0, "01-top-down.png", above, Quaternion.Euler(90,0,0), 42);
                GroundPose(1,"02-forest-B.png",new Vector2(2003.3f,4772.2f),new Vector2(2024,4789),1.76f,2.75f);
                GroundPose(2,"03-snow.png",new Vector2(2092,4891),new Vector2(2082,4922),1.75f,2.55f);
                GroundPose(3,"04-ground.png",new Vector2(2029.6f,4733.8f),new Vector2(2039.8f,4736.3f),.49f,.27f);
                GroundPose(4,"05-east-bank.png",new Vector2(2092,4800),new Vector2(2071.2f,4777.5f),1.7f,.5f);
                GroundPose(5,"06-west-bank.png",new Vector2(2066,4771),new Vector2(2088.3f,4794.6f),1.7f,.5f);
                GroundPose(6,"08-canopy-core.png",new Vector2(2001,4795),new Vector2(2013,4815),1.76f,3.2f);

                Vector3 Elevated(Vector2 at, float height) => new(at.x,
                    Mathf.Max(source.Ground(at).y, pilot.Ground(at).y) + height, at.y);

                void GroundPose(int index, string file, Vector2 point, Vector2 look, float height, float targetHeight)
                {
                    var position = Elevated(point,height);
                    var rotation = Quaternion.LookRotation(Elevated(look,targetHeight) - position);
                    Pose(index,file,position,rotation,55);
                }

                void Pose(int index, string file, Vector3 position, Quaternion rotation, float fieldOfView)
                {
                    var row = poses.GetArrayElementAtIndex(index);
                    row.FindPropertyRelative("file").stringValue = file;
                    row.FindPropertyRelative("position").vector3Value = position;
                    row.FindPropertyRelative("rotation").quaternionValue = rotation;
                    row.FindPropertyRelative("fieldOfView").floatValue = fieldOfView;
                }
            });
        }
    }
}
