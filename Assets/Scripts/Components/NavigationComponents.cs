using Unity.Entities;

public struct MovingState : IComponentData, IEnableableComponent
{
}

public struct ReachedState : IComponentData, IEnableableComponent
{
}

public struct BlockedState : IComponentData, IEnableableComponent
{
}

public struct DeadState : IComponentData, IEnableableComponent
{
}

public struct PlayerContactDamaged : IComponentData, IEnableableComponent
{
}

public struct FlowCell : IBufferElementData
{
    public int Next;
}
