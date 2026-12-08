using System;
using UnityEngine;

namespace Y2555.Core
{
    public enum Disposition { Neutral, Friendly, Hostile }

    public struct DamageInfo
    {
        public float amount;
        public Vector3 point;
        public Vector3 direction;
        public GameObject source;
        public bool fromPlayer;
        public bool explosive;
        public Collider collider;
    }

    public interface IDamageable
    {
        bool IsAlive { get; }
        void Damage(DamageInfo info);
    }

    /// <summary>Eingabe als Absicht – Tastatur/Maus heute, VR-Controller später.</summary>
    public interface IPlayerInput
    {
        Vector2 Move { get; }
        Vector2 Look { get; }
        bool Sprint { get; }
        bool Crouch { get; }
        bool CrouchPressed { get; }
        bool JumpPressed { get; }
        bool JumpHeld { get; }
        bool Fire { get; }
        bool FirePressed { get; }
        bool Aim { get; }
        bool ReloadPressed { get; }
        bool InteractPressed { get; }
        bool AppeaseHeld { get; }
        bool AppeasePressed { get; }
        bool ThrowPressed { get; }
        bool SendFriendsPressed { get; }
        bool CallMountPressed { get; }
        bool MapPressed { get; }
        bool PausePressed { get; }
        bool HolsterPressed { get; }
        float Scroll { get; }
        int SlotPressed { get; }
        bool Enabled { get; set; }
    }

    /// <summary>Die Sicht des Spielers, getrennt von Körper und Eingabe.</summary>
    public interface IViewRig
    {
        Transform Eye { get; }
        Camera Camera { get; }
        float Yaw { get; set; }
        float Pitch { get; set; }
        void Kick(float pitch, float yaw);
        void Shake(float amplitude, float duration);
        void SetZoom(float factor);
        /// <summary>Begrenzt den Blick (z. B. im Sitz des THUNDERHEAD). null hebt die Begrenzung auf.</summary>
        void SetLimits(Transform reference, float yawRange, float pitchUp, float pitchDown);
        void ClearLimits();
    }

    public interface IInteractable
    {
        /// <summary>Kurzname des Symbols (Hand, Sitz, Kapsel, Luke …).</summary>
        string Icon { get; }
        Vector3 IconPosition { get; }
        float Range { get; }
        bool CanInteract(GameObject actor);
        void Interact(GameObject actor);
    }

    /// <summary>Lose Kopplung zwischen den Systemen.</summary>
    public static class GameEvents
    {
        /// <summary>Lärm in der Welt: Position, Reichweite, Verursacher. Kampflärm verscheucht Tiere und weckt Wachen.</summary>
        public static event Action<Vector3, float, GameObject> Noise;
        /// <summary>Ein Roboter wurde zerstört: Opfer, Täter, ob der Spieler es war.</summary>
        public static event Action<GameObject, GameObject, bool> RobotDestroyed;
        /// <summary>Der Spieler hat auf einen Roboter geschossen (auch ohne Abschuss).</summary>
        public static event Action<GameObject> PlayerAttackedRobot;
        public static event Action PlayerDied;
        public static event Action PlayerRespawned;
        public static event Action<float> PlayerDamaged;
        /// <summary>Kurzer Satz eines Roboters: Sprecher, Text.</summary>
        public static event Action<Transform, string> Spoken;
        public static event Action<bool> CombatChanged;

        public static void RaiseNoise(Vector3 pos, float radius, GameObject source) => Noise?.Invoke(pos, radius, source);
        public static void RaiseRobotDestroyed(GameObject victim, GameObject killer, bool byPlayer) => RobotDestroyed?.Invoke(victim, killer, byPlayer);
        public static void RaisePlayerAttackedRobot(GameObject robot) => PlayerAttackedRobot?.Invoke(robot);
        public static void RaisePlayerDied() => PlayerDied?.Invoke();
        public static void RaisePlayerRespawned() => PlayerRespawned?.Invoke();
        public static void RaisePlayerDamaged(float amount) => PlayerDamaged?.Invoke(amount);
        public static void RaiseSpoken(Transform speaker, string text) => Spoken?.Invoke(speaker, text);
        public static void RaiseCombatChanged(bool inCombat) => CombatChanged?.Invoke(inCombat);

        public static void Reset()
        {
            Noise = null; RobotDestroyed = null; PlayerAttackedRobot = null; PlayerDied = null;
            PlayerRespawned = null; PlayerDamaged = null; Spoken = null; CombatChanged = null;
        }
    }

    public static class Layers
    {
        public static readonly int Player = LayerMask.NameToLayer("Spieler");
        public static readonly int Robot = LayerMask.NameToLayer("Roboter");
        public static readonly int World = LayerMask.NameToLayer("Welt");
        public static readonly int Debris = LayerMask.NameToLayer("Truemmer");
        public static readonly int Interaction = LayerMask.NameToLayer("Interaktion");
        public static readonly int Projectile = LayerMask.NameToLayer("Geschoss");
        public static readonly int ViewModel = LayerMask.NameToLayer("Ansichtsmodell");
        public static readonly int Water = LayerMask.NameToLayer("Wasser");
        /// <summary>Energieschilde: halten fremde Schüsse auf, die des Spielers gehen hindurch.</summary>
        public static readonly int Shield = LayerMask.NameToLayer("Schild");

        public static int Mask(params int[] layers)
        {
            int m = 0;
            foreach (int l in layers) if (l >= 0) m |= 1 << l;
            return m;
        }

        /// <summary>Alles Feste, worauf man stehen und woran Geschosse einschlagen.</summary>
        public static int Solid => Mask(World, 0, Shield);
        public static int Shootable => Mask(World, 0, Robot, Debris, Interaction);
        public static int Sight => Mask(World, 0);
    }

    /// <summary>Zentrale Verweise der laufenden Partie.</summary>
    public static class Game
    {
        public static GameObject Player;
        public static IViewRig View;
        public static IPlayerInput Input;
        public static bool Paused;

        public static Vector3 PlayerPosition => Player != null ? Player.transform.position : Vector3.zero;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Player = null; View = null; Input = null; Paused = false;
            GameEvents.Reset();
        }
    }
}
