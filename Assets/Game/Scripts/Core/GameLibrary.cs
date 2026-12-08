using System.Collections.Generic;
using UnityEngine;

namespace Y2555.Core
{
    /// <summary>
    /// Zentrale Bibliothek aller zur Laufzeit erzeugten Dinge: Effekte, Klänge, Prefabs, Symbole.
    /// Wird von den Editor-Generatoren gefüllt und liegt unter Resources/Bibliothek.
    /// </summary>
    public class GameLibrary : ScriptableObject
    {
        [System.Serializable] public class PrefabEntry { public string name; public GameObject prefab; }
        [System.Serializable] public class ClipEntry { public string name; public AudioClip[] clips; public float volume = 1f; public float pitchVariation = 0.06f; public float range = 60f; }
        [System.Serializable] public class SpriteEntry { public string name; public Sprite sprite; }
        [System.Serializable] public class MaterialEntry { public string name; public Material material; }

        public List<PrefabEntry> prefabs = new List<PrefabEntry>();
        public List<ClipEntry> clips = new List<ClipEntry>();
        public List<SpriteEntry> sprites = new List<SpriteEntry>();
        public List<MaterialEntry> materials = new List<MaterialEntry>();
        public Font font;
        public Font fontBold;

        static GameLibrary instance;
        Dictionary<string, GameObject> prefabMap;
        Dictionary<string, ClipEntry> clipMap;
        Dictionary<string, Sprite> spriteMap;
        Dictionary<string, Material> materialMap;

        public static GameLibrary Instance
        {
            get
            {
                if (instance == null) instance = Resources.Load<GameLibrary>("Bibliothek");
                return instance;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => instance = null;

        public static GameObject Prefab(string name)
        {
            var lib = Instance;
            if (lib == null) return null;
            if (lib.prefabMap == null)
            {
                lib.prefabMap = new Dictionary<string, GameObject>();
                foreach (var e in lib.prefabs) if (e.prefab != null) lib.prefabMap[e.name] = e.prefab;
            }
            lib.prefabMap.TryGetValue(name, out var p);
            return p;
        }

        public static ClipEntry Clip(string name)
        {
            var lib = Instance;
            if (lib == null) return null;
            if (lib.clipMap == null)
            {
                lib.clipMap = new Dictionary<string, ClipEntry>();
                foreach (var e in lib.clips) lib.clipMap[e.name] = e;
            }
            lib.clipMap.TryGetValue(name, out var c);
            return c;
        }

        public static Sprite Sprite(string name)
        {
            var lib = Instance;
            if (lib == null) return null;
            if (lib.spriteMap == null)
            {
                lib.spriteMap = new Dictionary<string, Sprite>();
                foreach (var e in lib.sprites) if (e.sprite != null) lib.spriteMap[e.name] = e.sprite;
            }
            lib.spriteMap.TryGetValue(name, out var s);
            return s;
        }

        public static Material Material(string name)
        {
            var lib = Instance;
            if (lib == null) return null;
            if (lib.materialMap == null)
            {
                lib.materialMap = new Dictionary<string, Material>();
                foreach (var e in lib.materials) if (e.material != null) lib.materialMap[e.name] = e.material;
            }
            lib.materialMap.TryGetValue(name, out var m);
            return m;
        }

        public void SetPrefab(string name, GameObject prefab)
        {
            var e = prefabs.Find(x => x.name == name);
            if (e == null) prefabs.Add(new PrefabEntry { name = name, prefab = prefab }); else e.prefab = prefab;
        }

        public void SetClips(string name, AudioClip[] list, float volume, float pitchVariation, float range)
        {
            var e = clips.Find(x => x.name == name);
            if (e == null) { e = new ClipEntry { name = name }; clips.Add(e); }
            e.clips = list; e.volume = volume; e.pitchVariation = pitchVariation; e.range = range;
        }

        public void SetSprite(string name, Sprite sprite)
        {
            var e = sprites.Find(x => x.name == name);
            if (e == null) sprites.Add(new SpriteEntry { name = name, sprite = sprite }); else e.sprite = sprite;
        }

        public void SetMaterial(string name, Material material)
        {
            var e = materials.Find(x => x.name == name);
            if (e == null) materials.Add(new MaterialEntry { name = name, material = material }); else e.material = material;
        }
    }


    public class FxReturn : MonoBehaviour
    {
        string poolName;
        float left;

        public void Arm(string name, float life) { poolName = name; left = life; }

        void Update()
        {
            left -= Time.deltaTime;
            if (left <= 0f) Fx.Return(poolName, gameObject);
        }
    }
}
