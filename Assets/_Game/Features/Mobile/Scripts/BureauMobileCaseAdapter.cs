using System;
using Ulybograd.Features.Case;

namespace Smiles.Mobile
{
    public sealed class BureauMobileCaseAdapter : IDisposable
    {
        private readonly BureauCaseService caseService;

        public BureauMobileCaseAdapter(BureauCaseService caseService)
        {
            this.caseService = caseService ?? throw new ArgumentNullException(nameof(caseService));
            caseService.Changed += Refresh;
            caseService.PaymentAccepted += OnPaymentAccepted;
            Refresh();
        }

        public void Refresh()
        {
            string progress = $"Улики: {caseService.MissionsCompleted} из 2";
            switch (caseService.Stage)
            {
                case CaseStage.FirstMission:
                    BureauMobile.UpdateWidget(progress, "Детектив ждёт у стойки кафе", BureauDestination.MissionOne);
                    break;
                case CaseStage.ReturnToCase:
                    BureauMobile.UpdateWidget(progress, "Сверьте находку на доске в Бюро", BureauDestination.Case);
                    break;
                case CaseStage.SecondMission:
                    BureauMobile.UpdateWidget(progress, "Детектив нашёл шифр в парке", BureauDestination.MissionTwo);
                    break;
                case CaseStage.RewardReady:
                    BureauMobile.UpdateWidget($"{BureauCaseService.BonusAmount} тестовых бонусов",
                        $"{progress}. Награда готова", BureauDestination.Benefit);
                    break;
                case CaseStage.Completed:
                    BureauMobile.UpdateWidget(progress,
                        caseService.OwnsItem(BureauCaseService.PartnerItem.Id)
                            ? "Дело закрыто. Загляните в коллекцию"
                            : "Дело закрыто. Подарок кафе ждёт вас",
                        BureauDestination.Collection);
                    break;
                case CaseStage.FirstPayment:
                case CaseStage.SecondPayment:
                    BureauMobile.UpdateWidget(progress, "Решите бесплатную головоломку", BureauDestination.FreePuzzle);
                    break;
                default:
                    BureauMobile.UpdateWidget("Бюро улыбок", "Детектив ждёт вас в городе", BureauDestination.Case);
                    break;
            }

            RefreshReminder();
        }

        public void Dispose()
        {
            caseService.Changed -= Refresh;
            caseService.PaymentAccepted -= OnPaymentAccepted;
        }

        private void OnPaymentAccepted(DateTime _)
        {
            if (caseService.HasPaidCurrentWeek)
            {
                BureauMobile.CancelWeekReminder();
                RefreshReminder();
            }

            var (message, destination) = caseService.Stage switch
            {
                CaseStage.FirstMission => ("Детектив ждёт вас в кафе. На стойке появилась первая улика.",
                    BureauDestination.MissionOne),
                CaseStage.SecondMission => ("В парке появилась зашифрованная записка. Откройте финальную улику.",
                    BureauDestination.MissionTwo),
                CaseStage.RewardReady => ("Оплата улыбкой зачтена. Ваша награда за дело готова.",
                    BureauDestination.Benefit),
                CaseStage.Completed => ("Оплата улыбкой зачтена. Загляните в коллекцию партнёра.",
                    BureauDestination.Collection),
                _ => ("Оплата улыбкой зачтена. Детектив ждёт у доски улик.", BureauDestination.Case)
            };
            BureauMobile.PostNotification("Секретное послание", message, destination);
        }

        private void RefreshReminder()
        {
            if (caseService.Stage < CaseStage.FirstPayment)
            {
                BureauMobile.CancelWeekReminder();
                return;
            }

            DateTime endOfWeek = DateTime.SpecifyKind(caseService.CurrentWeekEndsOn.AddHours(18), DateTimeKind.Local);
            if (caseService.HasPaidCurrentWeek)
                endOfWeek = endOfWeek.AddDays(7);
            BureauMobile.ScheduleWeekReminder(new DateTimeOffset(endOfWeek));
        }
    }
}
