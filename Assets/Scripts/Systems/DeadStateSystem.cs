using Unity.Entities;

[UpdateAfter(typeof(BlockedStateSystem))]
public partial struct DeadStateSystem : ISystem
{
    public void OnUpdate(ref SystemState state)
    {
        foreach (var (dead, entity) in
                 SystemAPI.Query<EnabledRefRO<DeadState>>()
                     .WithEntityAccess())
        {
            if (SystemAPI.HasComponent<CanMove>(entity) &&
                SystemAPI.IsComponentEnabled<CanMove>(entity))
            {
                SystemAPI.SetComponentEnabled<CanMove>(
                    entity, false);
            }
        }
    }
}
