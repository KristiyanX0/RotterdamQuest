using System.Collections.Generic;
using RotterdamQuestGameUtils;
using UnityEngine;

[CreateAssetMenu(fileName = "NewSideQuestRewardsData", menuName = "Side Quest/Rewards Data")]
public class SideQuestRewardsData : ScriptableObject
{
    public List<SideQRewardData> RewardsData;

    /// <summary>The ids start from 1, so never use them as an index in the list.</summary>
    public SideQRewardData Find(int id) => RewardsData.Find(reward => reward.id == id);
}
