using Ovoni.Options;
using N = STRINGS.MISC.NOTIFICATIONS;
using Text = Ovoni.Mods.NotificationControl.NotificationStrings.UI.OVONINOTIFICATIONCONTROL;

namespace Ovoni.Mods.NotificationControl
{
    public sealed class NotificationOptions : OvoniOptions<NotificationOptions>
    {
        public bool ShowManager { get; set; } = true;
        public bool ShowCurrent { get; set; } = true;
        public bool ShowAll { get; set; } = true;
        public bool HideResearch { get; set; }
        public bool FastClear { get; set; }
        public bool HideCompletion { get; set; }
        public bool HideTutorials { get; set; }
        public bool LowOxygen { get; set; }
        public bool NoDocks { get; set; }
        public bool Commute { get; set; }
        public bool NoGenerator { get; set; }
        public bool NeedFood { get; set; }
        public bool FoodStorage { get; set; }
        public bool Rot { get; set; }
        public bool Crops { get; set; }
        public bool Broken { get; set; }
        public bool Overheated { get; set; }
        public bool InvalidLocation { get; set; }
        public bool Overload { get; set; }
        public bool LogicOverload { get; set; }
        public bool MissingStation { get; set; }
        public bool Toilets { get; set; }
        public bool MedicalBeds { get; set; }
        public bool BedUnreachable { get; set; }
        public bool Skills { get; set; }
        public bool MissingSkill { get; set; }
        public bool Hygiene { get; set; }
        public bool Temperature { get; set; }
        public bool Achievements { get; set; }
        public bool Codex { get; set; }
        public bool Reports { get; set; }

        protected override void OnSaved(NotificationOptions previous)
        {
            if (Game.Instance == null) return;
            AlertRules.RefreshGlobal(previous, this);
            if (HideResearch && PlanScreen.Instance != null)
                ResearchBadges.ClearAll();
            if (DetailsScreen.Instance != null && DetailsScreen.Instance.target != null)
                Game.Instance.userMenu.Refresh(DetailsScreen.Instance.target);
        }

        internal static OvoniOptionsBuilder<NotificationOptions> BuildOptions()
        {
            var builder = new OvoniOptionsBuilder<NotificationOptions>();

            void Preference(string property, string title, string tip) =>
                builder.AddToggle(property, title, Text.DISPLAY, (Text.NO, tip), (Text.YES, tip));

            void Filter(string property, string title, string category, string detail = null)
            {
                string Tip(string action) => string.Format(action, title) + (detail == null ? "" : "\n" + detail);
                builder.AddToggle(property, title, category,
                    (Text.VISIBLE, Tip(Text.DISABLE_TIP)), (Text.DISABLED, Tip(Text.ENABLE_TIP)));
            }

            Preference(nameof(ShowManager), Text.SHOW_MANAGER, Text.MANAGE_TIP);
            Preference(nameof(ShowCurrent), Text.SHOW_CURRENT, Text.CURRENT_TIP);
            Preference(nameof(ShowAll), Text.SHOW_ALL, Text.ALL_TIP);
            Preference(nameof(HideResearch), Text.HIDE_RESEARCH, Text.RESEARCH_TIP);
            Preference(nameof(FastClear), Text.FAST_CLEAR, Text.FAST_TIP);
            Preference(nameof(HideCompletion), Text.HIDE_COMPLETION, Text.COMPLETION_TIP);
            Filter(nameof(HideTutorials), Text.HIDE_TUTORIALS, Text.DISPLAY, Text.TUTORIAL_TIP);

            Filter(nameof(LowOxygen), Text.LOW_OXYGEN, Text.COLONY);
            Filter(nameof(NoDocks), Text.NO_DOCKS, Text.COLONY);
            Filter(nameof(Commute), Text.COMMUTE, Text.COLONY);
            Filter(nameof(NoGenerator), Text.NO_GENERATOR, Text.COLONY);
            Filter(nameof(NeedFood), Text.NEED_FOOD, Text.COLONY);
            Filter(nameof(FoodStorage), Text.FOOD_STORAGE, Text.COLONY);
            Filter(nameof(Rot), Text.ROT, Text.COLONY);
            Filter(nameof(Crops), Text.CROPS, Text.COLONY);

            Filter(nameof(Broken), Text.BROKEN, Text.BUILDINGS);
            Filter(nameof(Overheated), Text.OVERHEATED, Text.BUILDINGS);
            Filter(nameof(InvalidLocation), Text.INVALID_LOCATION, Text.BUILDINGS);
            Filter(nameof(Overload), Text.OVERLOAD, Text.BUILDINGS);
            Filter(nameof(LogicOverload), Text.LOGIC_OVERLOAD, Text.BUILDINGS);
            Filter(nameof(MissingStation), Text.MISSING_STATION, Text.BUILDINGS);
            Filter(nameof(Toilets), Text.TOILETS, Text.BUILDINGS);
            Filter(nameof(MedicalBeds), Text.MEDICAL_BEDS, Text.BUILDINGS);

            Filter(nameof(BedUnreachable), Text.BED_UNREACHABLE, Text.LIFE);
            Filter(nameof(Skills), Text.SKILLS, Text.LIFE);
            Filter(nameof(MissingSkill), Text.MISSING_SKILL, Text.LIFE);
            Filter(nameof(Hygiene), Text.HYGIENE, Text.LIFE);
            Filter(nameof(Temperature), Text.TEMPERATURE, Text.LIFE);
            Filter(nameof(Achievements), Text.ACHIEVEMENTS, Text.LIFE);
            Filter(nameof(Codex), Text.CODEX, Text.LIFE);
            Filter(nameof(Reports), Text.REPORTS, Text.LIFE);
            return builder;
        }

