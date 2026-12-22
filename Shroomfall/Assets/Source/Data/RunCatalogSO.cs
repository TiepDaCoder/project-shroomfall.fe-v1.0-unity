using System;
using System.Collections.Generic;
using UnityEngine;

namespace Assets.Source.Data
{
    [Serializable]
    public class RunAsset
    {
        public string id;
        public Sprite icon;
    }

    [CreateAssetMenu(fileName = "RunCatalog", menuName = "Data/Run Catalog")]
    public class RunCatalogSO : ScriptableObject
    {
        #region Attributes
        [SerializeField]
        private List<RunAsset> runs = new();
        private Dictionary<string, RunAsset> lookup;
        #endregion

        #region Properties
        #endregion

        #region Methods
        private void OnEnable()
        {
            BuildLookup();
        }

        public bool TryGet(
            string id,
            out RunAsset asset)
        {
            return lookup.TryGetValue(id, out asset);
        }

        public IReadOnlyList<RunAsset> GetAll()
        {
            return runs;
        }

        private void BuildLookup()
        {
            lookup = new Dictionary<string, RunAsset>();

            foreach (var run in runs)
            {
                if (run == null)
                    continue;

                if (string.IsNullOrEmpty(run.id))
                    continue;

                lookup[run.id] = run;
            }
        }
        #endregion
    }
}
