using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Создаёт ночное небо вокруг таверны (360°-сфера, у которой нет краёв и просветов)
/// и лёгкий снег за стёклами. Работает только в Play Mode; сцену менять не нужно.
/// </summary>
public class TavernWindowNight : MonoBehaviour
{
    private const string SkyTexturePath = "TavernWindowNight/TavernNightSky360";
    private const string SnowTexturePath = "TavernWindowNight/TavernSnowflake";
    private const float SkyDomeRadius = 80f;
    private const int SkyLongitudeSegments = 96;
    private const int SkyLatitudeSegments = 48;

    private Transform skyDome;
    private Transform skyCamera;

    private class WindowInfo
    {
        public Transform root;
        public Vector3 center;
        public Vector3 normal;
        public Vector3 outward;
        public float width;
        public float height;
        public float maxExtent;
        public float area;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        TavernWindowNight[] existing =
            UnityEngine.Object.FindObjectsByType<TavernWindowNight>(FindObjectsInactive.Exclude);
        if (existing.Length > 0) return;

        GameObject host = new GameObject("TavernWindowNight");
        host.AddComponent<TavernWindowNight>();
    }

    private void Start()
    {
        Renderer[] renderers =
            UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude);

        Dictionary<Transform, List<Renderer>> windows = new Dictionary<Transform, List<Renderer>>();

        foreach (Renderer renderer in renderers)
        {
            if (!IsWindowGlass(renderer)) continue;

            Transform windowRoot = FindWindowRoot(renderer.transform);
            if (windowRoot == null) continue;

            if (!windows.TryGetValue(windowRoot, out List<Renderer> glassList))
            {
                glassList = new List<Renderer>();
                windows.Add(windowRoot, glassList);
            }
            glassList.Add(renderer);
        }

        if (windows.Count == 0)
        {
            Destroy(gameObject);
            return;
        }

        Camera cam = Camera.main;
        if (cam == null)
            cam = UnityEngine.Object.FindFirstObjectByType<Camera>();

        Vector3 interiorPoint = cam != null ? cam.transform.position : transform.position;

        List<WindowInfo> windowInfos = new List<WindowInfo>();
        foreach (KeyValuePair<Transform, List<Renderer>> pair in windows)
        {
            WindowInfo info = BuildWindowInfo(pair.Key, pair.Value, interiorPoint);
            if (info != null)
                windowInfos.Add(info);
        }

        if (windowInfos.Count == 0)
        {
            Destroy(gameObject);
            return;
        }

        Material skyMaterial = CreateSkyMaterial();
        if (skyMaterial != null && cam != null)
        {
            Vector3 moonOutward = ChooseMoonDirection(windowInfos);
            CreateSkyDome(cam, moonOutward, skyMaterial);
        }
        else
        {
            Debug.LogWarning("[TavernWindowNight] Не найдено небо/шейдер или камера — ночной фон не создан.");
        }

