using System;

namespace Unscrew.Core
{
    /// <summary>Plain data that mirrors one level JSON file (schemaVersion 2).</summary>
    [Serializable]
    public class LevelData
    {
        public int schemaVersion = LevelLoader.CurrentSchema;
        public string id, name;
        public int difficulty = 1;
        public bool hard;
        public ModelData model = new ModelData();
        public CameraData camera = new CameraData();
        public RulesData rules = new RulesData();
        public BoostersData boosters = new BoostersData();
        public string[] colors;
        public string boxQueueMode = "auto";
        public string[] boxQueue;
        public PartData[] parts;
        public ScrewData[] screws;
        public RewardData reward = new RewardData();
        public StarsData stars;
        public MetaData meta;
    }

    [Serializable]
    public class ModelData
    {
        /// <summary>Resources path of the fixed anchor, null when the model is taken apart completely.</summary>
        public string anchorPrefab;
        public float scale = 1f;
        public string icon;
    }

    [Serializable]
    public class CameraData
    {
        public float yaw = 30f, pitch = 20f, distance = 6f;
        public float[] zoom = { 0.8f, 2f };
    }

    [Serializable]
    public class RulesData
    {
        public int boxCapacity = 3, boxSlots = 4, openBoxSlots = 2, bufferSlots = 5, bufferMax = 7;
    }

    /// <summary>Free uses per level. 0 hides the button.</summary>
    [Serializable]
    public class BoostersData
    {
        public int drill, broom, hammer, magnet;
    }

    [Serializable]
    public class PartData
    {
        public string id;
        /// <summary>Resources path of a mesh, or "proc/box", "proc/cylinder"... for grey-box parts built from <see cref="size"/>.</summary>
        public string mesh;
        public string material = "wood";
        public string color;
        public int layer;
        public float[] pos, rot;
        /// <summary>Optional, only for "proc/" meshes: full size in model units.</summary>
        public float[] size;
        public float[] fallImpulse;
    }

    [Serializable]
    public class ScrewData
    {
        public string id;
        public string[] parts;
        public string color;
        public string head = "cross";
        public string type = "normal";
        public string lockedBy;
        public float[] pos, dir;
    }

    [Serializable] public class RewardData { public int coins = 10; }
    [Serializable] public class StarsData { public float two, three; }

    [Serializable]
    public class MetaData
    {
        public string author, notes;
        public string[] solution;
    }

    /// <summary>StreamingAssets/Levels/index.json: level order and content version.</summary>
    [Serializable]
    public class LevelIndexData
    {
        public int contentVersion = 1;
        public string[] levels;
    }
}
