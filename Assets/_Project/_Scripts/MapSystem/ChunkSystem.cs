using System.Collections.Generic;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

namespace _Project._Scripts.MapSystem
{
    public class ChunkSystem : MonoBehaviour
    {
        [Header("Chunk Generation")]
        [SerializeField] private float startY;
        [SerializeField, Min(1)] private int chunkCount = 10;
        [SerializeField] private float generateIntervalY = 30f;

#if UNITY_EDITOR
        [Header("Gizmos")]
        [SerializeField] private Vector2 gizmoSizeXZ = new(10f, 10f);
        [SerializeField] private Color gizmoColor = new(1f, 0.75f, 0f, 0.8f);
#endif

        [Header("Generated Chunks")]
        [SerializeField] private List<Chunk> chunks = new();

        [Header("Runtime Generation")]
        [SerializeField] private bool autoGenerateChunks;
        [SerializeField, Min(1)] private int autoGenerateCount = 3;
        [SerializeField, Min(0)] private int autoGenerateLessCount = 2;

        private readonly Dictionary<int, Chunk> _chunks = new();

        private void Awake()
        {
            InitChunkDictionary();
        }

        [ContextMenu("Generate Default Chunks")]
        private void GenerateDefaultChunks()
        {
            if (!HasValidGenerationSettings())
            {
                return;
            }

#if UNITY_EDITOR
            Undo.RecordObject(this, "Generate Default Chunks");
#endif

            chunks = new List<Chunk>(chunkCount);
            _chunks.Clear();

            for (int index = 0; index < chunkCount; index++)
            {
                TryCreateChunk(index, out _);
            }

#if UNITY_EDITOR
            EditorUtility.SetDirty(this);
            PrefabUtility.RecordPrefabInstancePropertyModifications(this);

            if (gameObject.scene.IsValid())
            {
                EditorSceneManager.MarkSceneDirty(gameObject.scene);
            }
#endif
        }

        public bool TryCreateChunk(int index, out Chunk chunk)
        {
            chunk = default;

            if (index < 0)
            {
                Debug.LogWarning($"{nameof(ChunkSystem)}: 청크 인덱스는 0 이상이어야 합니다.", this);
                return false;
            }

            if (generateIntervalY <= 0f)
            {
                Debug.LogWarning($"{nameof(ChunkSystem)}: 생성 간격은 0보다 커야 합니다.", this);
                return false;
            }

            EnsureChunkDictionaryInitialized();
            if (_chunks.ContainsKey(index))
            {
                return false;
            }

            float chunkStartY = startY + index * generateIntervalY;
            chunk = new Chunk(index, chunkStartY, chunkStartY + generateIntervalY);

            chunks ??= new List<Chunk>();
            chunks.Add(chunk);
            _chunks.Add(index, chunk);
            return true;
        }

        public bool EnsureChunkRange(int maxIndex)
        {
            if (maxIndex < 0 || generateIntervalY <= 0f)
            {
                return false;
            }

            EnsureChunkDictionaryInitialized();
            for (int index = 0; index <= maxIndex; index++)
            {
                if (!_chunks.ContainsKey(index))
                {
                    TryCreateChunk(index, out _);
                }
            }

            return _chunks.ContainsKey(maxIndex);
        }

        public bool EnsureChunkRange(float y, int aboveCount)
        {
            if (!TryGetChunkIndex(y, out int currentIndex) || aboveCount < 0)
            {
                return false;
            }

            return EnsureAutomaticChunkRange(currentIndex + aboveCount);
        }

        public bool EnsureAutomaticChunkRange(int maxIndex)
        {
            if (!autoGenerateChunks)
            {
                return true;
            }

            if (maxIndex < 0 || generateIntervalY <= 0f)
            {
                return false;
            }

            EnsureChunkDictionaryInitialized();

            int highestIndex = GetHighestChunkIndex();
            if (maxIndex <= highestIndex && highestIndex - maxIndex > autoGenerateLessCount)
            {
                return true;
            }

            int generationTarget = Mathf.Max(maxIndex, highestIndex + autoGenerateCount);
            return EnsureChunkRange(generationTarget);
        }

        public bool TryGetChunk(float y, out Chunk chunk)
        {
            chunk = default;

            if (generateIntervalY <= 0f || float.IsNaN(y) || float.IsInfinity(y))
            {
                return false;
            }

            int chunkIndex = Mathf.FloorToInt((y - startY) / generateIntervalY);
            return TryGetChunk(chunkIndex, out chunk) && chunk.Contains(y);
        }

