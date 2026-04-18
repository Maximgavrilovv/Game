namespace RPG.Quests
{
    public record QuestStartedEvent(string QuestId);
    public record QuestCompletedEvent(string QuestId, RewardData Rewards);
    public record QuestFailedEvent(string QuestId);
    public record ObjectiveUpdatedEvent(string QuestId, string ObjectiveId, int Current, int Required);
    public record ObjectiveCompletedEvent(string QuestId, string ObjectiveId);
}