        internal bool Hides(Message message) =>
            (HideTutorials && message is TutorialMessage) ||
            ((HideResearch || HideCompletion) && (message is ResearchCompleteMessage || message is POITechResearchCompleteMessage)) ||
            (Achievements && message is AchievementEarnedMessage) ||
            (Codex && message is CodexUnlockedMessage) ||
            (Reports && message is EODReportMessage);

        internal bool Hides(Notification n) =>
            (n is MessageNotification card && Hides(card.message)) ||
            (LowOxygen && n.titleText == N.INSUFFICIENTOXYGENLASTCYCLE.NAME.ToString()) ||
            (NoDocks && n.titleText == N.SUIT_DROPPED.NAME.ToString()) ||
            (Commute && n.titleText == STRINGS.UI.ENDOFDAYREPORT.TRAVELTIMEWARNING.WARNING_TITLE.ToString()) ||
            (NoGenerator && n.titleText == N.NO_OXYGEN_GENERATOR.NAME.ToString()) ||
            (NeedFood && n.titleText == N.NEEDFOOD.NAME.ToString()) ||
            (FoodStorage && n.titleText == N.UNREFRIGERATEDFOOD.NAME.ToString()) ||
            (Rot && n.titleText == N.FOODROT.NAME.ToString()) ||
            (Crops && n.titleText == STRINGS.CREATURES.STATUSITEMS.PLANTDEATH.NOTIFICATION.ToString()) ||
            (Broken && n.titleText == N.BROKENMACHINE.NAME.ToString()) ||
            (Overheated && n.titleText == N.BUILDINGOVERHEATED.NAME.ToString()) ||
            (InvalidLocation && n.titleText == N.INVALIDCONSTRUCTIONLOCATION.NAME.ToString()) ||
            (Overload && n.titleText == N.CIRCUIT_OVERLOADED.NAME.ToString()) ||
            (LogicOverload && n.titleText == N.LOGIC_CIRCUIT_OVERLOADED.NAME.ToString()) ||
            (MissingStation && n.titleText == STRINGS.RESEARCH.MESSAGING.MISSING_RESEARCH_STATION.ToString()) ||
            (Toilets && n.titleText == N.NEEDTOILET.NAME.ToString()) ||
            (MedicalBeds && n.titleText == N.NO_MEDICAL_COTS.NAME.ToString()) ||
            (BedUnreachable && n.tooltipData is StatusItem item && item.Id == "BedUnreachable") ||
            (Skills && n.titleText == N.LEVELUP.NAME.ToString()) ||
            (MissingSkill && n.titleText == STRINGS.RESEARCH.MESSAGING.NO_RESEARCHER_SKILL.ToString()) ||
            (Hygiene && n.titleText == N.HYGENE_NEEDED.NAME.ToString()) ||
            (Temperature && n.titleText == N.THERMALCOMFORT.NAME.ToString());
    }
}
