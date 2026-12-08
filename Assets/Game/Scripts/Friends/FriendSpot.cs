using UnityEngine;
using Y2555.Audio;
using Y2555.Core;
using Y2555.Player;
using Y2555.Reputation;
using Y2555.Robots;
using Y2555.Transformation;

namespace Y2555.Friends
{
    /// <summary>Ort, an dem ein Freund wartet. Wer ohne gezogene Waffe herantritt und ihn anspricht, gewinnt ihn.</summary>
    public class FriendSpot : MonoBehaviour, IInteractable
    {
        public Companion companion;
        public string icon = "Roboter";

        public string Icon => icon;
        public Vector3 IconPosition => companion != null ? companion.Robot.EyePosition + Vector3.up * 0.45f : transform.position;
        public float Range => 5.5f;

        void OnEnable() { Interaction.Interactables.Register(this); }
        void OnDisable() { Interaction.Interactables.Unregister(this); }

        public bool CanInteract(GameObject actor) => companion != null && !companion.Joined && companion.Robot.IsAlive;

        public void Interact(GameObject actor)
        {
            if (companion is Atlas atlas && atlas.trapped) { atlas.Free(); return; }
            companion.Robot.Say(companion.greeting, companion.beepSound);
            companion.Join();
            if (RobotNetwork.Instance != null) RobotNetwork.Instance.ReportPeace(transform.position, 4f);
        }
    }
}
