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

        internal static OvoniOptionsBuilder<NotificationOptions> BuildOptions() =>
            new OvoniOptionsBuilder<NotificationOptions>()
                .Add(nameof(ShowManager), Text.SHOW_MANAGER, Text.MANAGE_TIP, Text.DISPLAY)
                .Add(nameof(ShowCurrent), Text.SHOW_CURRENT, Text.CURRENT_TIP, Text.DISPLAY)
                .Add(nameof(ShowAll), Text.SHOW_ALL, Text.ALL_TIP, Text.DISPLAY)
                .Add(nameof(HideResearch), Text.HIDE_RESEARCH, Text.RESEARCH_TIP, Text.DISPLAY)
                .Add(nameof(FastClear), Text.FAST_CLEAR, Text.FAST_TIP, Text.DISPLAY)
                .Add(nameof(HideCompletion), Text.HIDE_COMPLETION, Text.COMPLETION_TIP, Text.DISPLAY)
                .Add(nameof(HideTutorials), Text.HIDE_TUTORIALS, Text.TUTORIAL_TIP, Text.DISPLAY)
                .Add(nameof(LowOxygen), Text.LOW_OXYGEN, Text.FILTER_TIP, Text.COLONY)
                .Add(nameof(NoDocks), Text.NO_DOCKS, Text.FILTER_TIP, Text.COLONY)
                .Add(nameof(Commute), Text.COMMUTE, Text.FILTER_TIP, Text.COLONY)
                .Add(nameof(NoGenerator), Text.NO_GENERATOR, Text.FILTER_TIP, Text.COLONY)
                .Add(nameof(NeedFood), Text.NEED_FOOD, Text.FILTER_TIP, Text.COLONY)
                .Add(nameof(FoodStorage), Text.FOOD_STORAGE, Text.FILTER_TIP, Text.COLONY)
                .Add(nameof(Rot), Text.ROT, Text.FILTER_TIP, Text.COLONY)
                .Add(nameof(Crops), Text.CROPS, Text.FILTER_TIP, Text.COLONY)
                .Add(nameof(Broken), Text.BROKEN, Text.FILTER_TIP, Text.BUILDINGS)
                .Add(nameof(Overheated), Text.OVERHEATED, Text.FILTER_TIP, Text.BUILDINGS)
                .Add(nameof(InvalidLocation), Text.INVALID_LOCATION, Text.FILTER_TIP, Text.BUILDINGS)
                .Add(nameof(Overload), Text.OVERLOAD, Text.FILTER_TIP, Text.BUILDINGS)
                .Add(nameof(LogicOverload), Text.LOGIC_OVERLOAD, Text.FILTER_TIP, Text.BUILDINGS)
                .Add(nameof(MissingStation), Text.MISSING_STATION, Text.FILTER_TIP, Text.BUILDINGS)
                .Add(nameof(Toilets), Text.TOILETS, Text.FILTER_TIP, Text.BUILDINGS)
                .Add(nameof(MedicalBeds), Text.MEDICAL_BEDS, Text.FILTER_TIP, Text.BUILDINGS)
                .Add(nameof(BedUnreachable), Text.BED_UNREACHABLE, Text.FILTER_TIP, Text.LIFE)
                .Add(nameof(Skills), Text.SKILLS, Text.FILTER_TIP, Text.LIFE)
                .Add(nameof(MissingSkill), Text.MISSING_SKILL, Text.FILTER_TIP, Text.LIFE)
                .Add(nameof(Hygiene), Text.HYGIENE, Text.FILTER_TIP, Text.LIFE)
                .Add(nameof(Temperature), Text.TEMPERATURE, Text.FILTER_TIP, Text.LIFE)
                .Add(nameof(Achievements), Text.ACHIEVEMENTS, Text.FILTER_TIP, Text.LIFE)
                .Add(nameof(Codex), Text.CODEX, Text.FILTER_TIP, Text.LIFE)
                .Add(nameof(Reports), Text.REPORTS, Text.FILTER_TIP, Text.LIFE);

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
