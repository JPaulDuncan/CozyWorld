using System.Collections.Generic;
using Slowglass.Core;
using UnityEngine;

namespace Slowglass.Unity
{
    /// <summary>
    /// The temper field, in the world.
    ///
    /// One R16F 3D texture covers the whole valley and drives FOUR presentation
    /// channels from a single source: heat-haze refraction, chaff motes, ambient
    /// motion rate on every prop and plant, and the audio rate/pitch bus. That is
    /// deliberate — if temper were four separate systems they would drift out of
    /// agreement and the world would stop reading as one physical thing.
    ///
    /// Authoring lives in the per-basin TemperField objects (pure Core, conserved).
    /// This class is a *view*: it bakes those into the texture each frame the field
    /// changes. It never mutates temper itself.
    /// </summary>
    [DefaultExecutionOrder(-500)]
    public sealed class TemperVolume : MonoBehaviour
    {
        static readonly int TemperTexId = Shader.PropertyToID("_SlowglassTemper");
        static readonly int BoundsMinId = Shader.PropertyToID("_SlowglassBoundsMin");
        static readonly int BoundsSizeId = Shader.PropertyToID("_SlowglassBoundsSize");
        static readonly int TauRangeId = Shader.PropertyToID("_SlowglassTauRange");

        [Header("Valley bounds (world space)")]
        [SerializeField] Vector3 boundsMin = new Vector3(-2048f, 0f, -2048f);
        [SerializeField] Vector3 boundsSize = new Vector3(4096f, 1400f, 4096f);

        [Header("Volume resolution")]
        [Tooltip("128 x 32 x 128 at R16F is 1 MB. Cheap, and trilinear sampling makes "
               + "gradients walkable rather than stepped — you feel yourself crossing "
               + "into slow ground.")]
        [SerializeField] Vector3Int resolution = new Vector3Int(128, 32, 128);

        [SerializeField] bool rebuildEveryFrame = false;

        Texture3D _texture;
        Color[] _pixels;
        bool _dirty = true;

        readonly Dictionary<string, TemperField> _fields = new Dictionary<string, TemperField>();
        readonly List<BasinRegion> _regions = new List<BasinRegion>();

        ContentDatabase _db;

        public IReadOnlyDictionary<string, TemperField> Fields => _fields;

        /// <summary>A basin's footprint in the world, painted by a designer with box
        /// volumes. Cells inside it map to indices in that basin's conserved field.</summary>
        [System.Serializable]
        public sealed class BasinRegion
        {
            public string basinId;
            public Bounds bounds;
            [Tooltip("Cell index layout inside the region, must equal the basin's workable_cells.")]
            public Vector2Int cellGrid = new Vector2Int(6, 6);
        }

        void Start()
        {
            var loader = FindFirstObjectByType<ContentLoader>();
            if (loader != null && !ContentLoader.Ready) loader.Loaded += Initialise;
            else if (ContentLoader.Ready) Initialise(ContentLoader.Database);
        }

        void Initialise(ContentDatabase db)
        {
            _db = db;
            _fields.Clear();
            foreach (var basin in db.Basins.Values)
                _fields[basin.Id] = new TemperField(db, basin);

            _texture = new Texture3D(resolution.x, resolution.y, resolution.z,
                                     TextureFormat.RHalf, mipChain: false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Trilinear,
                name = "SlowglassTemperVolume",
            };
            _pixels = new Color[resolution.x * resolution.y * resolution.z];

            Shader.SetGlobalVector(BoundsMinId, boundsMin);
            Shader.SetGlobalVector(BoundsSizeId, boundsSize);
            Shader.SetGlobalVector(TauRangeId, new Vector4(db.Constants.TauMin, db.Constants.TauMax, 0f, 0f));

            MarkDirty();
        }

        public void MarkDirty() => _dirty = true;

        void LateUpdate()
        {
            if (_db == null) return;
            if (_dirty || rebuildEveryFrame) Rebuild();
        }

        void Rebuild()
        {
            _dirty = false;

            for (int z = 0; z < resolution.z; z++)
            for (int y = 0; y < resolution.y; y++)
            for (int x = 0; x < resolution.x; x++)
            {
                Vector3 world = boundsMin + new Vector3(
                    (x + 0.5f) / resolution.x * boundsSize.x,
                    (y + 0.5f) / resolution.y * boundsSize.y,
                    (z + 0.5f) / resolution.z * boundsSize.z);

                float tau = SampleAuthoritative(world);
                int index = x + resolution.x * (y + resolution.y * z);
                _pixels[index] = new Color(tau, 0f, 0f, 0f);
            }

            _texture.SetPixels(_pixels);
            _texture.Apply(updateMipmaps: false);
            Shader.SetGlobalTexture(TemperTexId, _texture);
        }

        /// <summary>
        /// The authoritative temper at a world point, straight from the conserved
        /// fields. Gameplay reads THIS; the texture is only for rendering and audio,
        /// so a stale frame can never desynchronise the simulation from the visuals
        /// in a way that matters.
        /// </summary>
        public float SampleAuthoritative(Vector3 world)
        {
            for (int i = 0; i < _regions.Count; i++)
            {
                var region = _regions[i];
                if (!region.bounds.Contains(world)) continue;
                if (!_fields.TryGetValue(region.basinId, out var field)) continue;

                int cell = CellIndex(region, world, field.CellCount);
                float tau = field.GetTau(cell);

                var basin = field.Basin;
                if (basin.Oscillates)
                {
                    float hours = ValleyClock.Instance != null ? ValleyClock.Instance.TotalHours : 0f;
                    tau = TemperMath.Oscillate(tau, basin.OscillationAmplitude,
                                               basin.OscillationPeriodHours, hours);
                }
                return Mathf.Clamp(tau, _db.Constants.TauMin, _db.Constants.TauMax);
            }
            return 1f; // scenery outside any managed basin sits at Even
        }

        static int CellIndex(BasinRegion region, Vector3 world, int cellCount)
        {
            Vector3 local = world - region.bounds.min;
            Vector3 size = region.bounds.size;
            int cx = Mathf.Clamp(Mathf.FloorToInt(local.x / Mathf.Max(1e-3f, size.x) * region.cellGrid.x),
                                 0, region.cellGrid.x - 1);
            int cz = Mathf.Clamp(Mathf.FloorToInt(local.z / Mathf.Max(1e-3f, size.z) * region.cellGrid.y),
                                 0, region.cellGrid.y - 1);
            return Mathf.Clamp(cx + cz * region.cellGrid.x, 0, cellCount - 1);
        }

        public void RegisterRegion(BasinRegion region)
        {
            _regions.Add(region);
            MarkDirty();
        }

        public TemperField FieldFor(string basinId) =>
            _fields.TryGetValue(basinId, out var f) ? f : null;

        public string BasinAt(Vector3 world)
        {
            for (int i = 0; i < _regions.Count; i++)
                if (_regions[i].bounds.Contains(world)) return _regions[i].basinId;
            return null;
        }

        /// <summary>Valley-wide Variance — the endgame score. Recomputed on demand,
        /// not per frame; it walks every cell of every basin.</summary>
        public float VarianceScore() =>
            _db == null ? 0f : Variance.Score(_db, _fields.Values);
    }
}
