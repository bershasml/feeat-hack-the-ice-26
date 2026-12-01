using System;
using Ulybograd.Features.Investigations;

namespace Ulybograd.Features.City
{
    public class CityService
    {
        private readonly InvestigationService investigations;
        private readonly InvestigationConfig[] configs;

        public CityService(
            InvestigationService investigations,
            InvestigationConfig[] configs)
        {
            this.investigations = investigations;
            this.configs = configs;
        }

        // Определение стадии развития здания
        public int GetBuildingStage(string buildingId)
        {
            int stage = 0;

            foreach (InvestigationConfig config in configs)
            {
                if (config == null || config.buildingId != buildingId)
                {
                    continue;
                }

                InvestigationDataStage(config, ref stage);
            }

            return stage;
        }

        private void InvestigationDataStage(
            InvestigationConfig config, ref int stage)
        {
            var progress = investigations.GetProgress(config.id);

            if (progress == null)
            {
                return;
            }

            int currentStage = Math.Min(
                progress.paymentDays.Count,
                config.requiredPaymentDays);

            stage = Math.Max(stage, currentStage);
        }
    }
}
