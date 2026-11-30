using DevLib.ObjectPool.Runtime;
using UnityEngine;

namespace _Project._Scripts.MapSystem
{
    public enum MapType
    {
        Spring,
        Summer,
        Fall,
        Winter
        
    }
    [CreateAssetMenu(fileName = "MapData", menuName = "MapData", order = 0)]
    public class MapData : ScriptableObject
    {
        public MapType mapType; 
        [Tooltip("Candidate difficulty tier, selected by the generated chunk's height.")]
        [Min(0)] public int mapLevel;
        public PoolItemSO mapItem;

    }
}
