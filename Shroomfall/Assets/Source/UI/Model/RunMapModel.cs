using System;
using System.Collections.Generic;
using UnityEngine;

namespace Assets.Source.UI.Model
{
    [Serializable]
    public class RunMapModel
    {
        public string RunId;
        public GameObject Map;
        public List<LevelButtonModel> Levels = new();
    }
}
