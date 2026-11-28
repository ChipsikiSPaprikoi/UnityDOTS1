using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Transforms;

[UpdateAfter(typeof(PlayerMovementSystem))]
public partial struct FlowFieldSystem : ISystem
{
    public const int Size = 61;
    public const int HalfSize = 30;
    public const int Count = Size * Size;

    private Entity _fieldEntity;

    private NativeArray<int> _cost;
    private NativeArray<int> _queue;
    private NativeArray<byte> _blocked;

    private bool _gridInitialized;
    private int _lastGoal;

    public void OnCreate(ref SystemState state)
    {
        _fieldEntity = state.EntityManager.CreateEntity();

        DynamicBuffer<FlowCell> field =
            state.EntityManager.AddBuffer<FlowCell>(_fieldEntity);

        field.ResizeUninitialized(Count);

        for (int i = 0; i < Count; i++)
        {
            field[i] = new FlowCell { Next = -1 };
        }

        _cost = new NativeArray<int>(
            Count, Allocator.Persistent);

        _queue = new NativeArray<int>(
            Count, Allocator.Persistent);

        _blocked = new NativeArray<byte>(
            Count, Allocator.Persistent);

        _gridInitialized = false;
        _lastGoal = -1;

        state.RequireForUpdate<PhysicsWorldSingleton>();
        state.RequireForUpdate<PlayerMovementComponent>();
    }

    public void OnDestroy(ref SystemState state)
    {
        if (_cost.IsCreated)
            _cost.Dispose();

        if (_queue.IsCreated)
            _queue.Dispose();

        if (_blocked.IsCreated)
            _blocked.Dispose();
    }

    public static int ToIndex(int x, int z)
    {
        return z * Size + x;
    }

    public static int2 ToCell(float3 position)
    {
        return new int2(
            (int)math.round(position.x) + HalfSize,
            (int)math.round(position.z) + HalfSize
        );
    }

    public static bool IsInside(int2 cell)
    {
        return cell.x >= 0 &&
               cell.x < Size &&
               cell.y >= 0 &&
               cell.y < Size;
    }

    public static float3 CellPosition(int index, float y)
    {
        int x = index % Size;
        int z = index / Size;

        return new float3(
            x - HalfSize,
            y,
            z - HalfSize
        );
    }

    public void OnUpdate(ref SystemState state)
    {
        float3 playerPosition = float3.zero;
        bool playerFound = false;

        foreach (var (movement, transform) in
                 SystemAPI.Query<
                     RefRO<PlayerMovementComponent>,
                     RefRO<LocalTransform>>())
        {
            playerPosition = transform.ValueRO.Position;
            playerFound = true;
            break;
        }

        if (!playerFound)
            return;

        if (!_gridInitialized)
        {
            CollisionWorld collisionWorld =
                SystemAPI.GetSingleton<PhysicsWorldSingleton>()
                    .CollisionWorld;

            ComponentLookup<WallTag> wallLookup =
                SystemAPI.GetComponentLookup<WallTag>(true);

            BuildObstacleGrid(collisionWorld, wallLookup);

            _gridInitialized = true;
        }

        int2 goalCell = ToCell(playerPosition);

        int goalIndex = IsInside(goalCell)
            ? ToIndex(goalCell.x, goalCell.y)
            : -1;

        if (goalIndex == _lastGoal)
            return;

        _lastGoal = goalIndex;

        state.Dependency.Complete();

        DynamicBuffer<FlowCell> field =
            state.EntityManager.GetBuffer<FlowCell>(_fieldEntity);

        BuildFlowField(goalIndex, field);
    }

    private void BuildObstacleGrid(
        CollisionWorld collisionWorld,
        ComponentLookup<WallTag> wallLookup)
    {
        for (int i = 0; i < Count; i++)
        {
            _blocked[i] = 0;
        }

        const float margin = 0.55f;
        
        for (int i = 0; i < collisionWorld.Bodies.Length; i++)
        {
            RigidBody body = collisionWorld.Bodies[i];

            if (!wallLookup.HasComponent(body.Entity))
                continue;

            Aabb bounds = body.CalculateAabb();
            
            for (int z = 0; z < Size; z++)
            {
                float worldZ = z - HalfSize;

                if (worldZ < bounds.Min.z - margin ||
                    worldZ > bounds.Max.z + margin)
                    continue;

                for (int x = 0; x < Size; x++)
                {
                    float worldX = x - HalfSize;

                    if (worldX >= bounds.Min.x - margin &&
                        worldX <= bounds.Max.x + margin)
                    {
                        _blocked[ToIndex(x, z)] = 1;
                    }
                }
            }
        }
    }

    private void BuildFlowField(
        int goalIndex,
        DynamicBuffer<FlowCell> field)
    {
        for (int i = 0; i < Count; i++)
        {
            _cost[i] = -1;

            field[i] = new FlowCell
            {
                Next = -1
            };
        }
        
        if (goalIndex < 0)
            return;
        
        if (_blocked[goalIndex] != 0)
            return;

        _cost[goalIndex] = 0;

        field[goalIndex] = new FlowCell
        {
            Next = goalIndex
        };

        int head = 0;
        int tail = 0;

        _queue[tail++] = goalIndex;
        
        while (head < tail)
        {
            int current = _queue[head++];

            int x = current % Size;
            int z = current / Size;

            TryVisit(x + 1, z, current, ref tail, field);
            TryVisit(x - 1, z, current, ref tail, field);
            TryVisit(x, z + 1, current, ref tail, field);
            TryVisit(x, z - 1, current, ref tail, field);
        }
    }

    private void TryVisit(
        int x,
        int z,
        int current,
        ref int tail,
        DynamicBuffer<FlowCell> field)
    {
        if (x < 0 || x >= Size ||
            z < 0 || z >= Size)
            return;

        int index = ToIndex(x, z);
        
        if (_blocked[index] != 0 ||
            _cost[index] >= 0)
            return;

        _cost[index] = _cost[current] + 1;
        
        field[index] = new FlowCell
        {
            Next = current
        };

        _queue[tail++] = index;
    }
}
