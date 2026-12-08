using ColossalFramework;
using ColossalFramework.UI;
using UnityEngine;
using ICities;
using System.Reflection;

namespace Autobudget
{
    public static class BudgetControlsManager
    {
        //System.Text.StringBuilder sb = new System.Text.StringBuilder("AutoBudget:\n");
        //foreach (UIComponent cmp in budgetPanel.Find("SubServicesBudgetContainer").components)
        //{
        //    sb.AppendLine(cmp.ToString());
        //}
        //Debug.Log(sb.ToString());

        //Roads(ColossalFramework.UI.UIPanel)
        //Bus(ColossalFramework.UI.UIPanel)
        //Tram(ColossalFramework.UI.UIPanel)
        //Metro(ColossalFramework.UI.UIPanel)
        //Train(ColossalFramework.UI.UIPanel)
        //Ship(ColossalFramework.UI.UIPanel)
        //Plane(ColossalFramework.UI.UIPanel)
        //Monorail(ColossalFramework.UI.UIPanel)
        //CableCar(ColossalFramework.UI.UIPanel)
        //Post(ColossalFramework.UI.UIPanel)
        //Taxi(ColossalFramework.UI.UIPanel)
        //Tours(ColossalFramework.UI.UIPanel)

        private class AutobudgetItemPanel : UIPanel
        {
            private UICheckBox checkBox;
            private UIButton btn;
            private string budgetItemName;

            public override void Awake()
            {
                base.Awake();

                UpdatePosition();
                this.size = new Vector2(30f, 40f);

                // Enable/disable checkbox
                checkBox = this.AddUIComponent<UICheckBox>();
                checkBox.position = new Vector3(6, 0);
                checkBox.size = new Vector2(30, 20);

                UISprite sprite = checkBox.AddUIComponent<UISprite>();
                sprite.spriteName = "ToggleBase";
                sprite.size = new Vector2(16f, 16f);
                sprite.relativePosition = new Vector3(2f, 2f);

                checkBox.checkedBoxObject = sprite.AddUIComponent<UISprite>();
                ((UISprite)checkBox.checkedBoxObject).spriteName = "ToggleBaseFocused";
                checkBox.checkedBoxObject.size = new Vector2(16f, 16f);
                checkBox.checkedBoxObject.relativePosition = Vector3.zero;

                // Options button
                btn = this.AddUIComponent<UIButton>();
                btn.position = new Vector3(0, -20);
                btn.size = new Vector2(30, 16);
                btn.text = "...";
                btn.textColor = Color.white;
                btn.normalBgSprite = "ButtonMenu";
                btn.hoveredBgSprite = "ButtonMenuHovered";
                btn.eventClick += delegate (UIComponent component, UIMouseEventParameter eventParam)
                {
                    if (!string.IsNullOrEmpty(budgetItemName))
                    {
                        BudgetControlsManager.showOptionsPanel(budgetItemName);
                    }
                };
            }

            public void UpdatePosition()
            {
                this.position = new Vector3(45, -4);
            }

            public void SetName(string itemName)
            {
                budgetItemName = itemName;

                this.name = GetControlNameFromItemName(itemName);

                if (checkBox != null)
                {
                    checkBox.name = "autobudgetItemCheckBox" + itemName;
                }

                if (btn != null)
                {
                    btn.name = "autobudgetItemBtn" + itemName;
                }
            }

            public void SetCheckCallback(OnCheckChanged eventCallback)
            {
                if (checkBox != null)
                {
                    checkBox.eventCheckChanged += delegate (UIComponent component, bool value)
                    {
                        eventCallback(checkBox.isChecked);
                    };
                }
            }

            public bool isChecked
            {
                get
                {
                    if (checkBox != null)
                    {
                        return checkBox.isChecked;
                    }

                    return true;
                }

                set
                {
                    if (checkBox != null)
                    {
                        checkBox.isChecked = value;
                    }
                }
            }

            public static string GetControlNameFromItemName(string itemName)
            {
                return "autobudgetItemPanel" + itemName;
            }
        }

        private static bool freezeUI = false;
        private static bool isInitialized = false;


        #region Build controls

        public static void Init()
        {
            if (isInitialized) return;

            UITabContainer economyContainer = ToolsModifierControl.economyPanel.component.Find<UITabContainer>("EconomyContainer");
            if (economyContainer != null)
            {
                UIPanel budgetPanel = economyContainer.Find<UIPanel>("Budget");

                if (budgetPanel != null)
                {
                    budgetPanel.eventVisibilityChanged += BudgetPanel_eventVisibilityChanged;
                    isInitialized = true;
                }
            }
        }

