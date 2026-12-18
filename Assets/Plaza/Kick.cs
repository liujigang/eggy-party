using UnityEngine;

/// <summary>将玩家向前撞到的动态刚体踢向前上方，主要用于广场足球。</summary>
public class Kick : MonoBehaviour
{
    /// <summary>根据碰撞方向和刚体已有的速度判断是否施加踢球速度。</summary>
    void OnControllerColliderHit(ControllerColliderHit hit)
    {
        var rb=hit.rigidbody;
        if(!rb || rb.isKinematic) return;
        Vector3 dir=Vector3.ProjectOnPlane(rb.position-transform.position,Vector3.up).normalized;
        // 忽略侧向擦碰和已经快速远离的球，避免角色连续接触时反复重置球速。
        if(Vector3.Dot(dir,hit.moveDirection)<.12f || Vector3.Dot(rb.velocity,dir)>6) return;
        rb.velocity=dir*9+Vector3.up*3;
    }
}
