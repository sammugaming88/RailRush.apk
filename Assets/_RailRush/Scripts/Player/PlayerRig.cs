using UnityEngine;

namespace RailRush.Player
{
    /// <summary>Handles to the parts of the procedural runner, so systems do not search the hierarchy.</summary>
    public class PlayerRig : MonoBehaviour
    {
        public Transform VisualRoot;
        public Transform Torso;
        public Transform Head;
        public Transform LeftArm;
        public Transform RightArm;
        public Transform LeftLeg;
        public Transform RightLeg;
        public Transform Jetpack;
        public Transform Flame;
    }
}
