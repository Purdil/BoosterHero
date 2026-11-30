using _Project._Scripts.Player;
using UnityEngine;

namespace _Project._Scripts.GameManager
{
    public class FuelManager : MonoBehaviour, IFuelModel
    {
        public event System.Action Changed;
        public float CurrentFuel => _displayedFuel;
        public float MaxFuel => _maxFuel;
        private bool _gameplayEnabled;
        public void SetGameplayEnabled(bool value) => _gameplayEnabled = value;
        [SerializeField] private Agent target;
        private const float RefillTime = 0.05f;

        private IFuel _targetFuel;
        private bool _started;
        private float _displayedFuel;
        private float _currentFuel;
        private float _maxFuel;

        private void Start()
        {
            _started = true;
            BindTarget();
        }

        private void OnEnable()
        {
            if (_started)
                BindTarget();
        }

        private void OnDisable()
        {
            if (_targetFuel == null)
                return;

            _targetFuel.FuelChanged -= HandleFuelChanged;
            _targetFuel = null;
        }

        private void BindTarget()
        {
            if (target == null)
            {
                Debug.LogWarning("FuelManager에 Player를 연결해주세요.", this);
                return;
            }

            _targetFuel = target.GetModule<IFuel>();
            if (_targetFuel == null)
            {
                Debug.LogWarning("Player의 연료 모듈을 찾을 수 없습니다.", this);
                return;
            }

            _targetFuel.FuelChanged += HandleFuelChanged;
            _displayedFuel = _targetFuel.Current;
            HandleFuelChanged(_targetFuel.Current, _targetFuel.Max);
            Changed?.Invoke();
        }

        private void HandleFuelChanged(float current, float max)
        {
            _currentFuel = current;
            _maxFuel = max;
            if (_currentFuel <= _displayedFuel)
            {
                _displayedFuel = _currentFuel;
                Changed?.Invoke();
            }
        }

        private void LateUpdate()
        {
            if (_targetFuel == null || !_gameplayEnabled || Time.deltaTime <= 0f)
                return;

            if (_displayedFuel < _currentFuel)
            {
                _displayedFuel = Mathf.Lerp(_displayedFuel, _currentFuel,
                    1f - Mathf.Exp(-Time.deltaTime / RefillTime));
                if (_currentFuel - _displayedFuel < 0.05f)
                    _displayedFuel = _currentFuel;
                Changed?.Invoke();
            }
        }
    }
}
