using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Physics.Systems;

[UpdateInGroup(typeof(PhysicsSystemGroup))]
[UpdateAfter(typeof(PhysicsSimulationGroup))]
public partial struct TriggerDamageSystem : ISystem
{
    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        if (!SystemAPI.HasSingleton<SimulationSingleton>())
            return;

        var job = new TriggerDamageJob
        {
            HealthLookup =
                SystemAPI.GetComponentLookup<Health>(false),

            PlayerLookup =
                SystemAPI.GetComponentLookup<PlayerMovementComponent>(true),

            WallLookup =
                SystemAPI.GetComponentLookup<WallTag>(true),

            ContactLookup =
                SystemAPI.GetComponentLookup<PlayerContactDamaged>(false)
        };

        state.Dependency = job.Schedule(
            SystemAPI.GetSingleton<SimulationSingleton>(),
            state.Dependency);
    }

    [BurstCompile]
    public struct TriggerDamageJob : ITriggerEventsJob
    {
        public ComponentLookup<Health> HealthLookup;

        [ReadOnly]
        public ComponentLookup<PlayerMovementComponent> PlayerLookup;

        [ReadOnly]
        public ComponentLookup<WallTag> WallLookup;

        public ComponentLookup<PlayerContactDamaged> ContactLookup;

        public void Execute(TriggerEvent triggerEvent)
        {
            Entity entityA = triggerEvent.EntityA;
            Entity entityB = triggerEvent.EntityB;

            ProcessContact(entityA, entityB);
            ProcessContact(entityB, entityA);
        }

        private void ProcessContact(Entity entity, Entity other)
        {
            if (!HealthLookup.HasComponent(entity))
                return;

            Health health = HealthLookup[entity];
            
            if (health.Value <= 0f)
                return;
            
            if (WallLookup.HasComponent(other))
            {
                health.Value = 0f;
                HealthLookup[entity] = health;
                return;
            }
            
            if (PlayerLookup.HasComponent(other) &&
                ContactLookup.HasComponent(entity))
            {
                if (ContactLookup.IsComponentEnabled(entity))
                    return;

                health.Value = math.max(
                    0f,
                    health.Value - 50f
                );

                HealthLookup[entity] = health;
                
                ContactLookup.SetComponentEnabled(entity, true);
            }
        }
    }
}
