using System.Collections.Generic;
using KSerialization;
using Ovoni.Mods.GeyserCracking;
using TUNING;
using UnityEngine;
using Text = Ovoni.Mods.GeyserCracking.CrackingStrings.UI.OVONIGEYSERCRACKING;

// Keep the Workshop component's full name and serialized fields for existing colonies.
namespace HexiGeyserCracking
{
    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed class Crackable : Workable, ISim1000ms
    {
        private static readonly List<Storage.StoredItemModifier> SulfurModifiers = new List<Storage.StoredItemModifier>
        {
            Storage.StoredItemModifier.Hide, Storage.StoredItemModifier.Seal,
            Storage.StoredItemModifier.Insulate, Storage.StoredItemModifier.Preserve
        };

        [Serialize] private bool markedForCracking;
        [Serialize] private float curP;
        [Serialize] private bool repeatUntilLimit;

#pragma warning disable CS0649 // Klei resolves and spawns these components before OnSpawn.
        [MyCmpReq] private Geyser geyser;
        [MyCmpReq] private Studyable studyable;
        [MyCmpReq] private Storage storage;
        [MyCmpReq] private ManualDeliveryKG delivery;
#pragma warning restore CS0649

        private Chore chore;
        private float baseRate;
        private CrackingOptions options;
        private bool AtLimit => curP >= options.LimitRatio;

        protected override void OnPrefabInit()
        {
            base.OnPrefabInit();
            overrideAnims = new[] { Assets.GetAnim("anim_use_machine_kanim") };
            faceTargetWhenWorking = true;
            synchronizeAnims = false;
            workerStatusItem = Db.Get().DuplicantStatusItems.Studying;
            resetProgressOnStop = false;
            shouldShowSkillPerkStatusItem = false;
            requiredSkillPerk = Db.Get().SkillPerks.CanStudyWorldObjects.Id;
            attributeConverter = Db.Get().AttributeConverters.ResearchSpeed;
            attributeExperienceMultiplier = DUPLICANTSTATS.ATTRIBUTE_LEVELING.MOST_DAY_EXPERIENCE;
            skillExperienceSkillGroup = Db.Get().SkillGroups.Research.Id;
            skillExperienceMultiplier = SKILLS.MOST_DAY_EXPERIENCE;
            SetWorkTime(120f);
            storage.SetDefaultStoredItemModifiers(SulfurModifiers);
        }

        protected override void OnSpawn()
        {
            base.OnSpawn();
            options = CrackingOptions.Instance;
            baseRate = geyser.configuration.geyserType.maxRatePerCycle;
            if (baseRate <= 0f)
            {
                markedForCracking = false;
                return;
            }

            storage.capacityKg = delivery.capacity = delivery.refillMass = options.SulfurKg;
            if (curP > 0f)
            {
                ApplyRatio(curP);
            }
            else
            {
                curP = geyser.configuration.scaledRate / baseRate;
            }

            SetOrder(markedForCracking && studyable.Studied && !AtLimit && options.CanImprove, repeatUntilLimit);
            Subscribe((int)GameHashes.StudyComplete, RefreshDetails);
            Subscribe((int)GameHashes.RefreshUserMenu, AddButtons);
        }

        internal void ApplyOptions(CrackingOptions settings)
        {
            if (baseRate <= 0f) return;
            bool resize = options.SulfurKg != settings.SulfurKg;
            options = settings;
            if (curP > options.LimitRatio)
                ApplyRatio(curP);

            if (resize)
            {
                // Cancel the old fetch request before changing its capacity. Keep delivered
                // sulfur and existing research when the new cost is already covered.
                delivery.Pause(true, "Cracking cost changed");
                storage.capacityKg = delivery.capacity = delivery.refillMass = options.SulfurKg;
                if (chore != null && storage.GetMassAvailable(delivery.RequestedItemTag) < options.SulfurKg)
                    StopResearch();
            }
            if (markedForCracking && (AtLimit || !options.CanImprove))
            {
                CancelOrder();
                return;
            }
            if (resize && markedForCracking)
                SetOrder(true, repeatUntilLimit);
            RefreshDetails();
        }

        private void SetOrder(bool active, bool repeat)
        {
            markedForCracking = active;
            repeatUntilLimit = active && repeat;
            delivery.Pause(!active || chore != null, "Cracking order changed");
            storage.showInUI = active;
            SetShouldShowSkillPerkStatusItem(active);
            if (!active && storage.GetMassAvailable(delivery.RequestedItemTag) > 0f)
            {
                storage.Drop(delivery.RequestedItemTag);
            }
        }

        private void ApplyRatio(float ratio)
        {
            curP = Mathf.Min(ratio, options.LimitRatio);
            geyser.configuration.scaledRate = baseRate * curP;
            geyser.ApplyConfigurationEmissionValues(geyser.configuration);
        }

        private void AddButtons(object data)
        {
            if (!studyable.Studied)
            {
                return;
            }

            UserMenu menu = Game.Instance.userMenu;
            if (AtLimit)
            {
                menu.AddButton(gameObject, new KIconButtonMenu.ButtonInfo("action_building_disabled",
                    string.Format(Text.COMPLETE, options.MaxPercent), tooltipText: Text.PROGRESS_TOOLTIP,
                    is_interactable: false));
                return;
            }

            if (markedForCracking)
            {
                menu.AddButton(gameObject, new KIconButtonMenu.ButtonInfo("action_repair",
                    repeatUntilLimit ? Text.CANCEL_REPEAT : Text.CANCEL, CancelOrder, tooltipText: Text.CANCEL_TOOLTIP));
            }
            else if (options.CanImprove)
            {
                menu.AddButton(gameObject, new KIconButtonMenu.ButtonInfo("action_repair",
                    Text.START, () => StartOrder(false), tooltipText: string.Format(Text.START_TOOLTIP, options.SulfurKg)));
            }

            // A pending single order can be extended without cancelling its delivery or research.
            if (!repeatUntilLimit && options.CanImprove)
            {
                menu.AddButton(gameObject, new KIconButtonMenu.ButtonInfo("action_repair",
                    string.Format(Text.FILL, options.MaxPercent), () => StartOrder(true),
                    tooltipText: string.Format(Text.FILL_TOOLTIP, options.SulfurKg)));
            }
        }

        private void StartOrder(bool repeat)
        {
            if (!studyable.Studied || AtLimit || !options.CanImprove)
            {
                return;
            }

            SetOrder(true, repeat);
            RefreshDetails();
        }

        private void StopResearch()
        {
            Chore pending = chore;
            chore = null;
            pending?.Cancel("Cracking cancelled");
            WorkTimeRemaining = GetWorkTime();
        }

        private void CancelOrder()
        {
            StopResearch();
            SetOrder(false, false);
            RefreshDetails();
        }

        public void Sim1000ms(float dt)
        {
            if (markedForCracking && chore == null && !KMonoBehaviour.isLoadingScene &&
                storage.GetMassAvailable(delivery.RequestedItemTag) >= options.SulfurKg)
            {
                delivery.Pause(true, "Sulfur delivered");
                chore = new WorkChore<Crackable>(Db.Get().ChoreTypes.Research, this,
                    on_complete: CompleteOrder, allow_in_red_alert: false,
                    only_when_operational: false, add_to_daily_report: false);
            }
        }

        private void CompleteOrder(Chore completed)
        {
            if (!markedForCracking || chore != completed)
            {
                return;
            }

            chore = null;
            Tag sulfur = delivery.RequestedItemTag;
            if (storage.GetMassAvailable(sulfur) < options.SulfurKg)
            {
                delivery.Pause(false, "Replace missing sulfur");
                return;
            }

            // Delivery stays paused while consuming: storage events must not queue a surplus batch.
            storage.ConsumeIgnoringDisease(sulfur, options.SulfurKg);
            float boost = Random.Range((float)Mathf.Min(options.MinBoost, options.MaxBoost),
                Mathf.Max(options.MinBoost, options.MaxBoost));
            // Avoid charging a whole extra round for accumulated float rounding error.
            float next = curP + boost / 100f;
            ApplyRatio(next >= options.LimitRatio - 0.00001f ? options.LimitRatio : next);

            if (repeatUntilLimit && !AtLimit)
            {
                delivery.Pause(false, "Next cracking round");
            }
            else
            {
                SetOrder(false, false);
            }
            RefreshDetails();
        }

        private void RefreshDetails(object data = null)
        {
            if (DetailsScreen.Instance != null && DetailsScreen.Instance.target == gameObject)
            {
                DetailsScreen.Instance.Refresh(gameObject);
                Game.Instance.userMenu.Refresh(gameObject);
            }
        }

        public override void CollectDescriptors(GameObject go, List<Descriptor> descriptors)
        {
            base.CollectDescriptors(go, descriptors);
            if (baseRate > 0f && studyable.Studied)
            {
                string progress = string.Format(Text.PROGRESS, GameUtil.GetFormattedPercent(curP * 100f), options.MaxPercent);
                descriptors.Add(new Descriptor(progress, Text.PROGRESS_TOOLTIP));
            }
        }
    }
}
