using System;
using System.Globalization;
using Ulybograd.Core.Data;
using Ulybograd.Core.Services;

namespace Ulybograd.Features.Investigations
{
    public class InvestigationService
    {
        private readonly PlayerData data;
        private readonly InvestigationConfig[] configs;
        private readonly Action<PlayerData> save;

        public event Action OnInvestigationChanged;

        public InvestigationService(
            PlayerData data,
            InvestigationConfig[] configs,
            Action<PlayerData> save = null)
        {
            this.data = data;
            this.configs = configs;
            this.save = save ?? SaveService.Save;
        }

        public InvestigationConfig GetConfig(string id)
        {
            return Array.Find(configs, x => x.id == id);
        }

        public InvestigationData GetProgress(string id)
        {
            return data.investigations.Find(x => x.id == id);
        }

        public InvestigationData ActiveInvestigation =>
            GetProgress(data.activeInvestigationId);

        // Открытие нового дела
        public bool TryStart(string id)
        {
            return TryStart(id, DateTime.Today);
        }

        public bool TryStart(string id, DateTime date)
        {
            if (GetConfig(id) == null ||
                GetProgress(id) != null ||
                ActiveInvestigation != null)
            {
                return false;
            }

            InvestigationData investigation = new InvestigationData
            {
                id = id,
                startedOn = date.ToString(
                    "yyyy-MM-dd", CultureInfo.InvariantCulture)
            };

            data.investigations.Add(investigation);
            data.activeInvestigationId = id;

            NotifyChanged();

            return true;
        }

        // Получение уникальной улики
        public bool TryCollectClue(string clueId)
        {
            InvestigationData investigation = ActiveInvestigation;

            if (investigation == null || investigation.isCompleted)
            {
                return false;
            }

            InvestigationConfig config = GetConfig(investigation.id);

            if (config == null ||
                Array.IndexOf(config.requiredClueIds, clueId) < 0 ||
                investigation.collectedClues.Contains(clueId))
            {
                return false;
            }

            investigation.collectedClues.Add(clueId);

            NotifyChanged();

            return true;
        }

        // Проверка условий завершения
        public bool CanComplete()
        {
            InvestigationData investigation = ActiveInvestigation;

            if (investigation == null || investigation.isCompleted)
            {
                return false;
            }

            InvestigationConfig config = GetConfig(investigation.id);

            if (config == null)
            {
                return false;
            }

            foreach (string clueId in config.requiredClueIds)
            {
                if (!investigation.collectedClues.Contains(clueId))
                {
                    return false;
                }
            }

            return investigation.paymentDays.Count >=
                config.requiredPaymentDays;
        }

        public bool TryComplete()
        {
            if (!CanComplete())
            {
                return false;
            }

            ActiveInvestigation.isCompleted = true;
            data.activeInvestigationId = "";

            NotifyChanged();

            return true;
        }

        private void NotifyChanged()
        {
            save(data);
            OnInvestigationChanged?.Invoke();
        }
    }
}
