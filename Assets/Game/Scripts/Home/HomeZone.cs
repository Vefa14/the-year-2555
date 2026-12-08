using UnityEngine;
using Y2555.Audio;
using Y2555.Core;

namespace Y2555.Home
{
    /// <summary>Das Innere der Hütte: wer drinnen ist, hört das Feuer und den Raum, die Welt draußen wird leiser.</summary>
    public class HomeZone : MonoBehaviour
    {
        /// <summary>0 = draußen, 1 = im Haus.</summary>
        public static float Inside { get; private set; }

        public Vector3 size = new Vector3(16f, 5f, 8f);
        public Vector3 centre = new Vector3(0f, 2f, -2f);
        public Transform hearth;

        AudioSource fire, room;

        void OnDisable() { Inside = 0f; }

        void Update()
        {
            Vector3 local = transform.InverseTransformPoint(Game.PlayerPosition) - centre;
            bool inside = Game.Player != null && Mathf.Abs(local.x) < size.x * 0.5f && Mathf.Abs(local.y) < size.y * 0.5f && Mathf.Abs(local.z) < size.z * 0.5f;
            Inside = Mathf.MoveTowards(Inside, inside ? 1f : 0f, Time.deltaTime * 1.6f);
            bool near = (Game.PlayerPosition - transform.position).sqrMagnitude < 60f * 60f;
            if (near && fire == null && hearth != null) fire = Sfx.Loop(hearth.gameObject, "Kaminfeuer", 0.55f, 1f);
            if (near && room == null) room = Sfx.Loop(gameObject, "Wohnraum", 0f, 0f);
            if (room != null) room.volume = Inside * 0.35f;
        }
    }
}
