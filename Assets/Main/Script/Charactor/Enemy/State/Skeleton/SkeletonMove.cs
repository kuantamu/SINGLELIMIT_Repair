using UnityEngine;

/// <summary>Skeleton用のRigidbody移動。</summary>
[RequireComponent(typeof(Rigidbody))]
public sealed class SkeletonMove : EnemyMoveBase
{
    [Header("移動設定")]
    [SerializeField, Min(0f)] private float moveSpeed = 4f;
    [SerializeField, Min(0f)] private float strafeSpeed = 1f;
    [SerializeField, Min(0f)] private float rotationSpeed = 10f;

    private Rigidbody body;

    protected override void OnInitialize()
    {
        body = GetComponent<Rigidbody>();
        if (body == null) Debug.LogError("SkeletonMoveにはRigidbodyが必要です。", this);
    }

    public void Move(Vector3 direction) => SetHorizontalVelocity(direction, moveSpeed);
    public void StrafeMove(Vector3 direction) => SetHorizontalVelocity(direction, strafeSpeed);

    private void SetHorizontalVelocity(Vector3 direction, float speed)
    {
        if (body == null) return;
        direction.y = 0f;
        direction = Vector3.ClampMagnitude(direction, 1f);
        Vector3 velocity = direction * speed;
        body.linearVelocity = new Vector3(velocity.x, body.linearVelocity.y, velocity.z);
    }

    public void Stop()
    {
        if (body == null) return;
        body.linearVelocity = new Vector3(0f, body.linearVelocity.y, 0f);
    }

    /// <summary>
    /// ワールド座標の移動方向を、キャラクター基準のアニメーション入力へ変換する。
    /// Xは左右、Yは前後を表す。
    /// </summary>
    public Vector2 GetLocalMovementInput(Vector3 worldDirection)
    {
        worldDirection.y = 0f;
        Vector3 localDirection = transform.InverseTransformDirection(worldDirection);
        return Vector2.ClampMagnitude(
            new Vector2(localDirection.z, localDirection.x),
            1f);
    }

    public void LookAt(Vector3 targetPosition, float deltaTime)
    {
        if (body == null) return;
        Vector3 direction = targetPosition - body.position;
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.001f) return;
        Quaternion targetRotation = Quaternion.LookRotation(direction);
        body.MoveRotation(Quaternion.RotateTowards(body.rotation, targetRotation, rotationSpeed * deltaTime));
    }
}
