using System;
using System.Collections.Generic;
using UnityEngine;

public enum QuestObjectiveType
{
    TalkToNPC,
    DefeatMonster,
    CollectItem,
    VisitLocation,
    ReconstructMonster,
    EquipMonster,
    SummonMonster,
    UseMonsterSkill,
    StartEvolution,
    CompleteEvolution,
    FollowNPC,
    ReachMonsterLevel,

    // Reconstruction tutorial
    StartReconstruction,
    CompleteReconstruction
}
[Serializable]
public class QuestObjective
{
    public QuestObjectiveType objectiveType;

    [Header("Objective Information")]
    public string objectiveName;


    [TextArea(2, 5)]
    public string tutorialInstruction;

    [Header("Requirements")]
    public string targetID;

    [Min(1)]
    public int requiredAmount = 1;
    [Header("Objective Rewards")]
    public QuestItemReward[] rewards;
}
[Serializable]
public class QuestItemReward
{
    public ItemData item;

    [Min(1)]
    public int quantity = 1;
}
[CreateAssetMenu(
    fileName = "NewQuest",
    menuName = "Quest System/Quest Data")]
public class QuestData : ScriptableObject
{
    public string questID;

    public string questName;

    [TextArea(3, 6)]
    public string description;

    public List<QuestObjective> objectives =
        new List<QuestObjective>();
}