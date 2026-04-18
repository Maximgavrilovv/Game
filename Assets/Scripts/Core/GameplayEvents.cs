// Assets/Scripts/Core/GameplayEvents.cs
namespace RPG.Core
{
    public record EnemyKilledEvent(string EnemyId);
    public record ItemCollectedEvent(string ItemId, int Amount = 1);
    public record NPCTalkedToEvent(string NpcId);
    public record LocationReachedEvent(string ZoneId);
    public record CustomObjectiveEvent(string ObjectiveTarget, int Amount = 1);
}