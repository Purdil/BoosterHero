using System;
using UnityEngine;

namespace _Project._Scripts.MapSystem
{
    [Serializable]
    public struct Chunk
    {
        [SerializeField] private int index;
        [SerializeField] private float startY;
        [SerializeField] private float endY;

        public int Index => index;
        public float StartY => startY;
        public float EndY => endY;

        public Chunk(int index, float startY, float endY)
        {
            this.index = index;
            this.startY = startY;
            this.endY = endY;
        }

        public bool Contains(float y)
        {
            return y >= startY && y < endY;
        }
    }
}
