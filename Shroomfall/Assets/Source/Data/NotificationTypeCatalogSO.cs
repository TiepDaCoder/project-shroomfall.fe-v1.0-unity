using Contract.Enum.NotificationDomain;
using UnityEngine;

namespace Assets.Source.Data
{
    [System.Serializable]
    public class NotificationTypeEntry
    {
        public NotificationType type;
        public Sprite icon;
    }

    [CreateAssetMenu(fileName = "NotificationTypeCatalog", menuName = "Data/Notification Type Catalog")]
    public class NotificationTypeCatalogSO : ScriptableObject
    {
        #region Attributes
        [SerializeField] private NotificationTypeEntry[] entries;
        #endregion

        #region Properties
        #endregion

        public NotificationTypeCatalogSO() { }

        #region Methods
        public Sprite Get(
            NotificationType type)
        {
            Sprite fallback = null;

            foreach (NotificationTypeEntry entry in entries)
            {
                if (entry.type == type)
                    return entry.icon;

                if (entry.type == NotificationType.Announcement)
                    fallback = entry.icon;
            }

            return fallback;
        }
        #endregion
    }
}