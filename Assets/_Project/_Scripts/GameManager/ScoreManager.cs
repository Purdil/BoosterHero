using System;
using _Project._Scripts.Core;
using _Project._Scripts.Player;
using UnityEngine;

namespace _Project._Scripts.GameManager
{
    public class ScoreManager : MonoBehaviour, IScoreModel
    {
        public event Action Changed;
        public int CurrentScore => Mathf.FloorToInt(_currentScore);
        public int BestScore => Mathf.Max(_bestCompletedScore, _runHighScore);
        public bool IsNewRecord => _runHighScore > _bestCompletedScore;
        private int _runHighScore;

        //추후 Firebase 저장 예정
        private int _bestCompletedScore;
        
        private float _currentScore;
        private long _beforeScore;
        
        [SerializeField] private Agent target;
        private IMovement _targetMovement;
        private Vector3 _startPosition;
        private bool _gameplayEnabled = true;
        private bool _initialized;

        public void SetGameplayEnabled(bool isEnabled)
        {
            if (isEnabled) _hasStartedRun = true;
            _gameplayEnabled = isEnabled;
        }
        private bool _hasStartedRun;

        public void ResetRun(Vector3 origin, bool keepRecord = true)
        {
            if (keepRecord) _bestCompletedScore = BestScore;
            _hasStartedRun = false;
            _runHighScore = 0;
            SetRunOrigin(origin);
        }

        public void CaptureFinalScore()
        {
            if (_initialized) CalculateScore();
        }

        public void SetRunOrigin(Vector3 origin)
        {
            if (_hasStartedRun) return;
            _startPosition = origin;
            _currentScore = 0f;
            _beforeScore = 0;
            Changed?.Invoke();
        }

        private void Awake()
        {
            if(target == null)
                CLog.LogWarning("Player를 넣어주세요.");
            _currentScore = 0f;
            Changed?.Invoke();
        }

        private void Start()
        {
            _startPosition = target.transform.position;
            _targetMovement = target.GetModule<IMovement>();
            _initialized = true;
        }

        private void Update()
        {
            if (_gameplayEnabled && _initialized && Time.deltaTime > 0f) CalculateScore();
        }


        private void CalculateScore()
        {
            _currentScore = Vector3.Distance(_startPosition, target.transform.position);
            if (Vector3.Dot(_startPosition - target.transform.position, Vector3.up) > 0)
                _currentScore = 0;    
            
            int previousBest = BestScore;
            _runHighScore = Mathf.Max(_runHighScore, CurrentScore);
            if (_beforeScore != CurrentScore || previousBest != BestScore) Changed?.Invoke();
            _beforeScore = CurrentScore;
        }
    }
}