        Material snowMaterial = CreateSnowMaterial();
        if (snowMaterial != null)
        {
            foreach (WindowInfo info in windowInfos)
                CreateSnow(info, snowMaterial);
        }
    }

    private void LateUpdate()
    {
        if (skyDome == null || skyCamera == null) return;
        skyDome.position = skyCamera.position;
    }

    private Material CreateSkyMaterial()
    {
        Texture2D skyTexture = Resources.Load<Texture2D>(SkyTexturePath);
        Shader unlitShader = Shader.Find("Universal Render Pipeline/Unlit");
        if (skyTexture == null || unlitShader == null)
            return null;

        skyTexture.wrapModeU = TextureWrapMode.Repeat;
        skyTexture.wrapModeV = TextureWrapMode.Clamp;

        Material material = new Material(unlitShader) { name = "TavernNightSkyDome (Generated)" };
        material.SetTexture("_BaseMap", skyTexture);
        material.SetColor("_BaseColor", Color.white);
        if (material.HasProperty("_Cull"))
            material.SetFloat("_Cull", 0f);
        return material;
    }

    private static bool IsWindowGlass(Renderer renderer)
    {
        if (renderer == null) return false;

        Material material = renderer.sharedMaterial;
        if (material != null &&
            material.name.IndexOf("Window_glass", System.StringComparison.OrdinalIgnoreCase) >= 0)
        {
            return true;
        }

        string objectName = renderer.gameObject.name;
        return objectName.StartsWith("glass_", System.StringComparison.OrdinalIgnoreCase);
    }

    private static Transform FindWindowRoot(Transform start)
    {
        Transform current = start;
        while (current != null)
        {
            string objectName = current.name;
            if (objectName.StartsWith("Wall_window", System.StringComparison.OrdinalIgnoreCase) ||
                objectName.StartsWith("Window_", System.StringComparison.OrdinalIgnoreCase))
            {
                return current;
            }

            if (objectName.StartsWith("House", System.StringComparison.OrdinalIgnoreCase))
                break;

            current = current.parent;
        }

        return start.parent != null ? start.parent : start;
    }

    private static WindowInfo BuildWindowInfo(
        Transform root,
        List<Renderer> glassRenderers,
        Vector3 interiorPoint)
    {
        if (glassRenderers == null || glassRenderers.Count == 0)
            return null;

        Bounds glassBounds = glassRenderers[0].bounds;
        foreach (Renderer renderer in glassRenderers)
            glassBounds.Encapsulate(renderer.bounds);

        Vector3 center = glassBounds.center;

        Vector3 outward = center - interiorPoint;
        outward.y = 0f;
        if (outward.sqrMagnitude < 0.0001f)
            outward = root.forward;
        if (outward.sqrMagnitude < 0.0001f)
            outward = Vector3.back;
        outward.Normalize();

        Vector3 normal = root.forward;
        normal.y = 0f;
        if (normal.sqrMagnitude < 0.0001f)
            normal = outward;
        normal.Normalize();

        if (Vector3.Dot(normal, outward) < 0f)
            normal = -normal;

        Vector3 right = Vector3.Cross(Vector3.up, normal).normalized;
        Vector3 up = Vector3.up;

        float halfWidth = 0f;
        float halfHeight = 0f;

        foreach (Renderer renderer in glassRenderers)
        {
            Bounds bounds = renderer.bounds;
            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sy = -1; sy <= 1; sy += 2)
                {
                    for (int sz = -1; sz <= 1; sz += 2)
                    {
                        Vector3 corner = bounds.center + Vector3.Scale(
                            bounds.extents,
                            new Vector3(sx, sy, sz));

                        Vector3 toCorner = corner - center;
                        halfWidth = Mathf.Max(halfWidth, Mathf.Abs(Vector3.Dot(toCorner, right)));
                        halfHeight = Mathf.Max(halfHeight, Mathf.Abs(Vector3.Dot(toCorner, up)));
                    }
                }
            }
        }

        float width = Mathf.Max(halfWidth * 2f, 0.2f);
        float height = Mathf.Max(halfHeight * 2f, 0.2f);

        return new WindowInfo
        {
            root = root,
            center = center,
            normal = normal,
            outward = outward,
            width = width,
            height = height,
            maxExtent = Mathf.Max(width, height),
            area = width * height
        };
    }

    private static Vector3 ChooseMoonDirection(List<WindowInfo> windows)
    {
        WindowInfo largest = null;

        foreach (WindowInfo info in windows)
        {
            if (largest == null || info.area > largest.area)
                largest = info;
        }

        Vector3 direction = largest != null ? largest.outward : Vector3.forward;
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.0001f)
            direction = Vector3.forward;

        return direction.normalized;
    }

    private void CreateSkyDome(Camera cam, Vector3 moonOutward, Material skyMaterial)
    {
        GameObject dome = new GameObject("NightSkyDome");
        dome.transform.SetParent(transform, false);
        dome.transform.position = cam.transform.position;
        dome.transform.rotation = Quaternion.LookRotation(moonOutward, Vector3.up);
        dome.transform.localScale = Vector3.one * SkyDomeRadius;

        MeshFilter meshFilter = dome.AddComponent<MeshFilter>();
        MeshRenderer meshRenderer = dome.AddComponent<MeshRenderer>();
        meshFilter.sharedMesh = BuildSkyDomeMesh();
        meshRenderer.sharedMaterial = skyMaterial;
        meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
        meshRenderer.receiveShadows = false;
        meshRenderer.lightProbeUsage = LightProbeUsage.Off;
        meshRenderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;

        if (cam.farClipPlane < SkyDomeRadius * 1.25f)
            cam.farClipPlane = SkyDomeRadius * 1.25f;

        skyDome = dome.transform;
        skyCamera = cam.transform;
    }

    private static Mesh BuildSkyDomeMesh()
    {
        int lonCount = SkyLongitudeSegments;
        int latCount = SkyLatitudeSegments;
        int cols = lonCount + 1;
        int rows = latCount + 1;

        Vector3[] vertices = new Vector3[rows * cols];
        Vector2[] uvs = new Vector2[rows * cols];

        for (int lat = 0; lat <= latCount; lat++)
        {
            float v = lat / (float)latCount;
            float phi = (v - 0.5f) * Mathf.PI;
            float y = Mathf.Sin(phi);
            float radiusAtLat = Mathf.Cos(phi);

            for (int lon = 0; lon <= lonCount; lon++)
            {
                float u = lon / (float)lonCount;
                float theta = (u - 0.5f) * Mathf.PI * 2f;
                int index = lat * cols + lon;

                vertices[index] = new Vector3(
                    radiusAtLat * Mathf.Cos(theta),
                    y,
                    radiusAtLat * Mathf.Sin(theta));
                uvs[index] = new Vector2(u, v);
            }
        }

        int[] triangles = new int[lonCount * latCount * 6];
        int t = 0;
        for (int lat = 0; lat < latCount; lat++)
        {
            for (int lon = 0; lon < lonCount; lon++)
            {
                int a = lat * cols + lon;
                int b = a + 1;
                int c = a + cols;
                int d = c + 1;

                triangles[t++] = a; triangles[t++] = c; triangles[t++] = b;
                triangles[t++] = b; triangles[t++] = c; triangles[t++] = d;
            }
        }

        Mesh mesh = new Mesh { name = "NightSkyDomeMesh" };
        mesh.vertices = vertices;
        mesh.uv = uvs;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    private Material CreateSnowMaterial()
    {
        Texture2D flakeTexture = Resources.Load<Texture2D>(SnowTexturePath);
        Shader particleShader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (flakeTexture == null || particleShader == null)
            return null;

        Material material = new Material(particleShader) { name = "TavernSnow (Generated)" };
        material.SetTexture("_BaseMap", flakeTexture);
        material.SetColor("_BaseColor", Color.white);
        material.SetFloat("_Surface", 1f);
        material.SetFloat("_Blend", 0f);
        material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        material.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
        material.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
        material.SetFloat("_ZWrite", 0f);
        if (material.HasProperty("_Cull"))
            material.SetFloat("_Cull", 0f);
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.SetOverrideTag("RenderType", "Transparent");
        material.renderQueue = (int)RenderQueue.Transparent;
        return material;
    }

    private void CreateSnow(WindowInfo info, Material snowMaterial)
    {
        GameObject snowObject = new GameObject("Snow_" + info.root.name);
        snowObject.transform.SetParent(transform, true);
        float offset = Mathf.Max(0.35f, info.maxExtent * 0.35f);
        snowObject.transform.position = info.center + info.normal * offset;
        snowObject.transform.rotation = Quaternion.LookRotation(info.normal, Vector3.up);

        ParticleSystem particles = snowObject.AddComponent<ParticleSystem>();
        particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = particles.main;
        main.loop = true;
        main.prewarm = true;
        main.playOnAwake = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(5f, 10f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0f);
        main.startSize = new ParticleSystem.MinMaxCurve(
            Mathf.Clamp(info.maxExtent * 0.02f, 0.01f, 0.035f),
            Mathf.Clamp(info.maxExtent * 0.055f, 0.025f, 0.09f));
        main.startColor = new Color(0.92f, 0.96f, 1f, 1f);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 220;
        main.gravityModifier = 0f;

        ParticleSystem.EmissionModule emission = particles.emission;
        emission.enabled = true;
        emission.rateOverTime = 24f;

        ParticleSystem.ShapeModule shape = particles.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(info.width * 2f, info.height * 2f, 0.1f);

        ParticleSystem.VelocityOverLifetimeModule velocity = particles.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.World;
        velocity.x = new ParticleSystem.MinMaxCurve(-0.07f, 0.07f);
        velocity.y = new ParticleSystem.MinMaxCurve(-0.24f, -0.09f);
        velocity.z = new ParticleSystem.MinMaxCurve(-0.04f, 0.04f);

        ParticleSystem.ColorOverLifetimeModule colorOverLifetime = particles.colorOverLifetime;
        colorOverLifetime.enabled = true;
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new[]
            {
                new GradientColorKey(Color.white, 0f),
                new GradientColorKey(Color.white, 1f)
            },
            new[]
            {
                new GradientAlphaKey(0f, 0f),
                new GradientAlphaKey(1f, 0.15f),
                new GradientAlphaKey(1f, 0.75f),
                new GradientAlphaKey(0f, 1f)
            });
        colorOverLifetime.color = new ParticleSystem.MinMaxGradient(gradient);

        ParticleSystemRenderer snowRenderer = snowObject.GetComponent<ParticleSystemRenderer>();
        if (snowRenderer == null)
            snowRenderer = snowObject.AddComponent<ParticleSystemRenderer>();

        snowRenderer.renderMode = ParticleSystemRenderMode.Billboard;
        snowRenderer.sharedMaterial = snowMaterial;
        snowRenderer.shadowCastingMode = ShadowCastingMode.Off;
        snowRenderer.receiveShadows = false;

        particles.Play(true);
    }
}
