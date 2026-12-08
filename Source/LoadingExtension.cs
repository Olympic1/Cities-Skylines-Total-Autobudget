using ICities;
using ColossalFramework;

namespace Autobudget
{
    public class LoadingExtension : LoadingExtensionBase
    {
        public override void OnLevelLoaded(LoadMode mode)
        {
            if (mode == LoadMode.NewGame || mode == LoadMode.LoadGame || mode == LoadMode.NewGameFromScenario)
            {
                BudgetControlsManager.Init();
            }
        }

        public override void OnLevelUnloading()
        {
            // Drop queued UI updates of the game that is being unloaded
            MainThread.Clear();

            Singleton<AutobudgetManager>.instance.ReadValuesFromFile();
            Mod.UpdateUI();
            BudgetControlsManager.ResetUI();
        }
    }
}
