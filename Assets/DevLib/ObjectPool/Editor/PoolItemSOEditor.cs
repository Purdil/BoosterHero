using DevLib.ObjectPool.Runtime;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace DevLib.ObjectPool.Editor
{
    [CustomEditor(typeof(PoolItemSO))]
    public class PoolItemSOEditor : UnityEditor.Editor
    {
        [SerializeField] private VisualTreeAsset viewAsset = default;
        
        private TextField _nameField;
        private Button _changeBtn;
        private ObjectField _prefabField;
        
        public override VisualElement CreateInspectorGUI()
        {
            VisualElement root = new VisualElement();
            viewAsset.CloneTree(root);
            
            _nameField = root.Q<TextField>("PoolingName");
            _changeBtn = root.Q<Button>("ChangeBtn");
            _prefabField = root.Q<ObjectField>("PrefabField");

            _changeBtn.clicked += HandleChangeButtonClick;
            _nameField.RegisterCallback<KeyDownEvent>(HandleKeyDownEvent);
            _prefabField.RegisterValueChangedCallback(HandlePrefabChange);
            
            return root;
        }

        private void HandlePrefabChange(ChangeEvent<Object> evt)
        {
            if (evt.newValue == null) return;

            GameObject go = evt.newValue as GameObject;
            PoolItemSO poolItem = target as PoolItemSO;

            if (!go.TryGetComponent(out IPoolable poolable))
            {
                poolItem.prefab = null;
                EditorUtility.SetDirty(poolItem);
                AssetDatabase.SaveAssetIfDirty(poolItem);
                EditorUtility.DisplayDialog("Error", "Pool Prefab Not Found", "Ok");
                return;
            }

            poolable.PoolItem = poolItem;
            EditorUtility.SetDirty(go);
            AssetDatabase.SaveAssetIfDirty(go);
        }

        private void HandleChangeButtonClick()
        {
            string newName = _nameField.value;
            if (string.IsNullOrEmpty(newName))
            {
                EditorUtility.DisplayDialog("Error", "Please enter a valid Pool name", "Ok");
                return;
            }

            string assetPath = AssetDatabase.GetAssetPath(target);
            string changeMsg = AssetDatabase.RenameAsset(assetPath, newName);
            if (string.IsNullOrEmpty(changeMsg))
                target.name = newName;
            else
            {
                EditorUtility.DisplayDialog("Error", changeMsg, "Ok");
            }
        }

        private void HandleKeyDownEvent(KeyDownEvent evt)
        {
            if(evt.keyCode == KeyCode.Return)
                HandleChangeButtonClick();
        }
    }
}