        public static void ResetUI()
        {
            if (!isInitialized) return;

            UITabContainer economyContainer = ToolsModifierControl.economyPanel.component.Find<UITabContainer>("EconomyContainer");
            if (economyContainer != null)
            {
                UIPanel budgetPanel = economyContainer.Find<UIPanel>("Budget");

                if (budgetPanel != null)
                {
                    budgetPanel.eventVisibilityChanged -= BudgetPanel_eventVisibilityChanged;
                    isInitialized = false;
                }
            }

            removeControls();
        }

        private static void BudgetPanel_eventVisibilityChanged(UIComponent component, bool value)
        {
            if (value)
            {
                // The game repopulates the budget rows when the panel is refreshed. Rebuild the
                // controls on the next main thread update, after the game is done with that.
                MainThread.Enqueue(delegate
                {
                    if (!IsBudgetPanelVisible()) return;

                    RebuildControls();
                    UpdateControls();
                    UpdateSliders();
                });
            }
        }

        // The game reuses budget rows by position (EconomyPanel.AddEntry) and only names a row when
        // it creates it. When a service is unlocked, rows shift and their names no longer match the
        // service they show, so the controls are removed and created again on the right rows.
        public static void RebuildControls()
        {
            removeControls();

            if (Singleton<AutobudgetManager>.instance.container.IsCreateControlsOnBudgetPanel)
            {
                createControls();
            }
        }

        private static void createControls()
        {
            UIPanel budgetPanel = getBudgetPanel();
            if (budgetPanel == null) return;

            AutobudgetObjectsContainer c = Singleton<AutobudgetManager>.instance.container;

            foreach (AutobudgetBase obj in c.AllAutobudgetObjects)
            {
                string itemName = obj.GetBudgetItemName();
                if (string.IsNullOrEmpty(itemName)) continue; // Heating has no budget row

                UIComponent budgetRow = findBudgetRow(budgetPanel, obj.GetService(), obj.GetSubService(), itemName);
                if (budgetRow == null) continue;

                AutobudgetItemPanel autobudgetPanel = budgetRow.AddUIComponent<AutobudgetItemPanel>();
                autobudgetPanel.SetName(itemName);
                autobudgetPanel.isChecked = obj.Enabled;
                autobudgetPanel.SetCheckCallback(delegate(bool isChecked)
                {
                    if (!freezeUI)
                    {
                        // Look the object up when the checkbox changes: the reset buttons in
                        // the options replace the container, so a captured object can be stale
                        AutobudgetBase current = Singleton<AutobudgetManager>.instance.container.FindByBudgetItemName(itemName);
                        if (current != null)
                        {
                            current.Enabled = isChecked;
                        }
                        Mod.UpdateUI();
                    }
                });
            }
        }

        // Removes the controls from every budget row, also from rows that show another service by now
        private static void removeControls()
        {
            UIPanel budgetPanel = getBudgetPanel();
            if (budgetPanel == null) return;

            foreach (string containerName in budgetContainerNames)
            {
                UIComponent container = budgetPanel.Find(containerName);
                if (container == null) continue;

                foreach (UIComponent row in container.components)
                {
                    if (row == null) continue;

                    foreach (AutobudgetItemPanel control in row.GetComponentsInChildren<AutobudgetItemPanel>(true))
                    {
                        if (control.parent != null)
                        {
                            control.parent.RemoveUIComponent(control);
                        }
                        UnityEngine.Object.Destroy(control.gameObject);
                    }
                }
            }
        }

        private static void showOptionsPanel(string budgetName)
        {
            UIView.library.ShowModal("OptionsPanel");
            OptionsMainPanel optionsMainPanel = UIView.library.Get<OptionsMainPanel>("OptionsPanel");
            optionsMainPanel.SelectMod(Mod.ModNameEng);
            //Mod.ScrollTo(budgetName);
        }

        #endregion


        #region UI update

        public static void UpdateControls()
        {
            UIPanel budgetPanel = getBudgetPanel();
            if (budgetPanel != null)
            {
                AutobudgetObjectsContainer c = Singleton<AutobudgetManager>.instance.container;

                freezeUI = true;
                foreach (AutobudgetBase obj in c.AllAutobudgetObjects)
                {
                    updateCheckBox(budgetPanel, obj.GetBudgetItemName(), obj.Enabled);
                }
                freezeUI = false;
            }
        }

        private static void updateCheckBox(UIPanel budgetPanel, string itemName, bool isChecked)
        {
            if (string.IsNullOrEmpty(itemName)) return;

            AutobudgetItemPanel autobudgetItem = budgetPanel.Find<AutobudgetItemPanel>(AutobudgetItemPanel.GetControlNameFromItemName(itemName));
            if (autobudgetItem != null)
            {
                autobudgetItem.isChecked = isChecked;
            }
        }