        public bool TryGetChunk(int index, out Chunk chunk)
        {
            chunk = default;
            EnsureChunkDictionaryInitialized();
            return index >= 0 && _chunks.TryGetValue(index, out chunk);
        }

        public bool TryGetChunkIndex(float y, out int index)
        {
            index = -1;
            if (generateIntervalY <= 0f || float.IsNaN(y) || float.IsInfinity(y))
            {
                return false;
            }

            index = Mathf.FloorToInt((y - startY) / generateIntervalY);
            return index >= 0;
        }

        public bool GetRequiredChunks(
            float y,
            int belowCount,
            int aboveCount,
            List<Chunk> result)
        {
            if (result == null)
            {
                Debug.LogError($"{nameof(ChunkSystem)}: 결과 목록은 null일 수 없습니다.", this);
                return false;
            }

            result.Clear();

            if (belowCount < 0 || aboveCount < 0 || generateIntervalY <= 0f ||
                float.IsNaN(y) || float.IsInfinity(y))
            {
                return false;
            }

            EnsureChunkDictionaryInitialized();

            if (!TryGetChunkIndex(y, out int currentIndex))
            {
                return false;
            }

            int minIndex = Mathf.Max(0, currentIndex - belowCount);
            int maxIndex = currentIndex + aboveCount;

            if (!_chunks.ContainsKey(currentIndex))
            {
                return false;
            }

            for (int index = minIndex; index <= maxIndex; index++)
            {
                if (_chunks.TryGetValue(index, out Chunk chunk))
                {
                    result.Add(chunk);
                }
            }

            return true;
        }

        public bool GetChunksInRange(int minIndex, int maxIndex, List<Chunk> result)
        {
            if (result == null)
            {
                Debug.LogError($"{nameof(ChunkSystem)}: 결과 목록은 null일 수 없습니다.", this);
                return false;
            }

            result.Clear();

            if (minIndex < 0 || maxIndex < minIndex)
            {
                return false;
            }

            EnsureChunkDictionaryInitialized();
            for (int index = minIndex; index <= maxIndex; index++)
            {
                if (_chunks.TryGetValue(index, out Chunk chunk))
                {
                    result.Add(chunk);
                }
            }

            return result.Count > 0;
        }

        private bool HasValidGenerationSettings()
        {
            if (generateIntervalY <= 0f)
            {
                Debug.LogWarning($"{nameof(ChunkSystem)}: 생성 간격은 0보다 커야 합니다.", this);
                return false;
            }

            if (chunkCount <= 0)
            {
                Debug.LogWarning($"{nameof(ChunkSystem)}: 기본 청크 개수는 0보다 커야 합니다.", this);
                return false;
            }

            return true;
        }

        private void InitChunkDictionary()
        {
            _chunks.Clear();

            if (chunks == null)
            {
                return;
            }

            foreach (Chunk chunk in chunks)
            {
                if (chunk.Index < 0 || chunk.EndY <= chunk.StartY)
                {
                    Debug.LogWarning(
                        $"{nameof(ChunkSystem)}: 청크 {chunk.Index}의 범위가 유효하지 않습니다.",
                        this);
                    continue;
                }

                if (!_chunks.TryAdd(chunk.Index, chunk))
                {
                    Debug.LogWarning(
                        $"{nameof(ChunkSystem)}: 중복 청크 인덱스 {chunk.Index}를 무시합니다.",
                        this);
                }
            }
        }

        private void EnsureChunkDictionaryInitialized()
        {
            if (_chunks.Count == 0 && chunks is { Count: > 0 })
            {
                InitChunkDictionary();
            }
        }

        private int GetHighestChunkIndex()
        {
            int highestIndex = -1;
            foreach (int index in _chunks.Keys)
            {
                if (index > highestIndex)
                {
                    highestIndex = index;
                }
            }

            return highestIndex;
        }

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            if (chunks == null)
            {
                return;
            }

            float sizeX = Mathf.Max(0.01f, Mathf.Abs(gizmoSizeXZ.x));
            float sizeZ = Mathf.Max(0.01f, Mathf.Abs(gizmoSizeXZ.y));
            Gizmos.color = gizmoColor;

            foreach (Chunk chunk in chunks)
            {
                float height = chunk.EndY - chunk.StartY;
                if (height <= 0f)
                {
                    continue;
                }

                Vector3 center = new(
                    transform.position.x,
                    chunk.StartY + height * 0.5f,
                    transform.position.z);
                Gizmos.DrawWireCube(center, new Vector3(sizeX, height, sizeZ));
            }
        }
#endif
    }
}
