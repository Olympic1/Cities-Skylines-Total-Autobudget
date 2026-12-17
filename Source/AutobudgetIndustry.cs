using ColossalFramework;
using ColossalFramework.IO;
using UnityEngine;

namespace Autobudget
{
    public class AutobudgetIndustry : AutobudgetBase
    {
        public class Data : IDataContainer
        {
            public void Serialize(DataSerializer s)
            {
                AutobudgetIndustry d = Singleton<AutobudgetManager>.instance.container.AutobudgetIndustry;
                s.WriteBool(d.Enabled);
                s.WriteInt32(d.BudgetMinValue);
                s.WriteInt32(d.BudgetMaxValue);
            }

            public void Deserialize(DataSerializer s)
            {
                AutobudgetIndustry d = Singleton<AutobudgetManager>.instance.container.AutobudgetIndustry;
                d.Enabled = s.ReadBool();
                d.BudgetMinValue = s.ReadInt32();
                d.BudgetMaxValue = s.ReadInt32();
            }

            public void AfterDeserialize(DataSerializer s)
            {
                Debug.Log(Mod.LogMsgPrefix + "AutobudgetIndustry data loaded.");
            }
        }

        public int BudgetMinValue = 50;
        public int BudgetMaxValue = 120;

        public AutobudgetIndustry()
        {
            refreshCount = 211;
        }

        public override string GetEconomyPanelContainerName()
        {
            return "ServicesBudgetContainer";
        }

        public override string GetBudgetItemName()
        {
            return "PlayerIndustry";
        }

        public override ItemClass.Service GetService()
        {
            return ItemClass.Service.PlayerIndustry;
        }

        public override ItemClass.SubService GetSubService()
        {
            return ItemClass.SubService.None;
        }

        protected override void setAutobudget()
        {
            // At least one truck waiting in each warehouse, extractor and processing facility
            // (including unique factories), and in each fishing harbor and fish farm.
            // The fishing budget follows the industry budget (EconomyManager.SetBudget).
            int warehouseBudget = getBudgetForVehicles(typeof(WarehouseAI), 1, BudgetMinValue, BudgetMaxValue);
            int extractingBudget = getBudgetForVehicles(typeof(ExtractingFacilityAI), 1, BudgetMinValue, BudgetMaxValue,
                false, ItemClass.Service.None, null, true);
            int processingBudget = getBudgetForVehicles(typeof(ProcessingFacilityAI), 1, BudgetMinValue, BudgetMaxValue,
                false, ItemClass.Service.None, null, true);
            int fishingHarborBudget = getBudgetForVehicles(typeof(FishingHarborAI), 1, BudgetMinValue, BudgetMaxValue,
                false, ItemClass.Service.Fishing, null, true);
            int fishFarmBudget = getBudgetForVehicles(typeof(FishFarmAI), 1, BudgetMinValue, BudgetMaxValue,
                false, ItemClass.Service.Fishing, null, true);

            setBudget(Mathf.Max(warehouseBudget, extractingBudget, processingBudget, fishingHarborBudget, fishFarmBudget));
        }
    }
}
