using UnityEngine;

using InkStone.SceneModules.CraftPresentation;
namespace InkStone.SceneModules.Carving
{
    /// <summary>只在有效刻线产生新覆盖时喷出细小石屑。</summary>
    public sealed class CarvingChipEmitter : MonoBehaviour
    {
        [SerializeField, Range(1, 8)] int chipsPerSampleGroup = 3;
        [SerializeField] float minimumSize = 0.025f;
        [SerializeField] float maximumSize = 0.065f;
        [SerializeField] float minimumSpeed = 0.35f;
        [SerializeField] float maximumSpeed = 1.1f;

        ParticleSystem _particles;
        Color _chipColor = new Color(0.28f, 0.24f, 0.22f, 1f);
        Sprite _sourceSprite;

        public void SetSourceSprite(Sprite sprite)
        {
            if (sprite == _sourceSprite)
                return;
            _sourceSprite = sprite;
            _chipColor = ResolveAverageColor(sprite);
            EnsureParticles();
        }

        public void EmitSuccessfulCarve(Vector3 worldPosition, Vector2 movementDirection, int newlyCoveredSamples)
        {
            if (newlyCoveredSamples <= 0)
                return;

            EnsureParticles();
            if (_particles == null)
                return;

            var count = Mathf.Clamp(chipsPerSampleGroup + newlyCoveredSamples / 4, 2, 8);
            var tangent = movementDirection.sqrMagnitude > 0.001f ? movementDirection.normalized : Vector2.right;
            var normal = new Vector2(-tangent.y, tangent.x);
            for (var i = 0; i < count; i++)
            {
                var side = Random.value < 0.5f ? -1f : 1f;
                var velocity = normal * side * Random.Range(minimumSpeed, maximumSpeed)
                    + tangent * Random.Range(-0.18f, 0.18f)
                    + Vector2.up * Random.Range(0.08f, 0.3f);
                var emit = new ParticleSystem.EmitParams
                {
                    position = worldPosition + (Vector3)(Random.insideUnitCircle * 0.025f),
                    velocity = velocity,
                    startColor = VaryColor(_chipColor),
                    startLifetime = Random.Range(0.18f, 0.38f),
                    startSize = Random.Range(minimumSize, maximumSize)
                };
                _particles.Emit(emit, 1);
            }
        }

        void EnsureParticles()
        {
            if (_particles != null)
                return;

            var root = new GameObject("CarvingChips", typeof(ParticleSystem));
            root.transform.SetParent(transform, false);
            _particles = root.GetComponent<ParticleSystem>();
            var main = _particles.main;
            main.loop = false;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = 0.45f;
            main.maxParticles = 96;
            var emission = _particles.emission;
            emission.enabled = false;
            var shape = _particles.shape;
            shape.enabled = false;
            var renderer = root.GetComponent<ParticleSystemRenderer>();
            renderer.sortingOrder = 30;
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit")
                ?? Shader.Find("Particles/Standard Unlit")
                ?? Shader.Find("Sprites/Default");
            if (shader != null)
                renderer.material = new Material(shader);
        }

        static Color ResolveAverageColor(Sprite sprite)
        {
            if (sprite == null || sprite.texture == null || !sprite.texture.isReadable)
                return new Color(0.28f, 0.24f, 0.22f, 1f);

            try
            {
                var rect = sprite.textureRect;
                var pixels = sprite.texture.GetPixels(
                    Mathf.RoundToInt(rect.x),
                    Mathf.RoundToInt(rect.y),
                    Mathf.Max(1, Mathf.RoundToInt(rect.width)),
                    Mathf.Max(1, Mathf.RoundToInt(rect.height)));
                return AverageOpaquePixels(pixels);
            }
            catch (System.Exception)
            {
                try
                {
                    return ResolveAverageColorFromGpu(sprite.texture);
                }
                catch (System.Exception)
                {
                    // Particle color is optional visual feedback; a non-readable texture must not stop carving setup.
                    return new Color(0.28f, 0.24f, 0.22f, 1f);
                }
            }
        }

        static Color ResolveAverageColorFromGpu(Texture texture)
        {
            const int sampleSize = 16;
            var target = RenderTexture.GetTemporary(sampleSize, sampleSize, 0, RenderTextureFormat.ARGB32);
            var previous = RenderTexture.active;
            var readable = new Texture2D(sampleSize, sampleSize, TextureFormat.RGBA32, false);
            try
            {
                Graphics.Blit(texture, target);
                RenderTexture.active = target;
                readable.ReadPixels(new Rect(0f, 0f, sampleSize, sampleSize), 0, 0);
                readable.Apply(false, false);
                return AverageOpaquePixels(readable.GetPixels());
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
                Destroy(readable);
            }
        }

        static Color AverageOpaquePixels(Color[] pixels)
        {
            if (pixels == null || pixels.Length == 0)
                return new Color(0.28f, 0.24f, 0.22f, 1f);

            var sum = Vector3.zero;
            var weight = 0f;
            var stride = Mathf.Max(1, pixels.Length / 4096);
            for (var i = 0; i < pixels.Length; i += stride)
            {
                var alpha = pixels[i].a;
                if (alpha < 0.08f)
                    continue;
                sum += new Vector3(pixels[i].r, pixels[i].g, pixels[i].b) * alpha;
                weight += alpha;
            }

            if (weight <= 0.001f)
                return new Color(0.28f, 0.24f, 0.22f, 1f);
            var average = sum / weight;
            return new Color(average.x, average.y, average.z, 1f);
        }

        static Color VaryColor(Color source)
        {
            var multiplier = Random.Range(0.72f, 1.16f);
            return new Color(
                Mathf.Clamp01(source.r * multiplier),
                Mathf.Clamp01(source.g * multiplier),
                Mathf.Clamp01(source.b * multiplier),
                1f);
        }
    }
}
