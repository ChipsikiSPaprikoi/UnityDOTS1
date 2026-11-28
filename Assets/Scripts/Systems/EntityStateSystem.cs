using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

[UpdateAfter(typeof(FlowFieldSystem))]
[UpdateBefore(typeof(MoveToTargetSystem))]
public partial struct EntityStateSystem : ISystem
{
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<PlayerMovementComponent>();
        state.RequireForUpdate<FlowCell>();
    }

    public void OnUpdate(ref SystemState state)
    {
        Entity playerEntity = Entity.Null;
        float3 playerPosition = float3.zero;

        foreach (var (movement, transform, entity) in
                 SystemAPI.Query<
                     RefRO<PlayerMovementComponent>,
                     RefRO<LocalTransform>>()
                 .WithEntityAccess())
        {
            playerEntity = entity;
            playerPosition = transform.ValueRO.Position;
            break;
        }

        if (playerEntity == Entity.Null)
            return;

        DynamicBuffer<FlowCell> field =
            SystemAPI.GetSingletonBuffer<FlowCell>(true);

        foreach (var (transform, target, health, entity) in
                 SystemAPI.Query<
                     RefRO<LocalTransform>,
                     RefRO<MoveTarget>,
                     RefRO<Health>>()
                 .WithEntityAccess())
        {
            if (!SystemAPI.HasComponent<MovingState>(entity) ||
                !SystemAPI.HasComponent<ReachedState>(entity) ||
                !SystemAPI.HasComponent<BlockedState>(entity) ||
                !SystemAPI.HasComponent<DeadState>(entity))
            {
                continue;
            }

            float distance = math.distance(
                transform.ValueRO.Position,
                playerPosition
            );
            
            if (distance > 1.2f &&
                SystemAPI.HasComponent<PlayerContactDamaged>(entity))
            {
                SystemAPI.SetComponentEnabled<PlayerContactDamaged>(
                    entity, false);
            }

            int desiredState;
            
            if (health.ValueRO.Value <= 0f)
            {
                desiredState = 3;
            }

            else if (target.ValueRO.Value == playerEntity &&
                     distance <= 0.7f)
            {
                desiredState = 1;
            }
            
            else if (target.ValueRO.Value != playerEntity)
            {
                desiredState = 2;
            }
            else
            {
                int2 cell = FlowFieldSystem.ToCell(
                    transform.ValueRO.Position);

                if (!FlowFieldSystem.IsInside(cell))
                {
                    desiredState = 2;
                }
                else
                {
                    int index = FlowFieldSystem.ToIndex(
                        cell.x, cell.y);

                    desiredState = field[index].Next >= 0
                        ? 0
                        : 2;
                }
            }
            
            SystemAPI.SetComponentEnabled<MovingState>(
                entity, desiredState == 0);

            SystemAPI.SetComponentEnabled<ReachedState>(
                entity, desiredState == 1);

            SystemAPI.SetComponentEnabled<BlockedState>(
                entity, desiredState == 2);

            SystemAPI.SetComponentEnabled<DeadState>(
                entity, desiredState == 3);
        }
    }
}
