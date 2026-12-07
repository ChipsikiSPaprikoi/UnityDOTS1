using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

[UpdateAfter(typeof(MovingStateSystem))]
public partial struct ReachedStateSystem : ISystem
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
        
        foreach (var (reached, transform, target, health, entity) in
                 SystemAPI.Query<
                     EnabledRefRW<ReachedState>,
                     RefRO<LocalTransform>,
                     RefRO<MoveTarget>,
                     RefRO<Health>>()
                 .WithEntityAccess())
        {
            if (health.ValueRO.Value <= 0f)
            {
                reached.ValueRW = false;
                SystemAPI.SetComponentEnabled<DeadState>(
                    entity, true);
                continue;
            }

            if (target.ValueRO.Value != player)
            {
                reached.ValueRW = false;
                SystemAPI.SetComponentEnabled<BlockedState>(
                    entity, true);
                continue;
            }

            float distance = math.distance(
                transform.ValueRO.Position,
                playerPosition);
            
            if (distance <= 0.7f)
                continue;
            
            int2 cell = FlowFieldSystem.ToCell(
                transform.ValueRO.Position);

            bool hasPath = false;

            if (FlowFieldSystem.IsInside(cell))
            {
                int index = FlowFieldSystem.ToIndex(
                    cell.x, cell.y);

                hasPath = field[index].Next >= 0;
            }

            reached.ValueRW = false;

            if (hasPath)
            {
                SystemAPI.SetComponentEnabled<MovingState>(
                    entity, true);
            }
            else
            {
                SystemAPI.SetComponentEnabled<BlockedState>(
                    entity, true);
            }
        }
    }
}
