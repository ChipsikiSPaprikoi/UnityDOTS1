using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

[UpdateAfter(typeof(EntityStateSystem))]
public partial struct MoveToTargetSystem : ISystem
{
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<FlowCell>();
        state.RequireForUpdate<PlayerMovementComponent>();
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

        var job = new MoveToTargetJob
        {
            DeltaTime = SystemAPI.Time.DeltaTime,
            PlayerEntity = playerEntity,
            PlayerPosition = playerPosition,
            Field = field.AsNativeArray()
        };

        state.Dependency = job.ScheduleParallel(state.Dependency);
    }

    [BurstCompile]
    public partial struct MoveToTargetJob : IJobEntity
    {
        public float DeltaTime;
        public Entity PlayerEntity;
        public float3 PlayerPosition;

        [ReadOnly]
        public NativeArray<FlowCell> Field;

        private void Execute(
            ref LocalTransform transform,
            in MoveSpeed speed,
            in MoveTarget target,
            EnabledRefRO<CanMove> canMove,
            EnabledRefRO<MovingState> moving)
        {
            if (!canMove.ValueRO ||
                !moving.ValueRO ||
                target.Value != PlayerEntity)
            {
                return;
            }

            int2 cell = FlowFieldSystem.ToCell(
                transform.Position);

            if (!FlowFieldSystem.IsInside(cell))
                return;

            int index = FlowFieldSystem.ToIndex(
                cell.x, cell.y);

            int next = Field[index].Next;
            
            if (next < 0)
                return;

            float3 destination;

            if (next == index)
            {
                destination = PlayerPosition;
            }
            else
            {
                destination = FlowFieldSystem.CellPosition(
                    next,
                    transform.Position.y
                );
            }

            float3 direction =
                destination - transform.Position;

            direction.y = 0f;

            float distance = math.length(direction);

            if (distance < 0.01f)
                return;

            float step = math.min(
                speed.Value * DeltaTime,
                distance
            );

            transform.Position +=
                direction / distance * step;
        }
    }
}
