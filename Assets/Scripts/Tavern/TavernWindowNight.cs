using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Автоматически создаёт за окнами таверны ночное небо (луна, звёзды, холмы)
/// и лёгкий снег. Работает только в Play Mode; в сцене ничего менять не нужно.
/// </summary>
public class TavernWindowNight : MonoBehaviour
{
    private const string SkyTexturePath = "TavernWindowNight/TavernNightSky";
    private const string SnowTexturePath = "TavernWindowNight/TavernSnowflake";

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

        Texture2D skyTexture = Resources.Load<Texture2D>(SkyTexturePath);
        Shader unlitShader = Shader.Find("Universal Render Pipeline/Unlit");

        if (skyTexture == null || unlitShader == null)
        {
            Debug.LogWarning("[TavernWindowNight] Не найдено ночное небо или шейдер URP/Unlit.");
            Destroy(gameObject);
            return;
        }

        Material skyMaterial = new Material(unlitShader) { name = "TavernNightSky (Generated)" };
        skyMaterial.SetTexture("_BaseMap", skyTexture);
        skyMaterial.SetColor("_BaseColor", Color.white);
        if (skyMaterial.HasProperty("_Cull"))
            skyMaterial.SetFloat("_Cull", 0f);

        Material snowMaterial = CreateSnowMaterial();
        Vector3 interiorPoint = Camera.main != null
            ? Camera.main.transform.position
            : transform.position;

        foreach (KeyValuePair<Transform, List<Renderer>> pair in windows)
            CreateBackdrop(pair.Key, pair.Value, interiorPoint, skyMaterial, snowMaterial);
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

    private void CreateBackdrop(
        Transform windowRoot,
        List<Renderer> glassRenderers,
        Vector3 interiorPoint,
        Material skyMaterial,
        Material snowMaterial)
    {
        Bounds glassBounds = glassRenderers[0].bounds;
        foreach (Renderer renderer in glassRenderers)
            glassBounds.Encapsulate(renderer.bounds);

        Vector3 center = glassBounds.center;

        // Направление "наружу" — от камеры игрока (он внутри таверны) к окну.
        Vector3 outward = center - interiorPoint;
        outward.y = 0f;
        if (outward.sqrMagnitude < 0.0001f)
            outward = windowRoot.forward;

        if (outward.sqrMagnitude < 0.0001f)
            outward = Vector3.back;

        outward.Normalize();

        // Нормаль окна — локальный forward окна, направленный наружу.
        Vector3 normal = windowRoot.forward;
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
        float maxExtent = Mathf.Max(width, height);

        float distance = Mathf.Max(1.2f, maxExtent * 1.6f);
        float backdropSize = maxExtent * 3.2f;

        GameObject backdrop = GameObject.CreatePrimitive(PrimitiveType.Quad);
        backdrop.name = "NightSky_" + windowRoot.name;
        backdrop.transform.SetParent(transform, true);
        backdrop.transform.position = center + normal * distance;
        backdrop.transform.rotation = Quaternion.LookRotation(normal, Vector3.up);
        backdrop.transform.localScale = new Vector3(backdropSize, backdropSize, 1f);

        Collider backdropCollider = backdrop.GetComponent<Collider>();
        if (backdropCollider != null)
        {
            backdropCollider.enabled = false;
            Destroy(backdropCollider);
        }

        Renderer backdropRenderer = backdrop.GetComponent<Renderer>();
        if (backdropRenderer != null)
        {
            backdropRenderer.sharedMaterial = skyMaterial;
            backdropRenderer.shadowCastingMode = ShadowCastingMode.Off;
            backdropRenderer.receiveShadows = false;
            backdropRenderer.lightProbeUsage = LightProbeUsage.Off;
        }

        if (snowMaterial != null)
            CreateSnow(windowRoot, center, normal, width, height, distance, maxExtent, snowMaterial);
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

    private void CreateSnow(
        Transform windowRoot,
        Vector3 center,
        Vector3 normal,
        float width,
        float height,
        float distance,
        float maxExtent,
        Material snowMaterial)
    {
        GameObject snowObject = new GameObject("Snow_" + windowRoot.name);
        snowObject.transform.SetParent(transform, true);
        snowObject.transform.position = center + normal * (distance * 0.45f);
        snowObject.transform.rotation = Quaternion.LookRotation(normal, Vector3.up);

        ParticleSystem particles = snowObject.AddComponent<ParticleSystem>();
        particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = particles.main;
        main.loop = true;
        main.prewarm = true;
        main.playOnAwake = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(5f, 9f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0f);
        main.startSize = new ParticleSystem.MinMaxCurve(
            Mathf.Clamp(maxExtent * 0.02f, 0.01f, 0.035f),
            Mathf.Clamp(maxExtent * 0.05f, 0.025f, 0.08f));
        main.startColor = new Color(0.92f, 0.96f, 1f, 1f);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 180;
        main.gravityModifier = 0f;

        ParticleSystem.EmissionModule emission = particles.emission;
        emission.enabled = true;
        emission.rateOverTime = 18f;

        ParticleSystem.ShapeModule shape = particles.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(width * 2f, height * 2f, 0.1f);

        ParticleSystem.VelocityOverLifetimeModule velocity = particles.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.World;
        velocity.x = new ParticleSystem.MinMaxCurve(-0.06f, 0.06f);
        velocity.y = new ParticleSystem.MinMaxCurve(-0.22f, -0.08f);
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
