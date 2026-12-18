// Keep the Steam mod's serialized type and field name for existing colonies.
// Adapted from Peter Han's Research Queue. See LICENSE.txt.
using System.Collections.Generic;
using System.Runtime.Serialization;
using KSerialization;
using Ovoni.Mods.ResearchQueue;

namespace PeterHan.ResearchQueue
{
    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed class SavedResearchQueue : KMonoBehaviour, ISaveLoadable
    {
        [Serialize] private List<string> techQueue;

        [OnSerializing]
        internal void OnSerializing()
        {
            techQueue = Research.Instance.GetResearchQueue().ConvertAll(item => item.tech.Id);
        }

        protected override void OnSpawn()
        {
            base.OnSpawn();
            // Wait until Research has loaded its progress and vanilla target. A colony
            // without this component must keep the queue reconstructed by the game.
            if (techQueue == null)
                return;
            var research = Research.Instance;
            var queue = ResearchPatches.LiveQueue(research);
            queue.Clear();
            foreach (string id in techQueue)
            {
                var tech = Db.Get().Techs.TryGet(id);
                if (tech != null)
                    QueueOrder.Append(research, queue, tech);
            }
            research.SetActiveResearch(research.GetTargetResearch()?.tech);
        }
    }
}
