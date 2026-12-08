using UnityEngine;
using UnityEngine.Rendering;

namespace Y2555.World
{
    /// <summary>
    /// Rendert den prozeduralen Himmel in eine kleine Cubemap und setzt sie als
    /// Standard-Spiegelung. Damit stimmen Spiegelungen zu jeder Tageszeit.
    /// </summary>
    [ExecuteAlways]
    public class SkyReflection : MonoBehaviour
    {
        public Material skyMaterial;
        public int resolution = 128;
        public float interval = 1.5f;

        RenderTexture cube;
        Mesh cubeMesh;
        CommandBuffer cmd;
        float timer;
        static readonly int NoDiscId = Shader.PropertyToID("_Y2555_SkyNoDisc");

        static readonly Vector3[] Forward = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
        static readonly Vector3[] Up = { Vector3.down, Vector3.down, Vector3.forward, Vector3.back, Vector3.down, Vector3.down };

        void OnEnable()
        {
            Render();
        }

        void OnDisable()
        {
            if (cube != null)
            {
                if (RenderSettings.customReflectionTexture == cube) RenderSettings.customReflectionTexture = null;
                cube.Release();
                DestroyImmediate(cube);
                cube = null;
            }
        }

        void Update()
        {
            timer += Application.isPlaying ? Time.unscaledDeltaTime : 0f;
            if (timer >= interval)
            {
                timer = 0f;
                Render();
            }
        }

        public void Render()
        {
            if (skyMaterial == null) return;
            if (cube == null || cube.width != resolution)
            {
                if (cube != null) { cube.Release(); DestroyImmediate(cube); }
                cube = new RenderTexture(resolution, resolution, 0, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear)
                {
                    dimension = TextureDimension.Cube,
                    useMipMap = true,
                    autoGenerateMips = false,
                    filterMode = FilterMode.Trilinear,
                    name = "Y2555 Himmelsspiegelung",
                    hideFlags = HideFlags.HideAndDontSave
                };
                cube.Create();
            }
            if (cubeMesh == null) cubeMesh = BuildCube();
            if (cmd == null) cmd = new CommandBuffer { name = "Y2555 Himmelsspiegelung" };

            cmd.Clear();
            cmd.SetGlobalFloat(NoDiscId, 1f);
            Matrix4x4 proj = GL.GetGPUProjectionMatrix(Matrix4x4.Perspective(90f, 1f, 0.1f, 10f), true);
            for (int f = 0; f < 6; f++)
            {
                cmd.SetRenderTarget(cube, 0, (CubemapFace)f);
                cmd.ClearRenderTarget(false, true, Color.black);
                Matrix4x4 view = Matrix4x4.LookAt(Vector3.zero, Forward[f], Up[f]).inverse;
                view = Matrix4x4.Scale(new Vector3(1, 1, -1)) * view;
                cmd.SetViewProjectionMatrices(view, proj);
                cmd.DrawMesh(cubeMesh, Matrix4x4.identity, skyMaterial, 0, 0);
            }
            cmd.SetGlobalFloat(NoDiscId, 0f);
            cmd.GenerateMips(cube);
            Graphics.ExecuteCommandBuffer(cmd);

            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture = cube;
        }

        static Mesh BuildCube()
        {
            var m = new Mesh { name = "Himmelswürfel", hideFlags = HideFlags.HideAndDontSave };
            m.vertices = new[]
            {
                new Vector3(-1,-1,-1), new Vector3(1,-1,-1), new Vector3(1,1,-1), new Vector3(-1,1,-1),
                new Vector3(-1,-1,1), new Vector3(1,-1,1), new Vector3(1,1,1), new Vector3(-1,1,1)
            };
            m.triangles = new[]
            {
                0,2,1, 0,3,2, 1,2,6, 1,6,5, 5,6,7, 5,7,4, 4,7,3, 4,3,0, 3,7,6, 3,6,2, 4,0,1, 4,1,5
            };
            return m;
        }
    }
}
