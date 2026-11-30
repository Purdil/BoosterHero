using System;
using System.Collections.Generic;
using System.IO;
using DevLib.ObjectPool.Runtime;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace DevLib.ObjectPool.Editor
{
    public class PoolManagerEditor : EditorWindow
    {
        [SerializeField] private VisualTreeAsset visualAsset = default;
        [SerializeField] private PoolManagerSO poolManagerAsset = default;
        [SerializeField] private VisualTreeAsset itemAsset = default;

        private string _rootFolder;

        private Button _createButton;
        private ScrollView _itemView;

        private List<PoolItemView> _itemUIList;
        private PoolItemView _selectedItemUI;

        private UnityEditor.Editor _cachedEditor;
        private VisualElement _inspector;

        [MenuItem("Tools/PoolManager")]
        public static void ShowWindow()
        {
            PoolManagerEditor wnd = GetWindow<PoolManagerEditor>();
            wnd.titleContent = new GUIContent("ObjectPoolEditor");
        }

        #region Utility section

        private string GetCurrentDirectory()
        {
            string scriptPath = AssetDatabase.GetAssetPath(MonoScript.FromScriptableObject(this));
            return Path.GetDirectoryName(scriptPath);
        }

        private void InitializeRootFolder()
        {
            string dirName = GetCurrentDirectory();
            DirectoryInfo parentDir = Directory.GetParent(dirName);
            Debug.Assert(parentDir != null, $"부모디렉토리가 없습니다. {dirName}");

            string dataPath = Application.dataPath;
            _rootFolder = parentDir.FullName.Replace('\\', '/');
            if (_rootFolder.StartsWith(dataPath))
            {
                _rootFolder = $"Assets{_rootFolder.Substring(dataPath.Length)}";
            }
        }

        #endregion

        public void CreateGUI()
        {
            InitializeRootFolder();
            VisualElement root = rootVisualElement;

            if (visualAsset == null)
            {
                string dirName = GetCurrentDirectory();
                visualAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>($"{dirName}/PoolManagerEditor.uxml");
            }
            visualAsset.CloneTree(root);

            InitializeItems(root);
            GeneratePoolingItemUI();
        }

        private void InitializeItems(VisualElement root)
        {
            _createButton = root.Q<Button>("CreateBtn");
            _createButton.clicked += HandleCreateItem;
            _itemView = root.Q<ScrollView>("ItemView");

            _itemView.Clear();
            _itemUIList = new List<PoolItemView>();
            _inspector = root.Q<VisualElement>("InspectorView");
        }

        private void GeneratePoolingItemUI()
        {
            _itemView.Clear();
            _itemUIList.Clear();
            _inspector.Clear();

            if (poolManagerAsset == null)
            {
                string filePath = $"{_rootFolder}/PoolManager.asset";
                poolManagerAsset = AssetDatabase.LoadAssetAtPath<PoolManagerSO>(filePath);
                if (poolManagerAsset == null)
                {
                    Debug.LogWarning("풀매니저 에셋이 없어서 새로 만들어집니다.");
                    poolManagerAsset = ScriptableObject.CreateInstance<PoolManagerSO>();
                    AssetDatabase.CreateAsset(poolManagerAsset, filePath);
                }
            }

            if (itemAsset == null)
            {
                string dirName = GetCurrentDirectory();
                itemAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>($"{dirName}/PoolItemView.uxml");
            }

            foreach (PoolItemSO item in poolManagerAsset.itemList)
            {
                TemplateContainer container = itemAsset.Instantiate();
                PoolItemView itemView = new PoolItemView(container, item);
                _itemUIList.Add(itemView);
                _itemView.Add(container);

                itemView.Name = item.poolingName;
                itemView.IsEmpty = item.prefab == null;
                itemView.IsActive = false;

                itemView.OnSelectEvent += HandleSelectionEvent;
                itemView.OnDeleteEvent += HandleDeleteEvent;
            }
        }

        #region Event Handling

        private void HandleSelectionEvent(PoolItemView targetUI)
        {
            if (_selectedItemUI != null)
            {
                _selectedItemUI.IsActive = false;
            }
            _selectedItemUI = targetUI;
            _selectedItemUI.IsActive = true;

            _inspector.Clear();
            UnityEditor.Editor.CreateCachedEditor(_selectedItemUI.ItemSO, null, ref _cachedEditor);
            VisualElement inspectorElement = _cachedEditor.CreateInspectorGUI();

            SerializedObject so = new SerializedObject(_selectedItemUI.ItemSO);
            inspectorElement.Bind(so);
            inspectorElement.TrackSerializedObjectValue(so, serializedObject =>
            {
                _selectedItemUI.Name = serializedObject.FindProperty("poolingName").stringValue;
                _selectedItemUI.IsEmpty = serializedObject.FindProperty("prefab").objectReferenceValue == null;
            });

            _inspector.Add(inspectorElement);
        }

        private void HandleDeleteEvent(PoolItemView targetUI)
        {
            poolManagerAsset.itemList.Remove(targetUI.ItemSO);
            AssetDatabase.DeleteAsset(AssetDatabase.GetAssetPath(targetUI.ItemSO));
            EditorUtility.SetDirty(poolManagerAsset);
            AssetDatabase.SaveAssets();

            if (targetUI == _selectedItemUI)
            {
                _selectedItemUI = null;
            }

            GeneratePoolingItemUI();
        }

        private void HandleCreateItem()
        {
            Guid itemGuid = Guid.NewGuid();
            PoolItemSO item = ScriptableObject.CreateInstance<PoolItemSO>();
            item.poolingName = itemGuid.ToString();

            if (Directory.Exists($"Assets/_Project/_Data/_SO/PoolItem") == false)
            {
                Directory.CreateDirectory($"Assets/_Project/_Data/_SO/PoolItem");
            }

            AssetDatabase.CreateAsset(item, $"Assets/_Project/_Data/_SO/PoolItem/{item.poolingName}.asset");
            poolManagerAsset.itemList.Add(item);

            EditorUtility.SetDirty(poolManagerAsset);
            AssetDatabase.SaveAssets();

            GeneratePoolingItemUI();
        }

        #endregion
    }
}
