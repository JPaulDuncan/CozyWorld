using System.Collections;
using System.Collections.Generic;
using System.IO;
using Slowglass.Core;
using UnityEngine;
using UnityEngine.Networking;

namespace Slowglass.Unity
{
    /// <summary>
    /// Reads the content files out of StreamingAssets and builds the ContentDatabase.
    ///
    /// This is the ONLY class in the game that knows content lives on disk. Everything
    /// downstream takes a ContentDatabase, which is why the whole balance layer runs
    /// unchanged inside the Python reference simulator.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public sealed class ContentLoader : MonoBehaviour
    {
        static readonly string[] Files =
            { "constants", "species", "goods", "recipes", "basins", "charms", "world" };

        public static ContentDatabase Database { get; private set; }
        public static bool Ready => Database != null;

        [Tooltip("Log a content validation report on load. Leave on in development builds — "
               + "it is what catches an unmakeable gate before a playtester does.")]
        [SerializeField] bool validateOnLoad = true;

        public event System.Action<ContentDatabase> Loaded;

        void Awake()
        {
            DontDestroyOnLoad(gameObject);
            StartCoroutine(LoadRoutine());
        }

        IEnumerator LoadRoutine()
        {
            var texts = new Dictionary<string, string>();

            foreach (string stem in Files)
            {
                string path = Path.Combine(Application.streamingAssetsPath, "Data", stem + ".json");

                // Android and WebGL serve StreamingAssets over a URI rather than the
                // filesystem, so everything goes through UnityWebRequest.
                using (var request = UnityWebRequest.Get(PathToUri(path)))
                {
                    yield return request.SendWebRequest();
                    if (request.result != UnityWebRequest.Result.Success)
                    {
                        Debug.LogError($"[Slowglass] Could not read content file '{stem}.json': " +
                                       $"{request.error}\nThe game keeps every tunable in " +
                                       "StreamingAssets/Data and cannot start without it.");
                        yield break;
                    }
                    texts[stem] = request.downloadHandler.text;
                }
            }

            Database = ContentDatabase.Load(texts);

            if (validateOnLoad) Validate(Database);

            Loaded?.Invoke(Database);
            Debug.Log($"[Slowglass] Content loaded: {Database.Species.Count} species, " +
                      $"{Database.Goods.Count} goods, {Database.Recipes.Count} recipes, " +
                      $"{Database.Basins.Count} basins, {Database.Charms.Count} charms.");
        }

        static string PathToUri(string path) =>
            path.Contains("://") ? path : "file://" + path;

        /// <summary>Runs the checks the Python suite runs, so a content edit made in
        /// the editor cannot ship a softlock even if nobody re-runs the simulator.</summary>
        public static void Validate(ContentDatabase db)
        {
            var problems = new Crafting(db).ValidateGates();

            foreach (var basin in db.Basins.Values)
            {
                float expected = basin.WorkableCells * basin.TauNatural * db.Constants.GrainsPerTauCell;
                if (Mathf.Abs(expected - basin.BudgetGrains) > 1f)
                    problems.Add($"Basin '{basin.Id}' budget is {basin.BudgetGrains} but " +
                                 $"cells x tau x grains = {expected}. Conservation is defined " +
                                 "against the budget, so these must agree.");
            }

            int survivors = 0;
            foreach (var s in db.Species.Values)
                if (s.SurvivesEven) survivors++;

            if (survivors > db.Species.Count / 2)
                problems.Add($"{survivors} of {db.Species.Count} species survive a flattened valley. " +
                             "The game's thesis is that most do not — check the habitat bands.");

            if (problems.Count == 0)
                Debug.Log("[Slowglass] Content validation clean.");
            else
                foreach (string p in problems) Debug.LogError("[Slowglass] " + p);
        }
    }
}
