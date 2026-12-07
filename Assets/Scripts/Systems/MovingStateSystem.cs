using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

[UpdateAfter(typeof(FlowFieldSystem))]
public partial struct MovingStateSystem : ISystem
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
        
        foreach (var (moving, transform, target, health, entity) in
                 SystemAPI.Query<
                     EnabledRefRW<MovingState>,
                     RefRO<LocalTransform>,
                     RefRO<MoveTarget>,
                     RefRO<Health>>()
                 .WithEntityAccess())
        {
            float distance = math.distance(
                transform.ValueRO.Position,
                playerPosition);
            
            if (distance > 1.2f &&
                SystemAPI.HasComponent<PlayerContactDamaged>(entity))
            {
                SystemAPI.SetComponentEnabled<PlayerContactDamaged>(
                    entity, false);
            }
            
            if (health.ValueRO.Value <= 0f)
            {
                moving.ValueRW = false;
                SystemAPI.SetComponentEnabled<DeadState>(
                    entity, true);
                continue;
            }
            
            if (target.ValueRO.Value != player)
            {
                moving.ValueRW = false;
                SystemAPI.SetComponentEnabled<BlockedState>(
                    entity, true);
                continue;
            }
            
            if (distance <= 0.7f)
            {
                moving.ValueRW = false;
                SystemAPI.SetComponentEnabled<ReachedState>(
                    entity, true);
                continue;
            }
            
            int2 cell = FlowFieldSystem.ToCell(
                transform.ValueRO.Position);

            bool hasPath = false;

            if (FlowFieldSystem.IsInside(cell))
            {
                int index = FlowFieldSystem.ToIndex(
                    cell.x, cell.y);

                hasPath = field[index].Next >= 0;
            }
            
            if (!hasPath)
            {
                moving.ValueRW = false;
                SystemAPI.SetComponentEnabled<BlockedState>(
                    entity, true);
            }
        }
    }
}
