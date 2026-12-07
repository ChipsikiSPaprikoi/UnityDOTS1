using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

[UpdateAfter(typeof(ReachedStateSystem))]
public partial struct BlockedStateSystem : ISystem
{
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<PlayerMovementComponent>();
        state.RequireForUpdate<FlowCell>();
    }

    public void OnUpdate(ref SystemState state)
    {
        Entity player = Entity.Null;
        float3 playerPosition = float3.zero;

        foreach (var (movement, transform, entity) in
                 SystemAPI.Query<
                     RefRO<PlayerMovementComponent>,
                     RefRO<LocalTransform>>()
                 .WithEntityAccess())
        {
            player = entity;
            playerPosition = transform.ValueRO.Position;
            break;
        }

        if (player == Entity.Null)
            return;

        DynamicBuffer<FlowCell> field =
            SystemAPI.GetSingletonBuffer<FlowCell>(true);
        
        foreach (var (blocked, transform, target, health, entity) in
                 SystemAPI.Query<
                     EnabledRefRW<BlockedState>,
                     RefRO<LocalTransform>,
                     RefRO<MoveTarget>,
                     RefRO<Health>>()
                 .WithEntityAccess())
        {
            if (health.ValueRO.Value <= 0f)
            {
                blocked.ValueRW = false;
                SystemAPI.SetComponentEnabled<DeadState>(
                    entity, true);
                continue;
            }

            float distance = math.distance(
                transform.ValueRO.Position,
                playerPosition);

            if (distance > 1.2f &&
                SystemAPI.HasComponent<PlayerContactDamaged>(entity))
            {
                SystemAPI.SetComponentEnabled<PlayerContactDamaged>(
                    entity, false);
            }

            if (target.ValueRO.Value != player)
                continue;
            
            if (distance <= 0.7f)
            {
                blocked.ValueRW = false;
                SystemAPI.SetComponentEnabled<ReachedState>(
                    entity, true);
                continue;
            }

            int2 cell = FlowFieldSystem.ToCell(
                transform.ValueRO.Position);

            if (!FlowFieldSystem.IsInside(cell))
                continue;

            int index = FlowFieldSystem.ToIndex(
                cell.x, cell.y);
            
            if (field[index].Next >= 0)
            {
                blocked.ValueRW = false;
                SystemAPI.SetComponentEnabled<MovingState>(
                    entity, true);
            }
        }
    }
}