        public static void UpdateSliders()
        {
            UIPanel budgetPanel = getBudgetPanel();
            if (budgetPanel != null)
            {
                AutobudgetObjectsContainer c = Singleton<AutobudgetManager>.instance.container;

                freezeUI = true;
                foreach (AutobudgetBase obj in c.AllAutobudgetObjects)
                {
                    // Heating has no budget row of its own
                    if (string.IsNullOrEmpty(obj.GetBudgetItemName())) continue;

                    // Autobudget sets the day and the night budget, so update both sliders
                    foreach (bool isNight in new bool[] { false, true })
                    {
                        UISlider slider = GetBudgetSlider(obj.GetService(), obj.GetSubService(), obj.GetBudgetItemName(), isNight);
                        if (slider == null) continue;

                        int updatedValue = Singleton<EconomyManager>.instance.GetBudget(obj.GetService(), obj.GetSubService(), isNight);
                        if (slider.value != updatedValue)
                        {
                            slider.value = updatedValue;
                        }
                    }
                }
                freezeUI = false;
            }
        }

        #endregion


        #region Helpers

        private static readonly string[] budgetContainerNames = { "ServicesBudgetContainer", "SubServicesBudgetContainer" };

        // BudgetItem keeps the service of a row in private fields
        private static readonly FieldInfo budgetItemServiceField =
            typeof(BudgetItem).GetField("m_Service", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        private static readonly FieldInfo budgetItemSubServiceField =
            typeof(BudgetItem).GetField("m_SubService", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);

        // Finds the budget row that shows the given service. Rows are matched on the service
        // of their BudgetItem, because the names of the rows can be stale (see RebuildControls).
        // Falls back to the row name if the BudgetItem fields cannot be read.
        private static UIComponent findBudgetRow(UIPanel budgetPanel, ItemClass.Service service, ItemClass.SubService subService, string fallbackItemName)
        {
            if (budgetItemServiceField == null || budgetItemSubServiceField == null)
            {
                return findBudgetRowByName(budgetPanel, fallbackItemName);
            }

            UIComponent serviceOnlyMatch = null;

            foreach (string containerName in budgetContainerNames)
            {
                UIComponent container = budgetPanel.Find(containerName);
                if (container == null) continue;

                foreach (UIComponent row in container.components)
                {
                    if (row == null) continue;

                    BudgetItem budgetItem = row.GetComponent<BudgetItem>();
                    if (budgetItem == null) continue;

                    ItemClass.Service rowService = (ItemClass.Service)budgetItemServiceField.GetValue(budgetItem);
                    if (rowService != service) continue;

                    ItemClass.SubService rowSubService = (ItemClass.SubService)budgetItemSubServiceField.GetValue(budgetItem);
                    if (rowSubService == subService) return row;

                    // In case the game gives a row a sub service where the budget has none
                    if (subService == ItemClass.SubService.None && serviceOnlyMatch == null)
                    {
                        serviceOnlyMatch = row;
                    }
                }
            }

            return serviceOnlyMatch;
        }

        private static UIComponent findBudgetRowByName(UIPanel budgetPanel, string itemName)
        {
            if (string.IsNullOrEmpty(itemName)) return null;

            foreach (string containerName in budgetContainerNames)
            {
                UIComponent container = budgetPanel.Find(containerName);
                if (container == null) continue;

                UIComponent row = container.Find(itemName);
                if (row != null) return row;
            }

            return null;
        }

        public static UISlider GetBudgetSlider(ItemClass.Service service, ItemClass.SubService subService, string fallbackItemName, bool isNight)
        {
            UIPanel budgetPanel = getBudgetPanel();
            if (budgetPanel == null) return null;

            UIComponent budgetRow = findBudgetRow(budgetPanel, service, subService, fallbackItemName);
            if (budgetRow == null) return null;

            // List of controls:
            // SliderBackground (ColossalFramework.UI.UISlicedSprite)
            // Icon (ColossalFramework.UI.UISprite)
            // DaySlider (ColossalFramework.UI.UISlider)
            // NightPercentage (ColossalFramework.UI.UILabel)
            // DayPercentage (ColossalFramework.UI.UILabel)
            // Total (ColossalFramework.UI.UILabel)
            // NightSlider (ColossalFramework.UI.UISlider)
            return budgetRow.Find<UISlider>(isNight ? "NightSlider" : "DaySlider");
        }

        public static bool IsBudgetPanelVisible()
        {
            UIPanel budgetPanel = getBudgetPanel();
            if (budgetPanel != null)
            {
                return budgetPanel.isVisible;
            }

            return false;
        }

        private static UIPanel getBudgetPanel()
        {
            if (ToolsModifierControl.economyPanel != null)
            {
                UITabContainer economyContainer = ToolsModifierControl.economyPanel.component.Find<UITabContainer>("EconomyContainer");
                if (economyContainer != null)
                {
                    return economyContainer.Find<UIPanel>("Budget");
                }
            }

            return null;
        }

        #endregion
    }
}
