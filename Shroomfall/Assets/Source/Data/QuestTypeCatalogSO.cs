using Contract.Enum.MetaDomain.Quest;
using UnityEngine;

namespace Assets.Source.Data
{
    [System.Serializable]
    public class QuestTypeEntry
    {
        public QuestType type;
        public Sprite icon;
    }

    [CreateAssetMenu(fileName = "QuestTypeCatalog", menuName = "Data/Quest Type Catalog")]
    public class QuestTypeCatalogSO : ScriptableObject
    {
        #region Attributes
        [SerializeField] private QuestTypeEntry[] entries;
        #endregion

        #region Properties
        #endregion

        public QuestTypeCatalogSO() { }

        #region Methods
        public Sprite Get(
            QuestType type)
        {
            foreach (QuestTypeEntry entry in entries)
            {
                if (entry.type == type)
                    return entry.icon;
            }

            return null;
        }
        #endregion
    }
}
