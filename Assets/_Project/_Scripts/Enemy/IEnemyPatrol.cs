namespace _Project._Scripts.Enemy
{
    public interface IEnemyPatrol : IEnemyMovement
    {
        int MoveLeftStateIndex { get; }
        int MoveRightStateIndex { get; }
        bool HasGroundAhead(int direction, float moveDistance);
    }
}
