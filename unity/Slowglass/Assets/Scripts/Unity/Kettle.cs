using UnityEngine;

namespace Slowglass.Unity
{
    /// <summary>
    /// Kettle, a grey cat.
    ///
    /// Kettle sits in whatever nearby cell is closest to exactly tau = 1.000.
    ///
    /// That is the entire feature. It is a diegetic, zero-UI temper instrument that
    /// the game never explains and never points at. Players discover it, tell each
    /// other, and thereafter navigate Hearthfall by cat. It costs one script and it
    /// is worth more than a heatmap toggle.
    ///
    /// Do not add a tooltip. Do not put it in the Almanac.
    /// </summary>
    public sealed class Kettle : MonoBehaviour
    {
        [SerializeField] TemperVolume volume;
        [SerializeField] float searchRadius = 40f;
        [SerializeField] float sampleSpacing = 4f;
        [SerializeField] float moveSpeed = 1.4f;
        [SerializeField] float restlessness = 25f;   // seconds between reconsidering

        Vector3 _target;
        float _timer;

        void Start()
        {
            _target = transform.position;
        }

        void Update()
        {
            if (volume == null) return;

            _timer -= Time.deltaTime;
            if (_timer <= 0f)
            {
                _timer = restlessness * (0.6f + Random.value * 0.8f);
                _target = FindEvenestSpot();
            }

            Vector3 delta = _target - transform.position;
            delta.y = 0f;
            if (delta.sqrMagnitude > 0.09f)
            {
                transform.position += delta.normalized * moveSpeed * Time.deltaTime;
                transform.rotation = Quaternion.Slerp(transform.rotation,
                    Quaternion.LookRotation(delta.normalized), 4f * Time.deltaTime);
            }
        }

        Vector3 FindEvenestSpot()
        {
            Vector3 best = transform.position;
            float bestError = Mathf.Abs(volume.SampleAuthoritative(best) - 1f);

            for (float x = -searchRadius; x <= searchRadius; x += sampleSpacing)
            for (float z = -searchRadius; z <= searchRadius; z += sampleSpacing)
            {
                Vector3 candidate = transform.position + new Vector3(x, 0f, z);
                float error = Mathf.Abs(volume.SampleAuthoritative(candidate) - 1f);
                if (error < bestError)
                {
                    bestError = error;
                    best = candidate;
                }
            }

            // A cat that always found the mathematically optimal tile would read as a
            // machine. Kettle settles for close enough and then sits down.
            return best + new Vector3(Random.Range(-1.5f, 1.5f), 0f, Random.Range(-1.5f, 1.5f));
        }
    }
}
