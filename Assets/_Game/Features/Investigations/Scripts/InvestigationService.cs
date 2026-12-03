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
        public event Action<string, string> OnClueCollected;

        public InvestigationService(
            PlayerData data,
            InvestigationConfig[] configs,
            Action<PlayerData> save = null)
        {
            this.data = data;
            this.configs = configs;
            this.save = save;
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

            if (data.paymentDays.Contains(investigation.startedOn))
            {
                investigation.paymentDays.Add(investigation.startedOn);
            }

            data.investigations.Add(investigation);
            data.activeInvestigationId = id;

            if (!SaveService.TryPersist(data, save))
            {
                data.investigations.Remove(investigation);
                data.activeInvestigationId = "";
                return false;
            }

            OnInvestigationChanged?.Invoke();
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

            if (!SaveService.TryPersist(data, save))
            {
                investigation.collectedClues.Remove(clueId);
                return false;
            }

            OnClueCollected?.Invoke(investigation.id, clueId);
            OnInvestigationChanged?.Invoke();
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

            var investigation = ActiveInvestigation;
            investigation.isCompleted = true;
            data.activeInvestigationId = "";

            if (!SaveService.TryPersist(data, save))
            {
                investigation.isCompleted = false;
                data.activeInvestigationId = investigation.id;
                return false;
            }

            OnInvestigationChanged?.Invoke();
            return true;
        }
    }
}
