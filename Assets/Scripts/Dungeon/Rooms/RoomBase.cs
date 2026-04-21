using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace Assets.Scripts
{
    public abstract class RoomBase : MonoBehaviour
    {
        [Header("Doors (visual/opening)")]
        public GameObject doorN, doorE, doorS, doorW;

        [Header("Walls (blockers)")]
        public GameObject wallN, wallE, wallS, wallW;

        [HideInInspector] public Vector2Int gridPos;

        public GameObject DoorObject(DoorDir dir) => dir switch
        {
            DoorDir.North => doorN,
            DoorDir.East => doorE,
            DoorDir.South => doorS,
            DoorDir.West => doorW,
            _ => null
        };

        public GameObject WallObject(DoorDir dir) => dir switch
        {
            DoorDir.North => wallN,
            DoorDir.East => wallE,
            DoorDir.South => wallS,
            DoorDir.West => wallW,
            _ => null
        };

        // connected => door ON, wall OFF
        // not connected => door OFF, wall ON
        public void SetConnected(DoorDir dir, bool connected)
        {
            var door = DoorObject(dir);
            var wall = WallObject(dir);
            if (door) door.SetActive(connected);
            if (wall) wall.SetActive(!connected);
        }

        public void ForceDeadEnd(DoorDir openSide)
        {
            SetConnected(DoorDir.North, openSide == DoorDir.North);
            SetConnected(DoorDir.East, openSide == DoorDir.East);
            SetConnected(DoorDir.South, openSide == DoorDir.South);
            SetConnected(DoorDir.West, openSide == DoorDir.West);
        }

        public static DoorDir Opposite(DoorDir dir) => dir switch
        {
            DoorDir.North => DoorDir.South,
            DoorDir.East => DoorDir.West,
            DoorDir.South => DoorDir.North,
            _ => DoorDir.East
        };

        // Default: rooms don’t lock
        public virtual void LockRoom() { }
        public virtual void UnlockRoom() { }
    }
}
