using System;
using ColossalFramework;
using ColossalFramework.UI;

namespace Autobudget
{
    public abstract class AutobudgetBase
    {
        protected const int oneDayFrames = 585;
        protected int refreshCount = oneDayFrames / 2;
        protected int counter = 0;

        private int prevBudgetDay = 0;
        private int prevBudgetNight = 0;

        protected bool isPausedRecently = false;

        public bool Enabled = true;

        public void SetAutobudget()
        {
            if (!Enabled) return;

            if (!Singleton<DistrictManager>.exists || !Singleton<EconomyManager>.exists || !Singleton<SimulationManager>.exists) return;

            EconomyManager em = Singleton<EconomyManager>.instance;
            int budgetDay = em.GetBudget(GetService(), GetSubService(), false);
            int budgetNight = em.GetBudget(GetService(), GetSubService(), true);

            // If not the beginning
            if (prevBudgetDay != 0 && prevBudgetNight != 0)
            {
                // Probably somebody changed budget manually -> disable autobudget
                if (prevBudgetDay != budgetDay || budgetNight != prevBudgetNight)
                {
                    Enabled = false;
                    prevBudgetDay = 0;
                    prevBudgetNight = 0;
                    MainThread.Enqueue(delegate
                    {
                        Mod.UpdateUI();
                        BudgetControlsManager.UpdateControls();
                    });
                }
            }

            prevBudgetDay = budgetDay;
            prevBudgetNight = budgetNight;

            if (counter-- <= 0)
            {
                counter = refreshCount;
                setAutobudget();
                prevBudgetDay = 0;
                prevBudgetNight = 0;
            }
        }

        public void SetAutobudgetNow()
        {
            counter = 0;
            SetAutobudget();
        }

        public abstract string GetEconomyPanelContainerName();
        public abstract string GetBudgetItemName();

        public abstract ItemClass.Service GetService();
        public abstract ItemClass.SubService GetSubService();

        protected abstract void setAutobudget();

        // Services whose budget the game's budget slider sets together with this one, but
        // EconomyManager.SetBudget does not (e.g. disaster response with the fire department)
        protected virtual ItemClass.Service[] getLinkedServices()
        {
            return new ItemClass.Service[0];
        }

        protected void setBudget(int newBudget)
        {
            if (newBudget == -1) return;

            // Set the day and the night budget to the same value. If only the budget of the
            // current period is set, the other one is stale at the day/night switch (e.g. at 6:00),
            // and the measured capacity (produced with the old period's budget) is then
            // normalized with the wrong budget, so the new budget is calculated too low.
            EconomyManager em = Singleton<EconomyManager>.instance;
            em.SetBudget(GetService(), GetSubService(), newBudget, false);
            em.SetBudget(GetService(), GetSubService(), newBudget, true);

            foreach (ItemClass.Service linkedService in getLinkedServices())
            {
                em.SetBudget(linkedService, ItemClass.SubService.None, newBudget, false);
                em.SetBudget(linkedService, ItemClass.SubService.None, newBudget, true);
            }

            // The budget sliders are UI, so update them on the main thread
            string itemName = GetBudgetItemName();
            ItemClass.Service service = GetService();
            ItemClass.SubService subService = GetSubService();
            MainThread.Enqueue(delegate
            {
                syncBudgetSlider(itemName, service, subService, false);
                syncBudgetSlider(itemName, service, subService, true);
            });
        }

        // Main thread only. The slider is set to the budget as it is now, not to the value
        // that was queued: moving a slider makes the game set that budget, so a stale value
        // would overwrite a newer budget and look like a manual change.
        private static void syncBudgetSlider(string itemName,
            ItemClass.Service service, ItemClass.SubService subService, bool isNight)
        {
            if (!BudgetControlsManager.IsBudgetPanelVisible()) return;

            // The row is looked up by service: a slider found by row name could belong to another service
            UISlider slider = BudgetControlsManager.GetBudgetSlider(service, subService, itemName, isNight);
            if (slider == null) return;

            int budget = Singleton<EconomyManager>.instance.GetBudget(service, subService, isNight);
            if (slider.value != budget)
            {
                slider.value = budget;
            }
        }

        protected int getBudgetForVehicles(Type AIType, int vehiclesExcessNum, int minBudget, int maxBudget,
            bool isSecondary = false, ItemClass.Service bldService = ItemClass.Service.None,
            Func<BuildingAI, bool> bldFilter = null, bool includeSubclasses = false)
        {
            if (!Singleton<BuildingManager>.exists) return 100;

            int budget = Singleton<EconomyManager>.instance.GetBudget(GetService(), GetSubService(), Singleton<SimulationManager>.instance.m_isNightTime);
            int productionRate = PlayerBuildingAI.GetProductionRate(100, budget);

            int newBudget = minBudget;
            int targetBldCount = 0;

            if (bldService == ItemClass.Service.None)
            {
                bldService = GetService();
            }

            BuildingManager bm = Singleton<BuildingManager>.instance;
            foreach (ushort n in Helper.ServiceBuildingNs(bldService))
            {
                Building bld = bm.m_buildings.m_buffer[(int)n];
                if ((bld.m_flags & Building.Flags.Active) == 0) continue;

                bool typeMatches = includeSubclasses
                    ? AIType.IsInstanceOfType(bld.Info.m_buildingAI)
                    : bld.Info.m_buildingAI.GetType() == AIType;

                if (typeMatches && (bldFilter == null || bldFilter(bld.Info.m_buildingAI)))
                {
                    int normalVehicleCapacity = VehiclesHelper.GetNormalVehicleCapacity(ref bld, isSecondary);
                    int currentVehicleCapacity = (productionRate * normalVehicleCapacity + 99) / 100;
                    int vehiclesInUse = VehiclesHelper.CountVehiclesInUse(ref bld, isSecondary);

                    if (vehiclesInUse + vehiclesExcessNum == currentVehicleCapacity)
                    {
                        // Perfect number of vehicles
                        newBudget = Math.Max(newBudget, budget);
                    }
                    else
                    {
                        int targetVehiclesCount = vehiclesInUse + vehiclesExcessNum;
                        int bldTargetBudget = VehiclesHelper.GetMinimumBudgetToGetVehicles(normalVehicleCapacity, targetVehiclesCount, maxBudget);
                        newBudget = Math.Max(newBudget, bldTargetBudget);
                    }

                    targetBldCount++;
                }
            }

            if (targetBldCount > 0)
            {
                return newBudget;
            }
            else
            {
                return -1;
            }
        }

        protected float getBufferCoefficient(int bufferPercent)
        {
            return 1 + 0.01f * bufferPercent;
        }

        protected int calculateNewBudget(int capacity, int consumption, int budget, float bufferCoefficient)
        {
            if (capacity <= 0) return 50;

            float normalCapacity = capacity / Helper.GetProductionRateFromBudget(budget);
            return Helper.GetBudgetFromProductionRate(bufferCoefficient * consumption / normalCapacity);
        }
    }
}
